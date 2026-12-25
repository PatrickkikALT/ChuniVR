using System;

public class LEDParser {
  public const int LeftBoard = 0;
  public const int RightBoard = 1;
  public const int SliderBoard = 2;

  public const int LeftBoardSize = 53 * 3;
  public const int RightBoardSize = 63 * 3;
  public const int SliderBoardSize = 31 * 3;

  private const byte Sync = 0xE0;
  private const byte Escape = 0xD0;
  private const int NoBoard = -1;
  private const int AwaitingBoard = -2;

  private readonly object _lock = new();
  private readonly byte[][] _incoming = CreateBuffers();
  private readonly byte[][] _latest = CreateBuffers();
  private readonly bool[] _hasData = new bool[3];
  private readonly bool[] _isDirty = new bool[3];

  private int _board = NoBoard;
  private int _count;
  private bool _escapeNext;

  public void Parse(byte[] data, int length) {
    for (int i = 0; i < length; i++) {
      byte value = data[i];

      if (value == Sync) {
        _board = AwaitingBoard;
        _count = 0;
        _escapeNext = false;
        continue;
      }

      if (value == Escape) {
        _escapeNext = true;
        continue;
      }

      if (_escapeNext) {
        value++;
        _escapeNext = false;
      }

      if (_board == AwaitingBoard) {
        _board = value < _incoming.Length ? value : NoBoard;
        continue;
      }

      if (_board == NoBoard) continue;

      _incoming[_board][_count++] = value;

      if (_count == _incoming[_board].Length) {
        Publish(_board);
        _board = NoBoard;
      }
    }
  }

  public bool TryRead(int board, byte[] destination) {
    lock (_lock) {
      if (!_isDirty[board]) return false;

      Buffer.BlockCopy(_latest[board], 0, destination, 0, _latest[board].Length);
      _isDirty[board] = false;
      return true;
    }
  }

  private void Publish(int board) {
    lock (_lock) {
      if (_hasData[board] && _incoming[board].AsSpan().SequenceEqual(_latest[board])) return;

      (_incoming[board], _latest[board]) = (_latest[board], _incoming[board]);
      _hasData[board] = true;
      _isDirty[board] = true;
    }
  }

  private static byte[][] CreateBuffers() {
    return new[] { new byte[LeftBoardSize], new byte[RightBoardSize], new byte[SliderBoardSize] };
  }
}
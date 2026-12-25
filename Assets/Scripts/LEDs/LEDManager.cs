using System;
using System.Collections.Generic;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32.SafeHandles;
using UnityEngine;

/// <summary>
/// Manages communication with segatools built in LED pipe.
/// Connects to the "chuni_led" pipe, reads and processes raw LED color data asynchronously,
/// parses the data using LEDParser, and updates the colors of child GameObjects' renderers.
/// </summary>
public class LEDManager : MonoBehaviour {
  private const string PipeName = "chuni_led";
  private const int ConnectTimeoutMs = 50;
  private const int RetryDelayMs = 500;
  private const int SliderKeyCount = 16;
  private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

  public List<GameObject> sortedChildren = new();
  public List<Renderer> cachedRenderers = new();
  public LayerMask cellLayer;

  private readonly LEDParser _parser = new();
  private readonly byte[] _readBuffer = new byte[4096];
  private readonly byte[] _sliderColors = new byte[LEDParser.SliderBoardSize];
  private readonly ManualResetEvent _stopSignal = new(false);
  private MaterialPropertyBlock _propertyBlock;
  private Thread _readThread;
  private int _sliderVersion;

  void Start() {
    _propertyBlock = new MaterialPropertyBlock();
    StartReading();

    //get every active cell
    foreach (Transform t in transform) {
      if (t.gameObject.layer == LayerMask.NameToLayer("Cell"))
        sortedChildren.Add(t.gameObject);
    }

    //sort them by their respective button ids.
    sortedChildren.Sort((a, b) => {
      var btnA = a.GetComponent<TouchCell>().btn;
      var btnB = b.GetComponent<TouchCell>().btn;
      return btnA.CompareTo(btnB);
    });

    //cache renders to prevent getting the renderer component every frame
    foreach (var go in sortedChildren) {
      var rend = go.GetComponent<Renderer>();
      cachedRenderers.Add(rend);
    }
  }

  //stop pipe to prevent garbage data
  void OnApplicationPause(bool pauseStatus) {
    if (pauseStatus) StopReading();
    else StartReading();
  }

  void OnDestroy() {
    StopReading();
  }

  public bool TryReadBoard(int board, byte[] destination, ref int version) {
    return _parser.TryRead(board, destination, ref version);
  }

  private void Update() {
    if (!TryReadBoard(LEDParser.SliderBoard, _sliderColors, ref _sliderVersion)) return;

    for (int key = 0; key < SliderKeyCount; key++) {
      int offset = key * 6;
      byte blue = _sliderColors[offset];
      byte red = _sliderColors[offset + 1];
      byte green = _sliderColors[offset + 2];

      _propertyBlock.SetColor(BaseColorId, new Color(red, green, blue));
      SetLed(key * 2);
      SetLed(key * 2 + 1);
    }
  }

  private void SetLed(int btn) {
    if (btn >= cachedRenderers.Count) return;
    cachedRenderers[btn].SetPropertyBlock(_propertyBlock);
  }

  private void StartReading() {
    if (_readThread != null) return;

    _stopSignal.Reset();
    _readThread = new Thread(ReadLoop) {
      IsBackground = true
    };
    _readThread.Start();
  }

  private void StopReading() {
    if (_readThread == null) return;

    _stopSignal.Set();
    _readThread.Join();
    _readThread = null;
  }

  private void ReadLoop() {
    string lastError = null;

    while (!_stopSignal.WaitOne(0)) {
      try {
        using var pipe = new NamedPipeClientStream(".", PipeName, PipeDirection.In);
        pipe.Connect(ConnectTimeoutMs);
        Debug.Log("Connected to LED pipe");
        lastError = null;
        ReadPackets(pipe);
      }
      catch (Exception e) {
        if (e.Message != lastError) {
          Debug.LogWarning("Waiting for LED pipe: " + e.Message);
          lastError = e.Message;
        }
      }

      _stopSignal.WaitOne(RetryDelayMs);
    }
  }

  private void ReadPackets(NamedPipeClientStream pipe) {
    while (PeekNamedPipe(pipe.SafePipeHandle, IntPtr.Zero, 0, IntPtr.Zero, out uint available, IntPtr.Zero)) {
      if (available > 0) {
        int bytesRead = pipe.Read(_readBuffer, 0, _readBuffer.Length);
        _parser.Parse(_readBuffer, bytesRead);
      }

      if (_stopSignal.WaitOne(available > 0 ? 0 : 1)) return;
    }
  }

  [DllImport("kernel32.dll", SetLastError = true)]
  [return: MarshalAs(UnmanagedType.Bool)]
  private static extern bool PeekNamedPipe(SafePipeHandle pipe, IntPtr buffer, uint bufferSize, IntPtr bytesRead,
    out uint bytesAvailable, IntPtr bytesLeftInMessage);
}
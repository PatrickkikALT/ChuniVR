using Unity.Collections;
using UnityEngine;

public class BillboardLEDs : MonoBehaviour {
  private const int Rows = 10;
  private const int LeftColumns = 5;
  private const int RightColumns = 6;
  private const int Columns = LeftColumns + RightColumns;
  private static readonly int LedMapId = Shader.PropertyToID("_LedMap");

  [SerializeField] private LEDManager ledManager;
  [SerializeField] private Renderer billboardRenderer;

  private readonly byte[] _leftColors = new byte[LEDParser.LeftBoardSize];
  private readonly byte[] _rightColors = new byte[LEDParser.RightBoardSize];
  private Texture2D _ledTexture;
  private int _leftVersion;
  private int _rightVersion;

  private void Start() {
    _ledTexture = new Texture2D(Columns, Rows, TextureFormat.RGBA32, false) {
      filterMode = FilterMode.Point,
      wrapMode = TextureWrapMode.Clamp
    };
    _ledTexture.SetPixelData(new Color32[Columns * Rows], 0);
    _ledTexture.Apply(false);

    var propertyBlock = new MaterialPropertyBlock();
    propertyBlock.SetTexture(LedMapId, _ledTexture);
    billboardRenderer.SetPropertyBlock(propertyBlock);
  }

  private void Update() {
    bool leftChanged = ledManager.TryReadBoard(LEDParser.LeftBoard, _leftColors, ref _leftVersion);
    bool rightChanged = ledManager.TryReadBoard(LEDParser.RightBoard, _rightColors, ref _rightVersion);
    if (!leftChanged && !rightChanged) return;

    var pixels = _ledTexture.GetRawTextureData<Color32>();
    if (leftChanged) WriteColumns(pixels, _leftColors, 0, LeftColumns, true);
    if (rightChanged) WriteColumns(pixels, _rightColors, LeftColumns, RightColumns, false);
    _ledTexture.Apply(false);
  }

  private void OnDestroy() {
    Destroy(_ledTexture);
  }

  private static void WriteColumns(NativeArray<Color32> pixels, byte[] colors, int firstColumn, int columnCount,
    bool startsAtTop) {
    int source = 0;

    for (int column = 0; column < columnCount; column++) {
      bool runsDown = startsAtTop == (column % 2 == 0);

      for (int led = 0; led < Rows; led++) {
        int row = runsDown ? Rows - 1 - led : led;
        pixels[row * Columns + firstColumn + column] =
          new Color32(colors[source], colors[source + 1], colors[source + 2], 255);
        source += 3;
      }
    }
  }
}
using UnityEngine;

/// <summary>
/// Colors the light strips around the left and right side partitions.
/// Each side has 3 LEDs, which follow the billboard LEDs on the same board.
/// </summary>
public class SidePartitionLEDs : MonoBehaviour {
  private const int LedsPerSide = 3;
  private const int LeftOffset = 50 * 3;
  private const int RightOffset = 60 * 3;
  private static readonly int LedMapId = Shader.PropertyToID("_LedMap");

  [SerializeField] private LEDManager ledManager;
  [SerializeField] private Renderer partitionRenderer;
  [Tooltip("Whether the first LED of each side is at the top. Segatools does not document the order.")]
  [SerializeField] private bool startsAtTop = true;

  private readonly byte[] _leftColors = new byte[LEDParser.LeftBoardSize];
  private readonly byte[] _rightColors = new byte[LEDParser.RightBoardSize];
  private Texture2D _ledTexture;
  private int _leftVersion;
  private int _rightVersion;

  private void Start() {
    //one column per side, bilinear so neighbouring LEDs blend like they do in the diffused strip
    _ledTexture = new Texture2D(2, LedsPerSide, TextureFormat.RGBA32, false) {
      filterMode = FilterMode.Bilinear,
      wrapMode = TextureWrapMode.Clamp
    };
    _ledTexture.SetPixelData(new Color32[2 * LedsPerSide], 0);
    _ledTexture.Apply(false);

    var propertyBlock = new MaterialPropertyBlock();
    propertyBlock.SetTexture(LedMapId, _ledTexture);
    partitionRenderer.SetPropertyBlock(propertyBlock);
  }

  private void Update() {
    bool leftChanged = ledManager.TryReadBoard(LEDParser.LeftBoard, _leftColors, ref _leftVersion);
    bool rightChanged = ledManager.TryReadBoard(LEDParser.RightBoard, _rightColors, ref _rightVersion);
    if (!leftChanged && !rightChanged) return;

    if (leftChanged) WriteSide(0, _leftColors, LeftOffset);
    if (rightChanged) WriteSide(1, _rightColors, RightOffset);
    _ledTexture.Apply(false);
  }

  private void OnDestroy() {
    Destroy(_ledTexture);
  }

  private void WriteSide(int column, byte[] colors, int offset) {
    var pixels = _ledTexture.GetRawTextureData<Color32>();

    for (int led = 0; led < LedsPerSide; led++) {
      int row = startsAtTop ? LedsPerSide - 1 - led : led;
      int source = offset + led * 3;
      pixels[row * 2 + column] = new Color32(colors[source], colors[source + 1], colors[source + 2], 255);
    }
  }
}

using UnityEngine;

/// <summary>
/// Colors the dividers between the slider keys.
/// The slider board alternates between keys and dividers from right to left in BRG order,
/// so divider N sits right after key N.
/// </summary>
public class SliderDividerLEDs : MonoBehaviour {
  private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

  [SerializeField] private LEDManager ledManager;
  [Tooltip("Dividers from right to left.")]
  [SerializeField] private Renderer[] dividers;

  private readonly byte[] _colors = new byte[LEDParser.SliderBoardSize];
  private MaterialPropertyBlock _propertyBlock;
  private int _version;

  private void Start() {
    _propertyBlock = new MaterialPropertyBlock();
  }

  private void Update() {
    if (!ledManager.TryReadBoard(LEDParser.SliderBoard, _colors, ref _version)) return;

    for (int divider = 0; divider < dividers.Length; divider++) {
      int offset = (divider * 2 + 1) * 3;
      byte blue = _colors[offset];
      byte red = _colors[offset + 1];
      byte green = _colors[offset + 2];

      _propertyBlock.SetColor(BaseColorId, new Color32(red, green, blue, 255));
      dividers[divider].SetPropertyBlock(_propertyBlock);
    }
  }
}

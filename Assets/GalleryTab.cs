using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Buttonを使わず、Imageそのものでタップを受け取るタブ。
/// 透明部分も含め、四角い範囲全体でタップに反応する。
/// </summary>
[RequireComponent(typeof(Image))]
public class GalleryTab : MonoBehaviour, IPointerClickHandler, IPointerDownHandler, IPointerUpHandler
{
    public UnityEvent onClick;

    [Header("色")]
    public Color normalColor = new Color(0.5f, 0.5f, 0.5f); // 非選択は暗く
    public Color selectedColor = new Color(1f, 0.86f, 0.47f); // 選択中は明るい黄色
    public Color pressedColor = new Color(0.85f, 0.85f, 0.85f);

    [Header("透明部分の判定しきい値（0なら四角全体が反応）")]
    [Range(0f, 1f)]
    public float alphaHitTestThreshold = 0f;

    // 選択状態にはならないが常時明るく表示する（エンディングタブ用）
    private bool alwaysBright;

    private Image image;
    private Text label;
    private Color labelBaseColor;
    private bool isSelected;
    private bool isPressed;

    private void Awake()
    {
        image = GetComponent<Image>();
        label = GetComponentInChildren<Text>();
        if (label != null) labelBaseColor = label.color;
        image.raycastTarget = true;
        // しきい値0（四角全体が反応）のときは設定自体を行わない。
        // 設定すると、読み取り不可テクスチャで例外になるため。
        if (alphaHitTestThreshold > 0f)
            image.alphaHitTestMinimumThreshold = alphaHitTestThreshold;
        ApplyColor();
    }

    public void SetAlwaysBright(bool bright)
    {
        alwaysBright = bright;
        ApplyColor();
    }

    public void SetSelected(bool selected)
    {
        isSelected = selected;
        ApplyColor();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (onClick != null)
        {
            onClick.Invoke();
        }
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        isPressed = true;
        ApplyColor();
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        isPressed = false;
        ApplyColor();
    }

    private void OnDisable()
    {
        isPressed = false;
        ApplyColor();
    }

    private void ApplyColor()
    {
        if (image == null) return;
        image.color = isPressed ? pressedColor : (isSelected ? selectedColor : (alwaysBright ? Color.white : normalColor));
        // 名前テキストも非選択時は暗くして、選択中との差をはっきりさせる
        if (label != null)
        {
            float brightness = (isSelected || alwaysBright) ? 1f : 0.55f;
            label.color = new Color(labelBaseColor.r * brightness, labelBaseColor.g * brightness, labelBaseColor.b * brightness, labelBaseColor.a);
        }
    }
}

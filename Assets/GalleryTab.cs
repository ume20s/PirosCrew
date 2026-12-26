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
    public Color normalColor = Color.white;
    public Color selectedColor = new Color(1f, 0.86f, 0.47f); // 選択中は明るい黄色
    public Color pressedColor = new Color(0.85f, 0.85f, 0.85f);

    [Header("透明部分の判定しきい値（0なら四角全体が反応）")]
    [Range(0f, 1f)]
    public float alphaHitTestThreshold = 0f;

    private Image image;
    private bool isSelected;
    private bool isPressed;

    private void Awake()
    {
        image = GetComponent<Image>();
        image.raycastTarget = true;
        // しきい値0（四角全体が反応）のときは設定自体を行わない。
        // 設定すると、読み取り不可テクスチャで例外になるため。
        if (alphaHitTestThreshold > 0f)
            image.alphaHitTestMinimumThreshold = alphaHitTestThreshold;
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
        image.color = isPressed ? pressedColor : (isSelected ? selectedColor : normalColor);
    }
}

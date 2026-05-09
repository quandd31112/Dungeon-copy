using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(RectTransform))]
public class BeautifulButtonHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    [Header("Scale Settings")]
    [Tooltip("Kích thước khi di chuột vào")]
    public Vector3 hoverScale = new Vector3(1.1f, 1.1f, 1.1f);
    [Tooltip("Kích thước khi click chuột")]
    public Vector3 clickScale = new Vector3(0.9f, 0.9f, 0.9f);
    [Tooltip("Tốc độ chuyển đổi kích thước")]
    public float scaleSpeed = 18f;

    [Header("Position Settings")]
    public bool useLiftTransition = true;
    [Tooltip("Độ nhấc lên khi hover")]
    public Vector2 hoverOffset = new Vector2(0f, 6f);
    [Tooltip("Độ nén xuống khi click")]
    public Vector2 clickOffset = new Vector2(0f, -2f);
    [Tooltip("Tốc độ chuyển đổi vị trí")]
    public float positionSpeed = 18f;

    [Header("Color Settings (Optional)")]
    public bool useColorTransition = true;
    [Tooltip("Màu khi di chuột vào")]
    public Color hoverColor = new Color(0.8f, 0.8f, 0.8f, 1f);
    [Tooltip("Tốc độ chuyển đổi màu")]
    public float colorSpeed = 18f;

    // --- MỚI: CẤU HÌNH HIỆU ỨNG VIỀN (OUTLINE) ---
    [Header("Outline Settings (Optional)")]
    public bool useOutlineTransition = true;
    [Tooltip("Màu của viền khi hover (Ví dụ: Trắng với Alpha 50%)")]
    public Color hoverOutlineColor = new Color(1f, 1f, 1f, 0.5f); 
    [Tooltip("Độ dày của viền (X và Y)")]
    public Vector2 outlineThickness = new Vector2(3f, -3f);

    private Vector3 originalScale;
    private Vector3 targetScale;
    private Vector2 originalAnchoredPosition;
    private Vector2 targetAnchoredPosition;

    private Color originalColor;
    private Color targetColor;

    private Outline buttonOutline;
    private Color originalOutlineColor;
    private Color targetOutlineColor;

    private Graphic buttonGraphic;
    private RectTransform rectTransform;
    private Button button;
    private bool isPointerOver;
    private bool isLayoutDriven;

    void Awake()
    {
        CacheReferences();
        SyncVisualState();
    }

    void OnEnable()
    {
        CacheReferences();
        SyncVisualState();
    }

    void Update()
    {
        float deltaTime = Time.unscaledDeltaTime;

        // Phóng to / Thu nhỏ mượt mà
        transform.localScale = Vector3.Lerp(transform.localScale, targetScale, deltaTime * scaleSpeed);

        if (useLiftTransition && rectTransform != null)
        {
            if (!isLayoutDriven)
            {
                rectTransform.anchoredPosition = Vector2.Lerp(rectTransform.anchoredPosition, targetAnchoredPosition, deltaTime * positionSpeed);
            }
            else
            {
                originalAnchoredPosition = rectTransform.anchoredPosition;
                targetAnchoredPosition = originalAnchoredPosition;
            }
        }

        // Chuyển màu nền mượt mà
        if (useColorTransition && buttonGraphic != null)
        {
            buttonGraphic.color = Color.Lerp(buttonGraphic.color, targetColor, deltaTime * colorSpeed);
        }

        // Chuyển màu viền (hiện/ẩn) mượt mà
        if (useOutlineTransition && buttonOutline != null)
        {
            buttonOutline.effectColor = Color.Lerp(buttonOutline.effectColor, targetOutlineColor, deltaTime * colorSpeed);
        }
    }

    public void ApplyRuntimePreset(bool allowColorTransition = true)
    {
        CacheReferences();

        hoverScale = new Vector3(1.045f, 1.045f, 1f);
        clickScale = new Vector3(0.975f, 0.975f, 1f);
        scaleSpeed = 20f;

        useLiftTransition = true;
        hoverOffset = new Vector2(0f, 6f);
        clickOffset = new Vector2(0f, -1.5f);
        positionSpeed = 20f;

        useColorTransition = allowColorTransition && buttonGraphic != null;
        colorSpeed = 18f;

        useOutlineTransition = true;
        hoverOutlineColor = new Color(1f, 0.92f, 0.72f, 0.82f);
        outlineThickness = new Vector2(4f, -4f);

        SyncVisualState();
    }

    public void SyncVisualState()
    {
        CacheReferences();

        originalScale = transform.localScale;
        targetScale = originalScale;

        if (rectTransform != null)
        {
            originalAnchoredPosition = rectTransform.anchoredPosition;
            targetAnchoredPosition = originalAnchoredPosition;
        }

        if (buttonGraphic != null)
        {
            originalColor = buttonGraphic.color;
            targetColor = originalColor;
            hoverColor = Color.Lerp(originalColor, Color.white, 0.14f);
        }

        if (useOutlineTransition)
        {
            if (buttonOutline == null) buttonOutline = GetComponent<Outline>() ?? gameObject.AddComponent<Outline>();
            buttonOutline.effectDistance = outlineThickness;
            originalOutlineColor = new Color(hoverOutlineColor.r, hoverOutlineColor.g, hoverOutlineColor.b, 0f);
            targetOutlineColor = originalOutlineColor;
            buttonOutline.effectColor = originalOutlineColor;
        }
    }

    private void CacheReferences()
    {
        rectTransform = GetComponent<RectTransform>();
        buttonGraphic = GetComponent<Graphic>();
        button = GetComponent<Button>();
        isLayoutDriven = HasLayoutDrivenAncestor();

        if (useOutlineTransition && buttonOutline == null)
        {
            buttonOutline = GetComponent<Outline>() ?? gameObject.AddComponent<Outline>();
        }
    }

    private bool IsTouchPointer(PointerEventData eventData)
    {
        return eventData != null && Input.touchSupported && eventData.pointerId >= 0;
    }

    private bool CanInteract()
    {
        return button == null || button.interactable;
    }

    // Khi chuột di chuyển vào Button
    public void OnPointerEnter(PointerEventData eventData)
    {
        if (IsTouchPointer(eventData) || !CanInteract()) return;
        isPointerOver = true;
        targetScale = hoverScale;
        if (useLiftTransition && !isLayoutDriven) targetAnchoredPosition = originalAnchoredPosition + hoverOffset;
        if (useColorTransition) targetColor = hoverColor;
        if (useOutlineTransition) targetOutlineColor = hoverOutlineColor; // Bật viền sáng
    }

    // Khi chuột rời khỏi Button
    public void OnPointerExit(PointerEventData eventData)
    {
        if (IsTouchPointer(eventData)) return;
        isPointerOver = false;
        targetScale = originalScale;
        if (useLiftTransition) targetAnchoredPosition = originalAnchoredPosition;
        if (useColorTransition) targetColor = originalColor;
        if (useOutlineTransition) targetOutlineColor = originalOutlineColor; // Ẩn viền đi
    }

    // Khi nhấn chuột xuống
    public void OnPointerDown(PointerEventData eventData)
    {
        if (!CanInteract()) return;
        targetScale = clickScale;
        if (useLiftTransition && !isLayoutDriven) targetAnchoredPosition = originalAnchoredPosition + clickOffset;
    }

    // Khi nhả chuột ra
    public void OnPointerUp(PointerEventData eventData)
    {
        if (IsTouchPointer(eventData))
        {
            targetScale = originalScale;
            if (useColorTransition) targetColor = originalColor;
            if (useOutlineTransition) targetOutlineColor = originalOutlineColor;
            return;
        }

        targetScale = isPointerOver ? hoverScale : originalScale;
        if (useLiftTransition) targetAnchoredPosition = !isLayoutDriven && isPointerOver ? originalAnchoredPosition + hoverOffset : originalAnchoredPosition;
    }

    private void OnTransformParentChanged()
    {
        CacheReferences();
        SyncVisualState();
    }

    private bool HasLayoutDrivenAncestor()
    {
        Transform current = transform.parent;
        while (current != null)
        {
            if (current.GetComponent<LayoutGroup>() != null || current.GetComponent<ContentSizeFitter>() != null)
            {
                return true;
            }

            current = current.parent;
        }

        return false;
    }
}

[DisallowMultipleComponent]
[RequireComponent(typeof(RectTransform))]
public class SmoothPanelMotion : MonoBehaviour
{
    [Header("Motion")]
    public Vector2 hiddenOffset = new Vector2(0f, -24f);
    public Vector3 hiddenScale = new Vector3(0.985f, 0.985f, 1f);
    public float showDuration = 0.18f;
    public float hideDuration = 0.14f;
    public bool useUnscaledTime = true;

    private RectTransform rectTransform;
    private CanvasGroup canvasGroup;
    private Coroutine activeCoroutine;
    private Vector2 shownPosition;
    private Vector3 shownScale;
    private bool initialized;
    private bool isVisible;
    private bool isLayoutDriven;
    private bool targetVisible;

    public bool WantsToBeVisible
    {
        get
        {
            EnsureReferences();
            return targetVisible;
        }
    }

    public void Show()
    {
        EnsureReferences();
        targetVisible = true;

        if (isVisible && gameObject.activeSelf && activeCoroutine == null)
        {
            canvasGroup.alpha = 1f;
            canvasGroup.interactable = true;
            canvasGroup.blocksRaycasts = true;
            rectTransform.anchoredPosition = shownPosition;
            rectTransform.localScale = shownScale;
            return;
        }

        if (activeCoroutine != null) StopCoroutine(activeCoroutine);

        gameObject.SetActive(true);
        activeCoroutine = StartCoroutine(AnimateVisibility(true));
    }

    public void Hide()
    {
        EnsureReferences();
        targetVisible = false;

        if (!isVisible && !gameObject.activeInHierarchy) return;

        if (!gameObject.activeInHierarchy)
        {
            isVisible = false;
            return;
        }

        if (activeCoroutine != null) StopCoroutine(activeCoroutine);
        activeCoroutine = StartCoroutine(AnimateVisibility(false));
    }

    public void SyncShownState()
    {
        EnsureReferences();
        shownPosition = rectTransform.anchoredPosition;
        shownScale = rectTransform.localScale;
    }

    private void EnsureReferences()
    {
        if (rectTransform == null) rectTransform = GetComponent<RectTransform>();
        if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>() ?? gameObject.AddComponent<CanvasGroup>();
        isLayoutDriven = HasLayoutDrivenAncestor();

        if (initialized) return;

        shownPosition = rectTransform.anchoredPosition;
        shownScale = rectTransform.localScale;
        isVisible = gameObject.activeSelf;
        targetVisible = isVisible;

        if (isVisible)
        {
            canvasGroup.alpha = 1f;
            canvasGroup.interactable = true;
            canvasGroup.blocksRaycasts = true;
        }
        else
        {
            canvasGroup.alpha = 0f;
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;
        }

        initialized = true;
    }

    private IEnumerator AnimateVisibility(bool show)
    {
        EnsureReferences();

        Vector2 fromPosition = show
            ? (isLayoutDriven ? shownPosition : shownPosition + hiddenOffset)
            : rectTransform.anchoredPosition;
        Vector2 toPosition = isLayoutDriven
            ? shownPosition
            : (show ? shownPosition : shownPosition + hiddenOffset);
        Vector3 fromScale = show
            ? (isLayoutDriven ? shownScale : hiddenScale)
            : rectTransform.localScale;
        Vector3 toScale = isLayoutDriven
            ? shownScale
            : (show ? shownScale : hiddenScale);
        float fromAlpha = show ? 0f : canvasGroup.alpha;
        float toAlpha = show ? 1f : 0f;
        float duration = Mathf.Max(0.01f, show ? showDuration : hideDuration);

        if (show)
        {
            rectTransform.anchoredPosition = fromPosition;
            rectTransform.localScale = fromScale;
            canvasGroup.alpha = fromAlpha;
        }

        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float eased = show ? EaseOutCubic(t) : EaseInCubic(t);

            rectTransform.anchoredPosition = Vector2.LerpUnclamped(fromPosition, toPosition, eased);
            rectTransform.localScale = Vector3.LerpUnclamped(fromScale, toScale, eased);
            canvasGroup.alpha = Mathf.LerpUnclamped(fromAlpha, toAlpha, eased);
            yield return null;
        }

        rectTransform.anchoredPosition = toPosition;
        rectTransform.localScale = toScale;
        canvasGroup.alpha = toAlpha;

        isVisible = show;
        canvasGroup.interactable = show;
        canvasGroup.blocksRaycasts = show;
        activeCoroutine = null;

        if (!show)
        {
            gameObject.SetActive(false);
        }
    }

    private float EaseOutCubic(float t)
    {
        float inv = 1f - t;
        return 1f - inv * inv * inv;
    }

    private float EaseInCubic(float t)
    {
        return t * t * t;
    }

    private bool HasLayoutDrivenAncestor()
    {
        Transform current = transform.parent;
        while (current != null)
        {
            if (current.GetComponent<LayoutGroup>() != null || current.GetComponent<ContentSizeFitter>() != null)
            {
                return true;
            }

            current = current.parent;
        }

        return false;
    }
}

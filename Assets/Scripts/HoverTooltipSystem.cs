using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public readonly struct TooltipContent
{
    public readonly string Title;
    public readonly string Body;

    public TooltipContent(string title, string body)
    {
        Title = string.IsNullOrWhiteSpace(title) ? string.Empty : title.Trim();
        Body = string.IsNullOrWhiteSpace(body) ? string.Empty : body.Trim();
    }

    public bool IsEmpty => string.IsNullOrWhiteSpace(Title) && string.IsNullOrWhiteSpace(Body);
}

public class HoverTooltipSystem : MonoBehaviour
{
    private const float TooltipMaxWidth = 360f;
    private const float TooltipMinWidth = 120f;
    private const float TooltipPadding = 18f;
    private const float TooltipSpacing = 8f;
    private const float TooltipOffsetX = 22f;
    private const float TooltipOffsetY = -22f;
    private const int TooltipSortingOrder = 32760;

    public static HoverTooltipSystem Instance { get; private set; }

    private Canvas rootCanvas;
    private RectTransform canvasRect;
    private RectTransform tooltipRect;
    private TextMeshProUGUI titleText;
    private TextMeshProUGUI bodyText;
    private HoverTooltipTarget currentOwner;
    private Camera uiCamera;
    private Canvas tooltipCanvas;
    private GameObject activeTooltipPrefab;

    public static HoverTooltipSystem Ensure(Canvas canvas, TMP_FontAsset fontAsset, Material fontMaterial, GameObject tooltipPrefab = null)
    {
        if (canvas == null) return null;

        HoverTooltipSystem system = canvas.GetComponentInChildren<HoverTooltipSystem>(true);
        if (system == null)
        {
            GameObject go = new GameObject("HoverTooltipSystem", typeof(RectTransform));
            go.transform.SetParent(canvas.transform, false);
            system = go.AddComponent<HoverTooltipSystem>();
        }

        system.Configure(canvas, fontAsset, fontMaterial, tooltipPrefab);
        return system;
    }

    public void Configure(Canvas canvas, TMP_FontAsset fontAsset, Material fontMaterial, GameObject tooltipPrefab = null)
    {
        if (canvas == null) return;

        rootCanvas = canvas;
        canvasRect = canvas.transform as RectTransform;
        uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;

        if (Instance != null && Instance != this)
        {
            Instance.rootCanvas = canvas;
            Instance.canvasRect = canvasRect;
            Instance.uiCamera = uiCamera;
            Instance.EnsureTooltipLayer();
            Instance.EnsureTooltipUi(fontAsset, fontMaterial, tooltipPrefab);
            Destroy(gameObject);
            return;
        }

        Instance = this;
        EnsureTooltipLayer();
        EnsureTooltipUi(fontAsset, fontMaterial, tooltipPrefab);
        Hide();
    }

    public void Show(TooltipContent content, Vector2 screenPosition, HoverTooltipTarget owner)
    {
        if (content.IsEmpty || tooltipRect == null) return;

        currentOwner = owner;
        tooltipRect.gameObject.SetActive(true);
        BringTooltipLayerToFront();

        if (titleText != null)
        {
            titleText.gameObject.SetActive(!string.IsNullOrWhiteSpace(content.Title));
            titleText.text = content.Title;
        }

        if (bodyText != null)
        {
            bodyText.gameObject.SetActive(!string.IsNullOrWhiteSpace(content.Body));
            bodyText.text = content.Body;
        }

        ApplyTooltipPreferredSizes();
        LayoutRebuilder.ForceRebuildLayoutImmediate(tooltipRect);
        UpdatePosition(screenPosition);
    }

    public void UpdatePosition(Vector2 screenPosition)
    {
        if (tooltipRect == null || canvasRect == null || !tooltipRect.gameObject.activeSelf) return;

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenPosition, uiCamera, out Vector2 localPoint))
        {
            return;
        }

        Vector2 pivot = new Vector2(0f, 1f);
        Vector2 anchoredPosition = localPoint + new Vector2(TooltipOffsetX, TooltipOffsetY);
        Vector2 size = tooltipRect.rect.size;
        Vector2 canvasSize = canvasRect.rect.size;

        float minX = -canvasSize.x * 0.5f;
        float maxX = canvasSize.x * 0.5f - size.x;
        float minY = -canvasSize.y * 0.5f + size.y;
        float maxY = canvasSize.y * 0.5f;

        anchoredPosition.x = Mathf.Clamp(anchoredPosition.x, minX, maxX);
        anchoredPosition.y = Mathf.Clamp(anchoredPosition.y, minY, maxY);

        tooltipRect.pivot = pivot;
        tooltipRect.anchoredPosition = anchoredPosition;
    }

    public void Hide(HoverTooltipTarget owner = null)
    {
        if (owner != null && currentOwner != owner) return;

        currentOwner = null;
        if (tooltipRect != null) tooltipRect.gameObject.SetActive(false);
    }

    public bool IsShowingFor(HoverTooltipTarget owner)
    {
        return owner != null &&
               currentOwner == owner &&
               tooltipRect != null &&
               tooltipRect.gameObject.activeSelf;
    }

    private void EnsureTooltipLayer()
    {
        if (rootCanvas == null) return;

        if (transform.parent != rootCanvas.transform)
        {
            transform.SetParent(rootCanvas.transform, false);
        }

        RectTransform layerRect = transform as RectTransform;
        if (layerRect != null)
        {
            layerRect.anchorMin = Vector2.zero;
            layerRect.anchorMax = Vector2.one;
            layerRect.offsetMin = Vector2.zero;
            layerRect.offsetMax = Vector2.zero;
            layerRect.pivot = new Vector2(0.5f, 0.5f);
        }

        tooltipCanvas = GetComponent<Canvas>();
        if (tooltipCanvas == null) tooltipCanvas = gameObject.AddComponent<Canvas>();

        tooltipCanvas.overrideSorting = true;
        ApplyTooltipSorting();
        BringTooltipLayerToFront();
    }

    private void BringTooltipLayerToFront()
    {
        if (rootCanvas != null && transform.parent != rootCanvas.transform)
        {
            transform.SetParent(rootCanvas.transform, false);
        }

        transform.SetAsLastSibling();
        ApplyTooltipSorting();
        if (tooltipRect != null) tooltipRect.SetAsLastSibling();
    }

    private void ApplyTooltipSorting()
    {
        if (tooltipCanvas == null || rootCanvas == null) return;

        tooltipCanvas.sortingLayerID = rootCanvas.sortingLayerID;
        int targetOrder = Mathf.Max(rootCanvas.sortingOrder + 1000, TooltipSortingOrder);
        tooltipCanvas.sortingOrder = Mathf.Clamp(targetOrder, -32768, 32767);
    }

    private void EnsureTooltipUi(TMP_FontAsset fontAsset, Material fontMaterial, GameObject tooltipPrefab = null)
    {
        if (tooltipRect != null && activeTooltipPrefab == tooltipPrefab)
        {
            if (activeTooltipPrefab == null) ApplyFont(fontAsset, fontMaterial);
            return;
        }

        if (tooltipRect != null)
        {
            Destroy(tooltipRect.gameObject);
            tooltipRect = null;
            titleText = null;
            bodyText = null;
        }

        activeTooltipPrefab = tooltipPrefab;

        if (tooltipPrefab != null && TryCreatePrefabTooltipUi(tooltipPrefab, fontAsset, fontMaterial))
        {
            tooltipRect.gameObject.SetActive(false);
            return;
        }

        GameObject panel = new GameObject("TooltipPanel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter), typeof(LayoutElement));
        panel.transform.SetParent(transform, false);

        tooltipRect = panel.GetComponent<RectTransform>();
        tooltipRect.anchorMin = new Vector2(0.5f, 0.5f);
        tooltipRect.anchorMax = new Vector2(0.5f, 0.5f);
        tooltipRect.pivot = new Vector2(0f, 1f);

        Image background = panel.GetComponent<Image>();
        background.color = new Color32(0x12, 0x0C, 0x08, 0xEC);
        background.raycastTarget = false;

        CanvasGroup canvasGroup = panel.GetComponent<CanvasGroup>();
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        Outline outline = panel.AddComponent<Outline>();
        outline.effectColor = new Color32(0xC6, 0x9A, 0x5A, 0xFF);
        outline.effectDistance = new Vector2(2f, -2f);
        outline.useGraphicAlpha = false;

        VerticalLayoutGroup layout = panel.GetComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset((int)TooltipPadding, (int)TooltipPadding, (int)TooltipPadding, (int)TooltipPadding);
        layout.spacing = 8f;
        layout.childControlHeight = true;
        layout.childControlWidth = true;
        layout.childForceExpandHeight = false;
        layout.childForceExpandWidth = false;

        ContentSizeFitter fitter = panel.GetComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        LayoutElement panelLayout = panel.GetComponent<LayoutElement>();
        panelLayout.preferredWidth = TooltipMaxWidth;

        titleText = CreateTooltipText("Title", 28f, FontStyles.Bold, Color.black, fontAsset, fontMaterial);
        titleText.transform.SetParent(panel.transform, false);

        bodyText = CreateTooltipText("Body", 22f, FontStyles.Normal, Color.black, fontAsset, fontMaterial);
        bodyText.transform.SetParent(panel.transform, false);

        tooltipRect.gameObject.SetActive(false);
    }

    private bool TryCreatePrefabTooltipUi(GameObject tooltipPrefab, TMP_FontAsset fontAsset, Material fontMaterial)
    {
        if (tooltipPrefab == null) return false;

        GameObject panel = Instantiate(tooltipPrefab, transform, false);
        panel.name = tooltipPrefab.name;

        tooltipRect = panel.transform as RectTransform;
        if (tooltipRect == null)
        {
            Destroy(panel);
            return false;
        }

        tooltipRect.anchorMin = new Vector2(0.5f, 0.5f);
        tooltipRect.anchorMax = new Vector2(0.5f, 0.5f);
        tooltipRect.pivot = new Vector2(0f, 1f);

        CanvasGroup canvasGroup = panel.GetComponent<CanvasGroup>();
        if (canvasGroup == null) canvasGroup = panel.AddComponent<CanvasGroup>();
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        Graphic[] graphics = panel.GetComponentsInChildren<Graphic>(true);
        for (int i = 0; i < graphics.Length; i++)
        {
            if (graphics[i] != null) graphics[i].raycastTarget = false;
        }

        titleText = FindTooltipText(panel.transform, "Title");
        bodyText = FindTooltipText(panel.transform, "Body");

        TextMeshProUGUI[] texts = panel.GetComponentsInChildren<TextMeshProUGUI>(true);
        if (titleText == null && texts.Length > 0) titleText = texts[0];
        if (bodyText == null && texts.Length > 1) bodyText = texts[1];

        if (titleText == null)
        {
            titleText = CreateTooltipText("Title", 28f, FontStyles.Bold, Color.black, fontAsset, fontMaterial);
            titleText.transform.SetParent(panel.transform, false);
        }

        if (bodyText == null)
        {
            bodyText = CreateTooltipText("Body", 22f, FontStyles.Normal, Color.black, fontAsset, fontMaterial);
            bodyText.transform.SetParent(panel.transform, false);
        }

        ConfigureTooltipLayout(panel);
        return true;
    }

    private void ConfigureTooltipLayout(GameObject panel)
    {
        if (panel == null) return;

        VerticalLayoutGroup layout = panel.GetComponent<VerticalLayoutGroup>() ?? panel.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset((int)TooltipPadding, (int)TooltipPadding, (int)TooltipPadding, (int)TooltipPadding);
        layout.spacing = TooltipSpacing;
        layout.childControlHeight = true;
        layout.childControlWidth = true;
        layout.childForceExpandHeight = false;
        layout.childForceExpandWidth = false;

        ContentSizeFitter fitter = panel.GetComponent<ContentSizeFitter>() ?? panel.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        if (panel.GetComponent<LayoutElement>() == null) panel.AddComponent<LayoutElement>();
        ConfigureTooltipTextLayout(titleText);
        ConfigureTooltipTextLayout(bodyText);
    }

    private void ConfigureTooltipTextLayout(TextMeshProUGUI text)
    {
        if (text == null) return;

        if (text.GetComponent<LayoutElement>() == null) text.gameObject.AddComponent<LayoutElement>();
        text.raycastTarget = false;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.overflowMode = TextOverflowModes.Overflow;
    }

    private void ApplyTooltipPreferredSizes()
    {
        if (tooltipRect == null) return;

        ConfigureTooltipLayout(tooltipRect.gameObject);

        float maxContentWidth = Mathf.Max(TooltipMinWidth, TooltipMaxWidth - TooltipPadding * 2f);
        float preferredWidth = Mathf.Max(
            GetNaturalTextWidth(titleText),
            GetNaturalTextWidth(bodyText));
        float contentWidth = Mathf.Clamp(preferredWidth, TooltipMinWidth, maxContentWidth);

        ApplyTextPreferredSize(titleText, contentWidth);
        ApplyTextPreferredSize(bodyText, contentWidth);

        LayoutElement panelLayout = tooltipRect.GetComponent<LayoutElement>() ?? tooltipRect.gameObject.AddComponent<LayoutElement>();
        panelLayout.preferredWidth = contentWidth + TooltipPadding * 2f;
    }

    private float GetNaturalTextWidth(TextMeshProUGUI text)
    {
        if (text == null || !text.gameObject.activeSelf || string.IsNullOrWhiteSpace(text.text)) return 0f;
        return text.GetPreferredValues(text.text).x;
    }

    private void ApplyTextPreferredSize(TextMeshProUGUI text, float contentWidth)
    {
        if (text == null || !text.gameObject.activeSelf) return;

        LayoutElement layout = text.GetComponent<LayoutElement>() ?? text.gameObject.AddComponent<LayoutElement>();
        Vector2 preferred = text.GetPreferredValues(text.text, contentWidth, 0f);
        layout.preferredWidth = contentWidth;
        layout.preferredHeight = Mathf.Ceil(preferred.y);
    }

    private TextMeshProUGUI FindTooltipText(Transform root, string objectName)
    {
        if (root == null || string.IsNullOrWhiteSpace(objectName)) return null;

        Transform direct = root.Find(objectName);
        if (direct != null && direct.TryGetComponent(out TextMeshProUGUI directText)) return directText;

        TextMeshProUGUI[] texts = root.GetComponentsInChildren<TextMeshProUGUI>(true);
        for (int i = 0; i < texts.Length; i++)
        {
            if (texts[i] != null && string.Equals(texts[i].gameObject.name, objectName, StringComparison.OrdinalIgnoreCase))
            {
                return texts[i];
            }
        }

        return null;
    }

    private TextMeshProUGUI CreateTooltipText(string objectName, float fontSize, FontStyles fontStyle, Color color, TMP_FontAsset fontAsset, Material fontMaterial)
    {
        GameObject go = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI), typeof(LayoutElement));
        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);

        LayoutElement layout = go.GetComponent<LayoutElement>();
        layout.minWidth = 0f;

        tmp.fontSize = fontSize;
        tmp.fontStyle = fontStyle;
        tmp.color = color;
        tmp.alignment = TextAlignmentOptions.TopLeft;
        tmp.overflowMode = TextOverflowModes.Overflow;
        tmp.raycastTarget = false;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        tmp.outlineWidth = 0f;
        tmp.outlineColor = Color.clear;

        if (fontAsset != null) tmp.font = fontAsset;
        if (fontMaterial != null) tmp.fontSharedMaterial = fontMaterial;
        return tmp;
    }

    private void ApplyFont(TMP_FontAsset fontAsset, Material fontMaterial)
    {
        if (titleText != null)
        {
            if (fontAsset != null) titleText.font = fontAsset;
            if (fontMaterial != null) titleText.fontSharedMaterial = fontMaterial;
        }

        if (bodyText != null)
        {
            if (fontAsset != null) bodyText.font = fontAsset;
            if (fontMaterial != null) bodyText.fontSharedMaterial = fontMaterial;
        }
    }

    private void OnDisable()
    {
        if (Instance == this) Hide();
    }
}

public class HoverTooltipTarget : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerMoveHandler, IPointerDownHandler
{
    private Func<TooltipContent> resolver;

    public void SetStaticContent(string title, string body)
    {
        resolver = () => new TooltipContent(title, body);
    }

    public void SetResolver(Func<TooltipContent> tooltipResolver)
    {
        resolver = tooltipResolver;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        ShowTooltip(eventData);
    }

    public void OnPointerMove(PointerEventData eventData)
    {
        if (HoverTooltipSystem.Instance == null || !HoverTooltipSystem.Instance.IsShowingFor(this))
        {
            ShowTooltip(eventData);
            return;
        }

        HoverTooltipSystem.Instance.UpdatePosition(eventData.position);
    }

    private void ShowTooltip(PointerEventData eventData)
    {
        if (resolver == null) return;

        HoverTooltipSystem system = HoverTooltipSystem.Instance;
        if (system == null)
        {
            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas != null) system = HoverTooltipSystem.Ensure(canvas.rootCanvas != null ? canvas.rootCanvas : canvas, null, null);
        }

        if (system == null) return;

        TooltipContent content = resolver.Invoke();
        if (content.IsEmpty) return;

        system.Show(content, eventData.position, this);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        HoverTooltipSystem.Instance?.Hide(this);
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        HoverTooltipSystem.Instance?.Hide(this);
    }

    private void OnDisable()
    {
        HoverTooltipSystem.Instance?.Hide(this);
    }
}

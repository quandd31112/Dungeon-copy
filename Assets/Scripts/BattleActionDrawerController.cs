using System.Collections;
using UnityEngine;

public class BattleActionDrawerController
{
    private readonly MonoBehaviour coroutineHost;
    private readonly GameSceneUIStyler.BattleActionDrawerRefs refs;
    private readonly int hiddenDirection;

    private RectTransform panelRect;
    private CanvasGroup canvasGroup;
    private Coroutine activeCoroutine;
    private Vector2 openPosition;
    private Vector2 closedPosition;
    private bool initialized;
    private bool isOpen;

    public BattleActionDrawerController(MonoBehaviour coroutineHost, GameSceneUIStyler.BattleActionDrawerRefs refs, int hiddenDirection)
    {
        this.coroutineHost = coroutineHost;
        this.refs = refs;
        this.hiddenDirection = hiddenDirection < 0 ? -1 : 1;
    }

    public void Initialize()
    {
        if (initialized || refs == null || refs.panelRect == null) return;

        panelRect = refs.panelRect;
        canvasGroup = panelRect.GetComponent<CanvasGroup>() ?? panelRect.gameObject.AddComponent<CanvasGroup>();
        if (refs.useManualPositions)
        {
            openPosition = refs.openAnchoredPosition;
            closedPosition = refs.closedAnchoredPosition;
        }
        else
        {
            openPosition = panelRect.anchoredPosition;
            closedPosition = openPosition + Vector2.right * ResolveSlideDistance() * hiddenDirection;
        }

        initialized = true;

        SetOpen(refs.startsOpen, true);
    }

    public void Toggle()
    {
        Initialize();
        SetOpen(!isOpen, false);
    }

    public void SetOpen(bool open, bool instant = false)
    {
        Initialize();
        if (panelRect == null) return;

        if (activeCoroutine != null && coroutineHost != null)
        {
            coroutineHost.StopCoroutine(activeCoroutine);
            activeCoroutine = null;
        }

        if (instant || coroutineHost == null || !Application.isPlaying)
        {
            ApplyState(open);
            return;
        }

        if (open) panelRect.gameObject.SetActive(true);
        activeCoroutine = coroutineHost.StartCoroutine(Animate(open));
    }

    private IEnumerator Animate(bool open)
    {
        Vector2 from = panelRect.anchoredPosition;
        Vector2 to = open ? openPosition : closedPosition;
        float fromAlpha = canvasGroup != null ? canvasGroup.alpha : (open ? 0f : 1f);
        float toAlpha = open ? 1f : 0f;
        float duration = Mathf.Max(0.01f, refs != null ? refs.slideDuration : 0.22f);

        if (canvasGroup != null)
        {
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;
        }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float eased = open ? EaseOutCubic(t) : EaseInCubic(t);
            panelRect.anchoredPosition = Vector2.LerpUnclamped(from, to, eased);
            if (canvasGroup != null) canvasGroup.alpha = Mathf.LerpUnclamped(fromAlpha, toAlpha, eased);
            yield return null;
        }

        ApplyState(open);
        activeCoroutine = null;
    }

    private void ApplyState(bool open)
    {
        isOpen = open;
        if (panelRect == null) return;

        panelRect.gameObject.SetActive(true);
        panelRect.anchoredPosition = open ? openPosition : closedPosition;

        if (canvasGroup != null)
        {
            canvasGroup.alpha = open ? 1f : 0f;
            canvasGroup.interactable = open;
            canvasGroup.blocksRaycasts = open;
        }

        if (!open && refs != null && refs.hideWhenClosed)
        {
            panelRect.gameObject.SetActive(false);
        }
    }

    private float ResolveSlideDistance()
    {
        if (refs != null && refs.slideDistance > 0f) return refs.slideDistance;

        float width = panelRect != null ? Mathf.Abs(panelRect.rect.width) : 0f;
        if (width > 1f) return width;

        width = panelRect != null ? Mathf.Abs(panelRect.sizeDelta.x) : 0f;
        return width > 1f ? width : 260f;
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
}

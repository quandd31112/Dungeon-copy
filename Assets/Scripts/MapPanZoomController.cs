using UnityEngine;
using UnityEngine.EventSystems;

public class MapPanZoomController : MonoBehaviour, IBeginDragHandler, IDragHandler, IScrollHandler
{
    [SerializeField] private RectTransform viewport;
    [SerializeField] private RectTransform content;
    [SerializeField] private Vector2 minimumVisibleSize = new Vector2(1920f, 1080f);
    [SerializeField] private float minZoom = 1f;
    [SerializeField] private float maxZoom = 2.8f;
    [SerializeField] private float wheelZoomSpeed = 0.12f;
    [SerializeField] private float pinchZoomSpeed = 0.006f;

    private Vector2 lastDragPosition;
    private float lastPinchDistance;
    private bool pinching;
    private bool configuredOnce;

    public void Configure(RectTransform viewportRect, RectTransform contentRect, Vector2 minVisibleSize, float minScale, float maxScale, float wheelSpeed, float pinchSpeed)
    {
        viewport = viewportRect;
        content = contentRect;
        minimumVisibleSize = minVisibleSize;
        if (minimumVisibleSize.x <= 0f && minimumVisibleSize.y <= 0f)
        {
            minimumVisibleSize = new Vector2(1920f, 1080f);
        }
        minZoom = Mathf.Max(0.1f, minScale, CalculateMinimumVisibleZoom());
        maxZoom = Mathf.Max(minZoom, maxScale);
        wheelZoomSpeed = Mathf.Max(0.01f, wheelSpeed);
        pinchZoomSpeed = Mathf.Max(0.0001f, pinchSpeed);

        if (!configuredOnce)
        {
            content.localScale = Vector3.one * minZoom;
            content.anchoredPosition = Vector2.zero;
            configuredOnce = true;
        }

        ClampToBounds();
    }

    private float CalculateMinimumVisibleZoom()
    {
        if (content == null) return 1f;

        Vector2 contentSize = content.rect.size;
        float widthZoom = minimumVisibleSize.x > 0f && contentSize.x > 0f ? minimumVisibleSize.x / contentSize.x : 0f;
        float heightZoom = minimumVisibleSize.y > 0f && contentSize.y > 0f ? minimumVisibleSize.y / contentSize.y : 0f;

        return Mathf.Max(1f, widthZoom, heightZoom);
    }

    private void Update()
    {
        HandlePinchZoom();
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        lastDragPosition = eventData.position;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (content == null) return;
        if (Input.touchCount > 1) return;

        Vector2 delta = eventData.position - lastDragPosition;
        lastDragPosition = eventData.position;
        content.anchoredPosition += delta;
        ClampToBounds();
    }

    public void OnScroll(PointerEventData eventData)
    {
        if (content == null) return;

        float zoomDelta = eventData.scrollDelta.y * wheelZoomSpeed;
        if (Mathf.Approximately(zoomDelta, 0f)) return;

        ZoomAtScreenPoint(eventData.position, content.localScale.x + zoomDelta, eventData.pressEventCamera);
    }

    public void ResetView()
    {
        if (content == null) return;

        content.localScale = Vector3.one * minZoom;
        content.anchoredPosition = Vector2.zero;
        ClampToBounds();
    }

    private void HandlePinchZoom()
    {
        if (content == null || Input.touchCount != 2)
        {
            pinching = false;
            return;
        }

        Touch first = Input.GetTouch(0);
        Touch second = Input.GetTouch(1);
        float distance = Vector2.Distance(first.position, second.position);
        Vector2 midpoint = (first.position + second.position) * 0.5f;

        if (!pinching)
        {
            lastPinchDistance = distance;
            pinching = true;
            return;
        }

        float zoomDelta = (distance - lastPinchDistance) * pinchZoomSpeed;
        lastPinchDistance = distance;
        if (Mathf.Approximately(zoomDelta, 0f)) return;

        ZoomAtScreenPoint(midpoint, content.localScale.x + zoomDelta, null);
    }

    private void ZoomAtScreenPoint(Vector2 screenPoint, float targetZoom, Camera eventCamera)
    {
        if (viewport == null || content == null) return;

        float oldZoom = content.localScale.x;
        float newZoom = Mathf.Clamp(targetZoom, minZoom, maxZoom);
        if (Mathf.Approximately(oldZoom, newZoom)) return;

        RectTransformUtility.ScreenPointToLocalPointInRectangle(content, screenPoint, eventCamera, out Vector2 contentPointBefore);
        content.localScale = Vector3.one * newZoom;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(content, screenPoint, eventCamera, out Vector2 contentPointAfter);

        Vector2 localDelta = contentPointAfter - contentPointBefore;
        content.anchoredPosition += localDelta * newZoom;
        ClampToBounds();
    }

    private void ClampToBounds()
    {
        if (viewport == null || content == null) return;

        Vector2 viewportSize = viewport.rect.size;
        Vector2 contentSize = content.rect.size * content.localScale.x;
        Vector2 position = content.anchoredPosition;

        position.x = ClampAxis(position.x, contentSize.x, viewportSize.x);
        position.y = ClampAxis(position.y, contentSize.y, viewportSize.y);
        content.anchoredPosition = position;
    }

    private float ClampAxis(float value, float contentSize, float viewportSize)
    {
        if (contentSize <= viewportSize) return 0f;

        float limit = (contentSize - viewportSize) * 0.5f;
        return Mathf.Clamp(value, -limit, limit);
    }
}

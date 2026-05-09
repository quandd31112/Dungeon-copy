using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class ItemSlotFrameVisual : MonoBehaviour
{
    [Header("Frame Target")]
    [SerializeField] private Image frameImage;

    [Header("Item Target")]
    [SerializeField] private Image itemImage;

    [Header("Frame Sprites")]
    [SerializeField] private Sprite normalFrameSprite;
    [SerializeField] private Sprite selectedFrameSprite;

    [Header("Selection Motion")]
    [SerializeField] private bool scaleRootWhenSelected = true;
    [SerializeField] private float selectedScale = 1.08f;
    [SerializeField] private bool setNativeSizeOnApply = false;

    [Header("Skill Node Reachability")]
    [SerializeField, FormerlySerializedAs("notActivatedObject")]
    private GameObject unreachableObject;

    private Sprite initialFrameSprite;
    private Color initialFrameColor = Color.white;
    private bool hasInitialFrame;

    public Image FrameImage => ResolveFrameImage();
    public Image ItemImage => ResolveItemImage();

    public bool IsFrameImage(Image image)
    {
        return image != null && image == ResolveFrameImage();
    }

    public bool ApplySelectedState(bool selected)
    {
        Image target = ResolveFrameImage();
        Sprite stateSprite = GetStateSprite(selected);
        Sprite spriteToApply = ResolveSprite(selected);
        bool hasAnyStateSprite = normalFrameSprite != null || selectedFrameSprite != null;

        if (target != null)
        {
            if (spriteToApply != null)
            {
                target.sprite = spriteToApply;
                target.color = Color.white;
                if (setNativeSizeOnApply) target.SetNativeSize();
            }
            else if (hasInitialFrame && hasAnyStateSprite)
            {
                target.sprite = initialFrameSprite;
                target.color = initialFrameColor;
            }
        }

        if (scaleRootWhenSelected && transform is RectTransform rectTransform)
        {
            rectTransform.localScale = selected
                ? Vector3.one * Mathf.Max(0.01f, selectedScale)
                : Vector3.one;
        }

        return target != null && stateSprite != null;
    }

    public void ApplySkillNodeReachabilityState(bool isUnlocked, bool isReachable)
    {
        if (unreachableObject != null)
        {
            unreachableObject.SetActive(!isUnlocked && !isReachable);
        }
    }

    private void Reset()
    {
        ResolveFrameImage();
        ResolveItemImage();
    }

    private void Awake()
    {
        Image target = ResolveFrameImage();
        if (target != null)
        {
            initialFrameSprite = target.sprite;
            initialFrameColor = target.color;
            hasInitialFrame = true;
        }
        ApplySelectedState(false);
    }

    private void OnValidate()
    {
        ResolveFrameImage();
        ResolveItemImage();
    }

    private Image ResolveFrameImage()
    {
        if (frameImage != null) return frameImage;

        Transform frameTransform = transform.Find("Khung") ??
                                   transform.Find("Frame") ??
                                   transform.Find("Border");
        if (frameTransform != null)
        {
            frameImage = frameTransform.GetComponent<Image>();
        }

        if (frameImage == null)
        {
            frameImage = GetComponent<Image>();
        }

        return frameImage;
    }

    private Image ResolveItemImage()
    {
        if (itemImage != null && !IsFrameImage(itemImage)) return itemImage;

        Transform iconTransform = transform.Find("Icon") ?? transform.Find("Image");
        if (iconTransform != null)
        {
            Image icon = iconTransform.GetComponent<Image>();
            if (icon != null && !IsFrameImage(icon))
            {
                itemImage = icon;
                return itemImage;
            }
        }

        Image rootImage = GetComponent<Image>();
        if (rootImage != null && !IsFrameImage(rootImage))
        {
            itemImage = rootImage;
            return itemImage;
        }

        Image[] images = GetComponentsInChildren<Image>(true);
        foreach (Image image in images)
        {
            if (image != null && !IsFrameImage(image))
            {
                itemImage = image;
                return itemImage;
            }
        }

        return null;
    }

    private Sprite GetStateSprite(bool selected)
    {
        return selected ? selectedFrameSprite : normalFrameSprite;
    }

    private Sprite ResolveSprite(bool selected)
    {
        Sprite stateSprite = GetStateSprite(selected);
        if (stateSprite != null) return stateSprite;
        if (normalFrameSprite != null) return normalFrameSprite;
        return null;
    }
}

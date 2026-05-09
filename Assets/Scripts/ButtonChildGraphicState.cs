using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
[RequireComponent(typeof(Button))]
public class ButtonChildGraphicState : MonoBehaviour
{
    [Header("Disabled Visual")]
    [SerializeField] private bool disableNativeColorTint = true;
    [SerializeField, Range(0.05f, 1f)] private float disabledAlpha = 0.55f;
    [SerializeField, Range(0f, 1f)] private float disabledTintStrength = 0.45f;
    [SerializeField] private Color disabledTint = new Color(0.58f, 0.58f, 0.58f, 1f);

    [Header("Shadow Handling")]
    [SerializeField, Range(0f, 1f)] private float disabledShadowAlpha = 0.22f;
    [SerializeField] private string[] shadowNameParts = { "shadow", "shade", "bong" };

    private readonly List<GraphicState> graphics = new List<GraphicState>();
    private readonly Dictionary<Graphic, Color> rememberedEnabledColors = new Dictionary<Graphic, Color>();
    private Button button;
    private bool lastInteractable = true;
    private int lastChildCount = -1;

    public static ButtonChildGraphicState Ensure(Button targetButton, bool forceNativeTintOff = false)
    {
        if (targetButton == null) return null;

        bool shouldInstall = forceNativeTintOff || HasMultipleImages(targetButton);
        if (!shouldInstall) return null;

        ButtonChildGraphicState state = targetButton.GetComponent<ButtonChildGraphicState>() ??
                                        targetButton.gameObject.AddComponent<ButtonChildGraphicState>();
        state.disableNativeColorTint = forceNativeTintOff || HasMultipleImages(targetButton);
        state.RebuildTargets();
        state.ApplyNativeTintPolicy();
        return state;
    }

    public void RestoreEnabledVisualsNow(Color targetGraphicNormalColor)
    {
        if (button == null) button = GetComponent<Button>();
        if (button != null && button.targetGraphic != null)
        {
            rememberedEnabledColors[button.targetGraphic] = targetGraphicNormalColor;
            button.targetGraphic.color = targetGraphicNormalColor;
        }

        RebuildTargets();
        RestoreEnabledColors();
        CaptureEnabledColors();
        lastInteractable = button == null || button.interactable;
    }

    private static bool HasMultipleImages(Button targetButton)
    {
        if (targetButton == null) return false;
        Image[] images = targetButton.GetComponentsInChildren<Image>(true);
        return images != null && images.Length > 1;
    }

    private void Awake()
    {
        button = GetComponent<Button>();
        RebuildTargets();
        ApplyNativeTintPolicy();
    }

    private void OnEnable()
    {
        lastInteractable = true;
        RebuildTargets();
        ApplyCurrentState();
    }

    private void OnTransformChildrenChanged()
    {
        RebuildTargets();
    }

    private void LateUpdate()
    {
        if (transform.childCount != lastChildCount) RebuildTargets();
        ApplyCurrentState();
    }

    private void ApplyNativeTintPolicy()
    {
        if (button == null) button = GetComponent<Button>();
        if (button != null && disableNativeColorTint && button.transition == Selectable.Transition.ColorTint)
        {
            button.transition = Selectable.Transition.None;
        }
    }

    private void RebuildTargets()
    {
        if (button == null) button = GetComponent<Button>();

        graphics.Clear();
        Graphic[] foundGraphics = GetComponentsInChildren<Graphic>(true);
        for (int i = 0; i < foundGraphics.Length; i++)
        {
            Graphic graphic = foundGraphics[i];
            if (graphic == null) continue;
            Color enabledColor = rememberedEnabledColors.TryGetValue(graphic, out Color rememberedColor)
                ? rememberedColor
                : graphic.color;
            if (button == null || button.interactable) rememberedEnabledColors[graphic] = enabledColor;
            graphics.Add(new GraphicState(graphic, IsShadowGraphic(graphic, enabledColor), enabledColor));
        }

        lastChildCount = transform.childCount;
    }

    private void ApplyCurrentState()
    {
        if (button == null) button = GetComponent<Button>();
        bool interactable = button == null || button.interactable;

        if (interactable)
        {
            if (!lastInteractable) RestoreEnabledColors();
            CaptureEnabledColors();
        }
        else
        {
            if (lastInteractable) CaptureEnabledColors();
            ApplyDisabledColors();
        }

        lastInteractable = interactable;
    }

    private void CaptureEnabledColors()
    {
        for (int i = 0; i < graphics.Count; i++)
        {
            GraphicState state = graphics[i];
            if (state.graphic == null) continue;
            state.enabledColor = state.graphic.color;
            state.isShadow = IsShadowGraphic(state.graphic, state.enabledColor);
            rememberedEnabledColors[state.graphic] = state.enabledColor;
            graphics[i] = state;
        }
    }

    private void RestoreEnabledColors()
    {
        for (int i = 0; i < graphics.Count; i++)
        {
            GraphicState state = graphics[i];
            if (state.graphic == null) continue;
            state.graphic.color = state.enabledColor;
        }
    }

    private void ApplyDisabledColors()
    {
        for (int i = 0; i < graphics.Count; i++)
        {
            GraphicState state = graphics[i];
            if (state.graphic == null) continue;

            Color baseColor = state.enabledColor;
            Color disabledColor;
            if (state.isShadow)
            {
                disabledColor = baseColor;
                disabledColor.a *= disabledShadowAlpha;
            }
            else
            {
                disabledColor = Color.Lerp(baseColor, disabledTint, disabledTintStrength);
                disabledColor.a = baseColor.a * disabledAlpha;
            }

            state.graphic.color = disabledColor;
        }
    }

    private bool IsShadowGraphic(Graphic graphic)
    {
        return IsShadowGraphic(graphic, graphic != null ? graphic.color : Color.white);
    }

    private bool IsShadowGraphic(Graphic graphic, Color color)
    {
        if (graphic == null) return false;

        string objectName = graphic.gameObject.name.ToLowerInvariant();
        if (shadowNameParts != null)
        {
            for (int i = 0; i < shadowNameParts.Length; i++)
            {
                string namePart = shadowNameParts[i];
                if (!string.IsNullOrWhiteSpace(namePart) &&
                    objectName.Contains(namePart.Trim().ToLowerInvariant()))
                {
                    return true;
                }
            }
        }

        if (graphic is TextMeshProUGUI) return false;

        float averageRgb = (color.r + color.g + color.b) / 3f;
        return averageRgb < 0.18f && color.a > 0.15f;
    }

    private struct GraphicState
    {
        public Graphic graphic;
        public bool isShadow;
        public Color enabledColor;

        public GraphicState(Graphic graphic, bool isShadow, Color enabledColor)
        {
            this.graphic = graphic;
            this.isShadow = isShadow;
            this.enabledColor = enabledColor;
        }
    }
}

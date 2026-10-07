using UnityEngine;

namespace Souls.UI
{
    /// <summary>
    /// Bar fill driven by width instead of Image.fillAmount, so a generated HUD needs no sprite asset:
    /// fillAmount only works on images that actually carry a sprite.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class BarFill : MonoBehaviour
    {
        RectTransform _rect;
        float fullWidth;

        public float Percent { get; private set; } = 1f;

        void Awake()
        {
            _rect = (RectTransform)transform;
            fullWidth = _rect.sizeDelta.x;
        }

        public void SetPercent(float value)
        {
            float clamped = Mathf.Clamp01(value);
            if (Mathf.Approximately(clamped, Percent)) return;
            Percent = clamped;
            Vector2 size = _rect.sizeDelta;
            size.x = fullWidth * clamped;
            _rect.sizeDelta = size;
        }
    }
}

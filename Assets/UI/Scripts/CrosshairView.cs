using UnityEngine;

namespace CodMovementShooter.UI
{
    /// <summary>
    /// Four-arm crosshair that expands while firing or moving quickly.
    /// </summary>
    public sealed class CrosshairView : MonoBehaviour
    {
        [Header("Arms")]
        [SerializeField] private RectTransform top;
        [SerializeField] private RectTransform bottom;
        [SerializeField] private RectTransform left;
        [SerializeField] private RectTransform right;

        [Header("Layout")]
        [SerializeField] private float baseGap = 6f;
        [SerializeField] private float maxExtraGap = 18f;
        [SerializeField] private float armLength = 14f;
        [SerializeField] private float armThickness = 2f;

        [Header("Dynamics")]
        [SerializeField] private float fireImpulse = 0.55f;
        [SerializeField] private float movementSpeedForFullExpand = 12f;
        [SerializeField] private float expandLerp = 14f;
        [SerializeField] private float recoverLerp = 8f;

        private float _fireExpand;
        private float _movementExpand;
        private float _currentExtra;
        private bool _ironAdsCompact;

        public void BindArms(RectTransform topArm, RectTransform bottomArm, RectTransform leftArm, RectTransform rightArm)
        {
            top = topArm;
            bottom = bottomArm;
            left = leftArm;
            right = rightArm;
            ApplyGap(ActiveBaseGap);
        }

        /// <summary>
        /// While aiming bare irons, shrink the four arms so the mark sits inside the peep as a plus —
        /// not a thick white ring that reads as a debug overlay.
        /// </summary>
        public void SetIronAdsCompact(bool compact)
        {
            if (_ironAdsCompact == compact)
                return;
            _ironAdsCompact = compact;
            ApplyGap(ActiveBaseGap + _currentExtra * ActiveMaxExtra);
        }

        private float ActiveBaseGap => _ironAdsCompact ? 3f : baseGap;
        private float ActiveMaxExtra => _ironAdsCompact ? 6f : maxExtraGap;
        private float ActiveArmLength => _ironAdsCompact ? 7f : armLength;
        private float ActiveArmThickness => _ironAdsCompact ? 1.5f : armThickness;

        public void NotifyFired()
        {
            _fireExpand = Mathf.Clamp01(_fireExpand + fireImpulse);
        }

        public void SetMovementSpeed(float horizontalSpeed)
        {
            float denom = Mathf.Max(0.01f, movementSpeedForFullExpand);
            _movementExpand = Mathf.Clamp01(horizontalSpeed / denom);
        }

        private void LateUpdate()
        {
            float target = Mathf.Clamp01(Mathf.Max(_fireExpand, _movementExpand * 0.85f));
            float lerp = target > _currentExtra ? expandLerp : recoverLerp;
            _currentExtra = Mathf.MoveTowards(_currentExtra, target, lerp * Time.deltaTime);
            _fireExpand = Mathf.MoveTowards(_fireExpand, 0f, recoverLerp * Time.deltaTime);

            ApplyGap(ActiveBaseGap + _currentExtra * ActiveMaxExtra);
        }

        private void ApplyGap(float gap)
        {
            float length = ActiveArmLength;
            float thickness = ActiveArmThickness;
            if (top != null)
            {
                top.sizeDelta = new Vector2(thickness, length);
                top.anchoredPosition = new Vector2(0f, gap + length * 0.5f);
            }

            if (bottom != null)
            {
                bottom.sizeDelta = new Vector2(thickness, length);
                bottom.anchoredPosition = new Vector2(0f, -(gap + length * 0.5f));
            }

            if (left != null)
            {
                left.sizeDelta = new Vector2(length, thickness);
                left.anchoredPosition = new Vector2(-(gap + length * 0.5f), 0f);
            }

            if (right != null)
            {
                right.sizeDelta = new Vector2(length, thickness);
                right.anchoredPosition = new Vector2(gap + length * 0.5f, 0f);
            }
        }
    }
}

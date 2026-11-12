using Godot;

namespace Game.MeltingPot
{
    public class FillController
    {
        private ShaderMaterial _material;
        private string _parameterName;
        private bool _invert;

        private Node _owner;
        private float _duration;
        private Tween.TransitionType _transition;
        private Tween.EaseType _ease;

        private Tween _activeTween;
        private float _currentValue;

        public void Initialize(
            Node owner,
            CanvasItem fillVisual,
            string parameterName,
            bool invert,
            float duration = 0.3f,
            Tween.TransitionType transition = Tween.TransitionType.Cubic,
            Tween.EaseType ease = Tween.EaseType.Out)
        {
            _owner = owner;
            _parameterName = parameterName;
            _invert = invert;
            _duration = duration;
            _transition = transition;
            _ease = ease;

            _material = fillVisual?.Material as ShaderMaterial;
            if (fillVisual != null && _material == null)
                GD.PushWarning("FillController: у fillVisual не назначен ShaderMaterial.");

            // Начальное значение — читаем из материала, чтобы не было скачка.
            _currentValue = 0f;
            if (_material != null)
            {
                var p = _material.GetShaderParameter(_parameterName);
                if (p.VariantType == Variant.Type.Float)
                    _currentValue = p.AsSingle();
            }
        }

        public void UpdateProgress(int totalRequired, int remaining)
        {
            float done = totalRequired > 0
                ? (float)(totalRequired - remaining) / totalRequired
                : 0f;

            float target = _invert ? 1f - done : done;
            AnimateTo(target);
        }

        /// <summary>Плавно установить значение (0..1).</summary>
        public void SetRawPercent(float percent01)
        {
            AnimateTo(Mathf.Clamp(percent01, 0f, 1f));
        }

        /// <summary>Мгновенно установить значение (0..1), без анимации.</summary>
        public void SetRawPercentInstant(float percent01)
        {
            ApplyValue(Mathf.Clamp(percent01, 0f, 1f));
        }

        private void AnimateTo(float target)
        {
            if (_material == null) return;

            target = Mathf.Clamp(target, 0f, 1f);

            if (_activeTween != null && _activeTween.IsValid())
                _activeTween.Kill();

            // Если анимация недоступна/не имеет смысла — ставим сразу.
            if (_owner == null || _owner.GetTree() == null
                || _duration <= 0f
                || Mathf.IsEqualApprox(_currentValue, target))
            {
                ApplyValue(target);
                return;
            }

            _activeTween = _owner.CreateTween();
            _activeTween
                .TweenMethod(
                    Callable.From<float>(ApplyValue),
                    _currentValue,
                    target,
                    _duration)
                .SetTrans(_transition)
                .SetEase(_ease);
        }

        private void ApplyValue(float v)
        {
            _currentValue = Mathf.Clamp(v, 0f, 1f);
            _material?.SetShaderParameter(_parameterName, _currentValue);
        }
    }
}
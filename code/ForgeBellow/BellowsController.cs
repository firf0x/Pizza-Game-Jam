using Game.Shop;
using Godot;

namespace Game.Lib
{
    [GlobalClass]
    public partial class BellowsController : Node2D
    {
        [ExportGroup("Interaction")]
        [Export] public Node HandleNode { get; set; }

        [ExportGroup("Bellows Sprite")]
        [Export] public Sprite2D BellowsSprite { get; set; }
        
        [ExportGroup("Scale Settings")]
        // Насколько текстура вытянута по Y, когда ручка ПОДНЯТА (в покое)
        [Export] public float ScaleYWhenUp { get; set; } = 2.0f; 
        
        // Насколько текстура сжата по Y, когда ручка ОПУЩЕНА до предела
        [Export] public float ScaleYWhenDown { get; set; } = 1.0f; 

        [ExportGroup("Fill")]
        [Export] public float FillPerPixel { get; set; } = 0.005f;

        [ExportGroup("Sounds")]
        [Export] public AudioStreamPlayer2D PumpSound { get; set; }

        [Signal] public delegate void PumpedEventHandler(float fillAmount);

        private BellowsHandle _handle;
        private float _lastDisplacement;

        private Vector2 _spriteBasePos;
        private Vector2 _spriteBaseScale;
        private float _spriteTexHeight;

        public override void _Ready()
        {
            if (HandleNode is BellowsHandle h)
            {
                _handle = h;
                _lastDisplacement = h.CurrentDisplacementY;
            }
            else if (HandleNode != null)
            {
                GD.PushError($"[BellowsController] HandleNode '{HandleNode.Name}' не является BellowsHandle.");
            }

            if (BellowsSprite != null)
            {
                _spriteBasePos = BellowsSprite.Position;
                _spriteBaseScale = BellowsSprite.Scale;

                if (BellowsSprite.Texture != null)
                    _spriteTexHeight = BellowsSprite.Texture.GetHeight();

                // Сразу ставим в начальное (раскрытое) состояние
                ApplySprite(0f);
            }
            else
            {
                GD.PushError("[BellowsController] BellowsSprite не назначен.");
            }
        }

        public override void _PhysicsProcess(double delta)
        {
            if (_handle == null) return;

            float disp = _handle.CurrentDisplacementY;
            float progress = _handle.NormalizedProgress; // от 0.0 до 1.0

            if (BellowsSprite != null)
                ApplySprite(progress);

            float deltaDisp = disp - _lastDisplacement;
            if (deltaDisp > 0.001f && _handle.IsHeld)
            {
                float effectiveFill = FillPerPixel * UpgradeSystem.HeatingMultiplier;
                EmitSignal(SignalName.Pumped, deltaDisp * effectiveFill);

                if (PumpSound != null && !PumpSound.Playing)
                    PumpSound.Play();
            }

            _lastDisplacement = disp;
        }

        private void ApplySprite(float progress)
        {
            // Высчитываем текущий множитель скейла: 
            // progress = 0 (сверху) -> ScaleYWhenUp
            // progress = 1 (снизу)  -> ScaleYWhenDown
            float currentMultiplier = Mathf.Lerp(ScaleYWhenUp, ScaleYWhenDown, progress);
            float currentScaleY = _spriteBaseScale.Y * currentMultiplier;

            // Магия для удержания НИЗА текстуры на месте:
            // Так как Sprite2D имеет галочку Centered (центр по середине), 
            // при изменении высоты центр смещается, и низ уезжает. 
            // Этот расчет компенсирует смещение, прибивая низ к полу.
            float offsetY = (_spriteTexHeight / 2f) * (_spriteBaseScale.Y - currentScaleY);

            BellowsSprite.Scale = new Vector2(_spriteBaseScale.X, currentScaleY);
            BellowsSprite.Position = _spriteBasePos + new Vector2(0, offsetY);
        }
    }
}
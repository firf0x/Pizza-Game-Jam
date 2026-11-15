using Godot;

namespace Game.Player
{
    public partial class HandVisualController : Node
    {
        [ExportGroup("Hand Settings")]
        [Export] public HandType HandSide { get; set; } = HandType.None; // В инспекторе укажите Left или Right!

        [ExportGroup("Hand Sprites")]
        [Export] public Sprite2D HandSprite { get; set; }
        
        [ExportGroup("Player Sprites")]
        [Export] public Sprite2D PlayerSprite { get; set; }

        [ExportGroup("Hand Textures")]
        [Export] public Texture2D HandIdleTexture { get; set; }
        [Export] public Texture2D HandHoldTexture { get; set; }
        [Export] public Texture2D HandErrorTexture { get; set; }

        [ExportGroup("Settings")]
        [Export] public float ErrorFlashDuration { get; set; } = 0.5f;

        private Timer _errorTimer;
        private bool _isHolding;

        public override void _Ready()
        {
            _errorTimer = new Timer { OneShot = true, WaitTime = ErrorFlashDuration };
            AddChild(_errorTimer);
            _errorTimer.Timeout += UpdateHandTexture;

            HandSelection.HandChanged += OnHandChanged;
            
            // Принудительно применяем текущее состояние
            OnHandChanged(HandSelection.ActiveHand);
            UpdateHandTexture();
        }

        public override void _ExitTree()
        {
            HandSelection.HandChanged -= OnHandChanged;
        }

        private void OnHandChanged(HandType type)
        {
            if (PlayerSprite == null) return;

            // Если вы хотите, чтобы в покое (None) был кадр 0, замените 1 на 0
            PlayerSprite.Frame = type switch
            {
                HandType.Left  => 0,
                HandType.None  => 1, 
                HandType.Right => 2,
                _              => 1
            };
        }

        public void SetHolding()
        {
            _isHolding = true;
            UpdateHandTexture();
            HandSelection.SetHolding(HandSide, true);
        }

        public void SetIdle()
        {
            _isHolding = false;
            UpdateHandTexture();
            HandSelection.SetHolding(HandSide, false);
        }

        public void ShowError()
        {
            if (HandSprite == null) return;
            HandSprite.Texture = HandErrorTexture;
            _errorTimer.Start();
        }

        private void UpdateHandTexture()
        {
            if (HandSprite == null) return;
            HandSprite.Texture = _isHolding ? HandHoldTexture : HandIdleTexture;
        }
    }
}
using Game.Audio;
using Game.Shop;
using Game.Utils;
using Godot;

namespace Game.UI
{
    public partial class ShopUI : CanvasLayer
    {
        [Export] public Control Root          { get; set; }
        [Export] public Button  ToggleButton  { get; set; }
        [Export] public Button  CloseButton   { get; set; }
        [Export] public Label   ScoreLabel    { get; set; }
        [Export] public Godot.Collections.Array<ShopItemUI> Items { get; set; } = new();
        [Export] public bool    PauseOnOpen   { get; set; } = true;

        private bool _isOpen;

        public bool IsOpen => _isOpen;

        public override void _Ready()
        {
            ProcessMode = ProcessModeEnum.Always;

            if (ToggleButton != null) ToggleButton.Pressed += OnTogglePressed;
            if (CloseButton  != null) CloseButton.Pressed  += OnTogglePressed;

            ScoreSystem.ScoreChanged     += OnScoreChanged;
            UpgradeSystem.LevelChanged   += OnLevelChanged;

            SetOpen(false);
        }

        public override void _ExitTree()
        {
            ScoreSystem.ScoreChanged   -= OnScoreChanged;
            UpgradeSystem.LevelChanged -= OnLevelChanged;
        }

        public override void _Input(InputEvent @event)
        {
            if (_isOpen && @event.IsActionPressed("ui_cancel"))
                SetOpen(false);
        }

        private void OnTogglePressed()
        {
            AudioManager.Instance?.PlayButton();
            SetOpen(!_isOpen);
        }

        public void SetOpen(bool open)
        {
            _isOpen = open;

            if (Root != null)
                Root.Visible = open;

            if (PauseOnOpen)
                GetTree().Paused = open;

            if (open)
                RefreshAll();
        }

        private void OnScoreChanged(int _)        => RefreshAll();
        private void OnLevelChanged(UpgradeType _, int __) => RefreshAll();

        private void RefreshAll()
        {
            if (ScoreLabel != null)
                ScoreLabel.Text = $"Очки: {ScoreSystem.Current}";

            if (Items == null) return;

            for (int i = 0; i < Items.Count; i++)
                Items[i]?.Refresh();
        }
    }
}
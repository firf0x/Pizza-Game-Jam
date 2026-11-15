using Game.Quota;
using Godot;

namespace Game.UI
{
    public partial class QuotaUI : Control
    {
        [Export] public Label       LevelLabel { get; set; }
        [Export] public Label       TimeLabel  { get; set; }
        [Export] public ProgressBar TimeBar    { get; set; }

        public override void _Ready()
        {
            QuotaSystem.QuotaStarted    += OnStarted;
            QuotaSystem.QuotaTimeChanged += OnTimeChanged;
            QuotaSystem.QuotaReset      += OnReset;

            OnStarted(QuotaSystem.Level, QuotaSystem.ItemsRequired, QuotaSystem.TimeLimit);
            OnTimeChanged(QuotaSystem.TimeRemaining);
        }

        public override void _ExitTree()
        {
            QuotaSystem.QuotaStarted    -= OnStarted;
            QuotaSystem.QuotaTimeChanged -= OnTimeChanged;
            QuotaSystem.QuotaReset      -= OnReset;
        }

        private void OnStarted(int level, int items, float time)
        {
            if (LevelLabel != null) LevelLabel.Text = $"Quota #{level + 1}";
            
            if (TimeBar != null)
            {
                TimeBar.MaxValue = time;
                TimeBar.Value    = time;
            }
            if (TimeLabel != null) TimeLabel.Text = $"{time:F1}s";
        }

        private void OnTimeChanged(float remaining)
        {
            if (TimeLabel != null) TimeLabel.Text = $"{remaining:F1}s";
            if (TimeBar   != null) TimeBar.Value  = remaining;
        }

        private void OnReset()
        {
            if (LevelLabel != null) LevelLabel.Text = "Quota #1";
            if (TimeLabel  != null) TimeLabel.Text  = "—";
            if (TimeBar    != null) TimeBar.Value   = 0;
        }
    }
}
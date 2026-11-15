using Game.Quota;
using Game.Shop;
using Game.Utils;
using Godot;

namespace Game.UI
{
    public partial class QuotaFailureDialog : CanvasLayer
    {
        [Export] public Control Root          { get; set; }
        [Export] public Label   MessageLabel  { get; set; }
        [Export] public Button  RestartButton { get; set; }

        public override void _Ready()
        {
            ProcessMode = ProcessModeEnum.Always;

            if (Root != null) Root.Visible = false;
            if (RestartButton != null) RestartButton.Pressed += OnRestartPressed;

            QuotaSystem.QuotaFailed += OnQuotaFailed;
            QuotaSystem.QuotaReset  += OnQuotaReset;
        }

        public override void _ExitTree()
        {
            QuotaSystem.QuotaFailed -= OnQuotaFailed;
            QuotaSystem.QuotaReset  -= OnQuotaReset;
        }

        private void OnQuotaFailed(int level)
        {

            if (Root != null) Root.Visible = true;

            GetTree().Paused = true;
        }

        private void OnQuotaReset()
        {
            if (Root != null) Root.Visible = false;
            GetTree().Paused = false;
        }

        private void OnRestartPressed()
        {
            GetTree().Paused = false;

            QuotaSystem.Reset();
            UpgradeSystem.Reset();
            ScoreSystem.ResetAll();

            GetTree().ReloadCurrentScene();
        }
    }
}
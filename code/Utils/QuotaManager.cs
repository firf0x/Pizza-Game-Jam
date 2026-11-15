using Game.Quota;
using Godot;

namespace Game.Quota
{
    public partial class QuotaManager : Node
    {
        [Export] public bool  AutoStart          { get; set; } = true;
        [Export] public float BetweenQuotasDelay { get; set; } = 1.5f;

        private float _delayTimer;
        private bool  _waitingNext;

        public override void _Ready()
        {
            ProcessMode = ProcessModeEnum.Pausable;
            AddToGroup("quota_manager");

            QuotaSystem.QuotaCompleted += OnQuotaCompleted;

            if (AutoStart)
            {
                QuotaSystem.StartQuota();
            }
        }

        public override void _ExitTree()
        {
            QuotaSystem.QuotaCompleted -= OnQuotaCompleted;
        }

        public override void _Process(double delta)
        {
            if (GetTree().Paused) return;

            if (QuotaSystem.IsFailed) 
            {
                return;
            }

            if (QuotaSystem.IsActive)
            {
                QuotaSystem.Tick((float)delta);
                return;
            }

            if (_waitingNext)
            {
                _delayTimer -= (float)delta;

                if (_delayTimer <= 0f)
                {
                    _waitingNext = false;
                    QuotaSystem.StartQuota();
                }
            }
        }

        private void OnQuotaCompleted(int level)
        {
            _waitingNext = true;
            _delayTimer  = BetweenQuotasDelay;
        }
    }
}
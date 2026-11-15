using Game.Audio;
using Game.Quota;
using Game.Utils;
using Godot;

namespace Game.Anvil
{
    public partial class ForgedItem : Node2D
    {
        public const string GroupName = "forged_items";

        [Export] public AnimationPlayer AnimationPlayer { get; set; }
        [Export] public string AppearAnimation { get; set; } = "appear";

        [Signal] public delegate void RemovedEventHandler();
        [Signal] public delegate void TurnedInEventHandler();

        private int  _pendingPoints;
        private bool _awarded;
        private bool _removing;
        private bool _turnedIn;

        public bool IsRemoving => _removing;

        public void AwardPointsFromIngot(int points)
        {
            _pendingPoints = Mathf.Max(0, points);
            _awarded       = false;
        }

        public void ApplyPoints()
        {
            if (_awarded) return;
            _awarded = true;

            if (_pendingPoints > 0)
            {
                ScoreSystem.Award(_pendingPoints);
                _pendingPoints = 0;
                AudioManager.Instance?.PlayMoney();
            }

            NotifyTurnedIn();
        }

        public void Remove()
        {
            if (_removing) return;
            _removing = true;

            if (!_awarded && _pendingPoints > 0)
            {
                _awarded       = true;
                ScoreSystem.Award(_pendingPoints);
                _pendingPoints = 0;
                AudioManager.Instance?.PlayMoney();
            }

            NotifyTurnedIn();

            EmitSignal(SignalName.Removed);
            QueueFree();
        }

        private void NotifyTurnedIn()
        {
            if (_turnedIn) return;
            _turnedIn = true;

            QuotaSystem.RegisterTurnedIn();
            EmitSignal(SignalName.TurnedIn);
        }

        public override void _Ready()
        {
            AddToGroup(GroupName);

            if (AnimationPlayer != null
                && !string.IsNullOrEmpty(AppearAnimation)
                && AnimationPlayer.HasAnimation(AppearAnimation))
            {
                AnimationPlayer.Play(AppearAnimation);
            }
        }
    }
}
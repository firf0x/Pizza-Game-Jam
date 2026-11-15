using System;
using Game.Anvil;
using Game.Materials;
using Godot;

namespace Game.Anvil
{
    public partial class AnvilArea : Area2D
    {
        [ExportGroup("Capture")]
        [Export] public Node2D IngotAnchor  { get; set; }
        [Export] public float  SnapDuration { get; set; } = 0.3f;

        [ExportGroup("Hits")]
        [Export] public int HitsRequired { get; set; } = 4;

        [ExportGroup("Forged Result")]
        [Export] public PackedScene ForgedPrefab     { get; set; }
        [Export] public Node2D      ForgedSpawnPoint { get; set; }

        [ExportGroup("Feedback")]
        [Export] public GpuParticles2D HitParticles { get; set; }
        
        [ExportGroup("Sounds")]
        [Export] public AudioStreamPlayer2D HitSound { get; set; }
        [Export] public AudioStreamPlayer2D SuccessSound { get; set; }

        [Signal] public delegate void IngotCapturedEventHandler(Ingot ingot);
        [Signal] public delegate void IngotHitEventHandler(Ingot ingot, int remaining);
        [Signal] public delegate void ForgedEventHandler(ForgedItem forged);

        private Ingot _capturedIngot;
        private int   _hitCount;
        private Tween _snapTween;
        private bool  _isForging;

        public Ingot CapturedIngot => _capturedIngot;
        public bool  IsBusy        => _isForging || _capturedIngot != null;

        public override void _Ready()
        {
            BodyEntered += OnBodyEntered;
        }

        private void OnBodyEntered(Node2D body)
        {
            if (_capturedIngot != null || _isForging) return;
            if (body is not Ingot ingot) return;
            if (ingot.IsCaptured) return;
            if (!ingot.IsActive) return;
            if (ingot.IsHeld) return;
            if (ingot.IsQueuedForDeletion()) return;

            CallDeferred(nameof(CaptureIngotDeferred), ingot);
        }

        private void CaptureIngotDeferred(Ingot ingot)
        {
            if (_capturedIngot != null || _isForging) return;
            if (!GodotObject.IsInstanceValid(ingot))  return;
            if (ingot.IsCaptured)                     return;
            if (!ingot.IsActive)                      return;
            if (ingot.IsHeld)                         return;
            if (ingot.IsQueuedForDeletion())          return;

            CaptureIngot(ingot);
        }

        private void CaptureIngot(Ingot ingot)
        {
            _capturedIngot = ingot;
            _hitCount      = 0;

            ingot.CapturedBy = this;
            ingot.IsActive   = false;

            ingot.Freeze          = true;
            ingot.FreezeMode      = RigidBody2D.FreezeModeEnum.Kinematic;
            ingot.LinearVelocity  = Vector2.Zero;
            ingot.AngularVelocity = 0f;

            if (ingot.Collider != null)
                ingot.Collider.SetDeferred(CollisionShape2D.PropertyName.Disabled, true);

            SnapToAnchor(ingot);
            EmitSignal(SignalName.IngotCaptured, ingot);
        }

        private void SnapToAnchor(Ingot ingot)
        {
            Vector2 startPos = ingot.GlobalPosition;
            Vector2 target   = IngotAnchor != null ? IngotAnchor.GlobalPosition : GlobalPosition;

            _snapTween?.Kill();
            _snapTween = CreateTween();

            _snapTween.TweenMethod(
                Callable.From<Vector2>(pos => MoveIngot(ingot, pos)),
                startPos,
                target,
                SnapDuration
            ).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);

            _snapTween.Finished += () =>
            {
                if (!GodotObject.IsInstanceValid(ingot)) return;

                if (ingot.Collider != null)
                    ingot.Collider.SetDeferred(CollisionShape2D.PropertyName.Disabled, false);
            };
        }

        private static void MoveIngot(Ingot ingot, Vector2 position)
        {
            if (!GodotObject.IsInstanceValid(ingot)) return;

            var xform = new Transform2D(ingot.GlobalRotation, position);
            ingot.GlobalTransform = xform;
            PhysicsServer2D.BodySetState(
                ingot.GetRid(),
                PhysicsServer2D.BodyState.Transform,
                xform);
        }

        public bool RegisterHit(Ingot ingot)
        {
            if (_isForging)              return false;
            if (ingot != _capturedIngot) return false;
            if (ingot == null)           return false;

            _hitCount++;
            int remaining = Math.Max(0, HitsRequired - _hitCount);

            EmitSignal(SignalName.IngotHit, ingot, remaining);

            PlayHitParticles();
            
            if (HitSound != null) 
            {
                HitSound.PitchScale = (float)GD.RandRange(0.9, 1.1);
                HitSound.Play();
            }

            if (_hitCount >= HitsRequired)
                Forge();

            return true;
        }

        private void PlayHitParticles()
        {
            if (HitParticles == null) return;
            HitParticles.Restart();
            HitParticles.Emitting = true;
        }

        private void Forge()
        {
            if (_isForging) return;
            _isForging = true;

            if (SuccessSound != null) SuccessSound.Play();

            var ingot  = _capturedIngot;
            int points = ingot?.Points ?? 0;

            _capturedIngot = null;
            _hitCount      = 0;

            ForgedItem forgedResult = null;

            if (ForgedPrefab != null)
            {
                forgedResult = ForgedPrefab.Instantiate<ForgedItem>();

                if (forgedResult == null)
                {
                    GD.PushError($"[AnvilArea:{Name}] Forge: ForgedPrefab не содержит корень ForgedItem.");
                }
                else
                {
                    var parent = ForgedSpawnPoint != null ? (Node)ForgedSpawnPoint : (GetParent() ?? this);
                    parent.AddChild(forgedResult);

                    if (ForgedSpawnPoint != null)
                        forgedResult.Position = Vector2.Zero;
                    else
                        forgedResult.GlobalPosition = IngotAnchor != null
                            ? IngotAnchor.GlobalPosition
                            : GlobalPosition;

                    forgedResult.AwardPointsFromIngot(points);
                }
            }
            else
            {
                GD.PushWarning($"[AnvilArea:{Name}] Forge: ForgedPrefab не назначен — очки ({points}) потеряны.");
            }

            if (ingot != null && GodotObject.IsInstanceValid(ingot))
                ingot.QueueFree();

            if (forgedResult != null)
                EmitSignal(SignalName.Forged, forgedResult);

            _isForging = false;
        }
    }
}
using Game.Lib;
using Game.Materials;
using Godot;

namespace Game.Anvil
{
    public partial class Hammer : RigidBody2D, IGrabbable
    {
        [Export] public CollisionShape2D BodyCollider { get; set; }
        [Export] public Area2D TipArea { get; set; }

        [ExportGroup("Hit")]
        [Export] public float HitCooldown      { get; set; } = 0.15f;
        [Export] public float MinSwingSpeed    { get; set; } = 200f;
        [Export] public float MinSwingDistance { get; set; } = 40f;
        [Export] public float IdleSpeedReset   { get; set; } = 50f;

        [ExportGroup("Return Home")]
        [Export] public Node2D HomePoint    { get; set; }
        [Export] public float  ReturnSpeed  { get; set; } = 8f;
        [Export] public float  HomeSnapDist { get; set; } = 2f;

        [Signal] public delegate void ReturnStartedEventHandler();
        [Signal] public delegate void ReturnCompletedEventHandler();
        [Signal] public delegate void HitRegisteredEventHandler();

        private AlloyGrabController _grab;
        private Vector2 _prevPosition;
        private float   _hitCooldownTimer;

        private Vector2 _homePosition;
        private float   _homeRotation;
        private Vector2 _homeScale;
        private bool    _isReturning;
        private bool    _swingReady = true;

        private float _lastHitY;
        private int   _lastHitDirection;
        private bool  _leftIngotSinceHit = true;

        public bool IsHeld       => _grab?.IsHeld ?? false;
        public bool CanBeGrabbed => !IsHeld;
        public bool IsReturning  => _isReturning;

        public override void _Ready()
        {
            BodyCollider ??= GetNodeOrNull<CollisionShape2D>("CollisionShape2D");
            TipArea      ??= GetNodeOrNull<Area2D>("TipArea");

            _homePosition = HomePoint != null ? HomePoint.GlobalPosition : GlobalPosition;
            _homeRotation = HomePoint != null ? HomePoint.GlobalRotation : GlobalRotation;
            _homeScale    = GlobalScale;

            _grab = new AlloyGrabController(this, BodyCollider);
            _prevPosition = GlobalPosition;

            GlobalPosition = _homePosition;
            GlobalRotation = _homeRotation;

            FreezeMode      = RigidBody2D.FreezeModeEnum.Kinematic;
            Freeze          = true;
            LinearVelocity  = Vector2.Zero;
            AngularVelocity = 0f;

            PhysicsServer2D.BodySetState(GetRid(), PhysicsServer2D.BodyState.Transform,
                new Transform2D(_homeRotation, _homePosition));
        }

        public override void _PhysicsProcess(double delta)
        {
            float dt = (float)delta;
            _hitCooldownTimer = Mathf.Max(0f, _hitCooldownTimer - dt);

            if (_isReturning && !IsHeld)
            {
                TickReturn(dt);
                return;
            }

            Vector2 velocity = dt > 0f ? (GlobalPosition - _prevPosition) / dt : Vector2.Zero;
            _prevPosition = GlobalPosition;

            float speed = velocity.Length();
            int   dirY  = (int)Mathf.Sign(velocity.Y);

            if (!IsHeld)
            {
                _swingReady        = true;
                _leftIngotSinceHit = true;
                _lastHitDirection  = 0;
                return;
            }

            var bodies = TipArea != null ? TipArea.GetOverlappingBodies() : null;

            bool tipOnCapturedIngot = false;
            if (bodies != null)
            {
                foreach (var body in bodies)
                {
                    if (body is Ingot ingot && ingot.IsCaptured && ingot.CapturedBy != null)
                    {
                        tipOnCapturedIngot = true;
                        break;
                    }
                }
            }

            if (!tipOnCapturedIngot && !_leftIngotSinceHit)
                _leftIngotSinceHit = true;

            if (!_swingReady)
            {
                if (_leftIngotSinceHit)
                {
                    if (_lastHitDirection != 0 && dirY != 0 && dirY != _lastHitDirection)
                    {
                        float dySinceHit = Mathf.Abs(GlobalPosition.Y - _lastHitY);
                        if (dySinceHit >= MinSwingDistance)
                        {
                            _swingReady       = true;
                            _lastHitDirection = 0;
                        }
                    }
                    else if (speed < IdleSpeedReset)
                    {
                        _swingReady       = true;
                        _lastHitDirection = 0;
                    }
                }
            }

            if (_hitCooldownTimer > 0f) return;
            if (!_swingReady)           return;
            if (speed < MinSwingSpeed)  return;
            if (TipArea == null)        return;
            if (bodies == null || bodies.Count == 0) return;

            foreach (var body in bodies)
                TryRegisterHit(body, speed, dirY);
        }

        private void TryRegisterHit(Node2D body, float speed, int dirY)
        {
            if (body is not Ingot ingot) return;
            if (!ingot.IsCaptured)       return;
            if (ingot.CapturedBy == null) return;

            if (!ingot.CapturedBy.RegisterHit(ingot)) return;

            _hitCooldownTimer  = HitCooldown;
            _swingReady        = false;
            _leftIngotSinceHit = false;
            _lastHitY          = GlobalPosition.Y;
            _lastHitDirection  = dirY;

            EmitSignal(SignalName.HitRegistered);
        }

        private void TickReturn(float dt)
        {
            Vector2 homePos = HomePoint != null ? HomePoint.GlobalPosition : _homePosition;
            float   homeRot = HomePoint != null ? HomePoint.GlobalRotation : _homeRotation;

            float t = 1f - Mathf.Exp(-ReturnSpeed * dt);
            Vector2 newPos = GlobalPosition.Lerp(homePos, t);
            float   newRot = Mathf.LerpAngle(GlobalRotation, homeRot, t);

            ApplyTransform(newPos, newRot);

            if (GlobalPosition.DistanceTo(homePos) < HomeSnapDist)
            {
                ApplyTransform(homePos, homeRot);
                _isReturning = false;
                EmitSignal(SignalName.ReturnCompleted);
            }
        }

        private void ApplyTransform(Vector2 pos, float rot)
        {
            var xform = new Transform2D(rot, _homeScale, 0f, pos);
            GlobalTransform = xform;
            PhysicsServer2D.BodySetState(GetRid(), PhysicsServer2D.BodyState.Transform, xform);
        }

        public void OnGrab()
        {
            _isReturning       = false;
            _swingReady        = true;
            _leftIngotSinceHit = true;
            _lastHitDirection  = 0;
            _grab?.Grab();
            _prevPosition = GlobalPosition;
        }

        public void OnRelease(Vector2 throwVelocity)
        {
            _grab?.Release(Vector2.Zero);
            StartReturn();
        }

        public void FollowHoldPoint(Vector2 targetGlobalPosition)
            => _grab?.Follow(targetGlobalPosition);

        public void ForceReturn()
        {
            if (IsHeld) return;
            StartReturn();
        }

        private void StartReturn()
        {
            if (_isReturning) return;
            _isReturning = true;

            Freeze          = true;
            FreezeMode      = RigidBody2D.FreezeModeEnum.Kinematic;
            LinearVelocity  = Vector2.Zero;
            AngularVelocity = 0f;

            SetDeferred(RigidBody2D.PropertyName.Freeze, true);
            SetDeferred(RigidBody2D.PropertyName.FreezeMode, (int)RigidBody2D.FreezeModeEnum.Kinematic);

            EmitSignal(SignalName.ReturnStarted);
        }
    }
}
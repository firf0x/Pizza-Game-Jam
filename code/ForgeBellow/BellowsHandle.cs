using Game.Lib;
using Godot;

namespace Game.Lib
{
    [GlobalClass]
    public partial class BellowsHandle : RigidBody2D, IGrabbable
    {
        [Export] public float MaxDisplacementY { get; set; } = 100f;
        [Export] public float FollowSpeed      { get; set; } = 20f;
        [Export] public float ReturnSpeed      { get; set; } = 8f;

        [ExportGroup("Sway")]
        [Export] public float MaxSwayX       { get; set; } = 8f;
        [Export] public float SwayFrequency  { get; set; } = 6f;
        [Export] public float SwaySmoothing  { get; set; } = 10f;

        [Signal] public delegate void DisplacementChangedEventHandler(float displacement);

        private Vector2 _homePosition;
        private Vector2 _homeScale;
        private bool    _isHeld;
        private float   _currentY;
        private float   _targetY;
        private float   _swayTime;
        private float   _currentSwayX;

        public bool  CanBeGrabbed         => !_isHeld;
        public bool  IsHeld               => _isHeld;
        public float CurrentDisplacementY => _currentY;
        public float NormalizedProgress   => MaxDisplacementY > 0f
            ? Mathf.Clamp(_currentY / MaxDisplacementY, 0f, 1f)
            : 0f;

        public override void _Ready()
        {
            _homePosition = GlobalPosition;
            _homeScale    = GlobalScale;
            _currentY     = 0f;
            _targetY      = 0f;
            FreezeMode    = FreezeModeEnum.Kinematic;
            Freeze        = true;
            ApplyPosition();
        }

        public void OnGrab() => _isHeld = true;

        public void OnRelease(Vector2 throwVelocity)
        {
            _isHeld  = false;
            _targetY = 0f;
        }

        public void FollowHoldPoint(Vector2 targetGlobalPosition)
        {
            if (!_isHeld) return;

            float minY = _homePosition.Y;
            float maxY = _homePosition.Y + MaxDisplacementY;
            float clampedMouseY = Mathf.Clamp(targetGlobalPosition.Y, minY, maxY);
            _targetY = clampedMouseY - _homePosition.Y;
        }

        public override void _PhysicsProcess(double delta)
        {
            float dt    = (float)delta;
            float speed = _isHeld ? FollowSpeed : ReturnSpeed;

            _currentY = Mathf.Lerp(_currentY, _targetY, 1f - Mathf.Exp(-speed * dt));
            if (Mathf.Abs(_currentY - _targetY) < 0.01f)
                _currentY = _targetY;

            float progress = NormalizedProgress;

            _swayTime += dt;
            float targetSwayX = Mathf.Sin(_swayTime * SwayFrequency) * MaxSwayX * progress;
            _currentSwayX = Mathf.Lerp(_currentSwayX, targetSwayX, 1f - Mathf.Exp(-SwaySmoothing * dt));

            ApplyPosition();
        }

        private void ApplyPosition()
        {
            Vector2 pos = _homePosition + new Vector2(_currentSwayX, _currentY);
            var xform = new Transform2D(0f, _homeScale, 0f, pos);

            GlobalTransform = xform;
            PhysicsServer2D.BodySetState(GetRid(), PhysicsServer2D.BodyState.Transform, xform);
        }
    }
}
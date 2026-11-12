using Game.Lib;
using Godot;

namespace Game.Materials
{
    public partial class AlloyBase : RigidBody2D, IGrabbable
    {
        public CollisionShape2D Collider { get; private set; }
        public bool IsActive { get; internal set; }

        private AlloyGrabController _grab;

        public bool IsHeld => _grab?.IsHeld ?? false;
        public bool CanBeGrabbed => IsActive && !IsHeld;

        public override void _Ready()
        {
            Collider = GetNode<CollisionShape2D>("CollisionShape2D");
            _grab = new AlloyGrabController(this, Collider);
        }


        public void OnGrab() => _grab?.Grab();
        public void OnRelease(Vector2 throwVelocity) => _grab?.Release(throwVelocity);
        public void FollowHoldPoint(Vector2 targetGlobalPosition) => _grab?.Follow(targetGlobalPosition);

        internal void ResetGrabState() => _grab?.Reset();
    }
}
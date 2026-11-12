using Godot;

namespace Game.Materials
{
    public sealed class AlloyGrabController
    {
        private readonly RigidBody2D _body;
        private readonly CollisionShape2D _collider;

        public bool IsHeld { get; private set; }

        public AlloyGrabController(RigidBody2D body, CollisionShape2D collider)
        {
            _body = body;
            _collider = collider;
        }

        public void Grab()
        {
            if (IsHeld) return;
            IsHeld = true;

            _body.LinearVelocity  = Vector2.Zero;
            _body.AngularVelocity = 0f;

            SetHeldPhysics(true);
        }

        public void Release(Vector2 throwVelocity)
        {
            if (!IsHeld) return;
            IsHeld = false;

            var xform = new Transform2D(_body.GlobalRotation, _body.GlobalPosition);
            _body.GlobalTransform = xform;
            PhysicsServer2D.BodySetState(
                _body.GetRid(), PhysicsServer2D.BodyState.Transform, xform);

            SetHeldPhysics(false);

            _body.LinearVelocity  = throwVelocity;
            _body.AngularVelocity = 0f;
        }

        public void Follow(Vector2 targetGlobalPosition)
        {
            var xform = new Transform2D(_body.GlobalRotation, targetGlobalPosition);

            _body.GlobalTransform = xform;
            PhysicsServer2D.BodySetState(_body.GetRid(), PhysicsServer2D.BodyState.Transform, xform);
        }

        public void Reset()
        {
            if (IsHeld)
            {
                IsHeld = false;
                SetHeldPhysics(false);
            }

            _body.LinearVelocity  = Vector2.Zero;
            _body.AngularVelocity = 0f;
        }

        private void SetHeldPhysics(bool held)
        {
            if (held)
            {
                _body.SetDeferred(RigidBody2D.PropertyName.FreezeMode, (int)RigidBody2D.FreezeModeEnum.Kinematic);
                _body.SetDeferred(RigidBody2D.PropertyName.Freeze, true);
                _collider?.SetDeferred(CollisionShape2D.PropertyName.Disabled, true);
            }
            else
            {
                _collider?.SetDeferred(CollisionShape2D.PropertyName.Disabled, false);
                _body.SetDeferred(RigidBody2D.PropertyName.Freeze, false);
            }
        }
    }
}
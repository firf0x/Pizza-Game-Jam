using Godot;
using Game.Lib;
using Game.Materials;

namespace Game.Player
{
    public partial class Hand : Area2D
    {
        [Export] public float FollowSpeed { get; set; } = 15f;
        [Export] public float ReturnSpeed { get; set; } = 8f;
        [Export] public float ThrowVelocityFactor { get; set; } = 0.3f;

        [Export] public HandVisualController Visuals { get; set; }

        [ExportGroup("Sounds")]
        [Export] public AudioStreamPlayer2D GrabSound { get; set; }

        [ExportGroup("Tether Rotation")]
        // Узел, от которого тяготение (Точка старта)
        [Export] public Node2D TetherAnchor { get; set; }
        // Включить/выключить поворот руки
        [Export] public bool RotateTowardsTether { get; set; } = true;
        // Смещение в градусах, если текстура руки нарисована не в ту сторону
        [Export] public float TetherRotationOffset { get; set; } = 0f;

        private Vector2 _homePosition;
        private bool _dragging;
        private IGrabbable _heldItem;
        private Vector2 _velocity;

        public override void _Ready()
        {
            _homePosition = GlobalPosition;

            InputEvent  += OnHandInput;
            BodyEntered += OnBodyEntered;
        }

        public override void _Input(InputEvent @event)
        {
            if (!_dragging) return;
            if (@event is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: false })
                EndDrag();
        }

        public override void _PhysicsProcess(double delta)
        {
            float dt = (float)delta;

            Vector2 target = _dragging ? GetGlobalMousePosition() : _homePosition;
            float   speed  = _dragging ? FollowSpeed : ReturnSpeed;

            Vector2 previousPosition = GlobalPosition;
            GlobalPosition = GlobalPosition.Lerp(target, 1f - Mathf.Exp(-speed * dt));

            _velocity = dt > 0f ? (GlobalPosition - previousPosition) / dt : Vector2.Zero;

            _heldItem?.FollowHoldPoint(GlobalPosition);

            // Поворот руки в сторону от TetherAnchor
            if (RotateTowardsTether && TetherAnchor != null)
            {
                Vector2 dir = GlobalPosition - TetherAnchor.GlobalPosition;
                
                // Проверяем, чтобы дистанция была больше пары пикселей, чтобы избежать мерцания при наложении
                if (dir.LengthSquared() > 5.0f) 
                {
                    float angle = dir.Angle() + Mathf.DegToRad(TetherRotationOffset);
                    GlobalRotation = angle;
                }
            }
        }

        private void OnHandInput(Node viewport, InputEvent @event, long shapeIdx)
        {
            if (@event is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true })
                BeginDrag();
        }

        private void BeginDrag()
        {
            if (_dragging) return;
            _dragging = true;

            var bodies = GetOverlappingBodies();
            if (bodies.Count > 0)
            {
                foreach (var body in bodies)
                {
                    if (TryGrab(body)) return;
                }
            }

            TryGrabAtMousePosition();
        }

        private bool TryGrabAtMousePosition()
        {
            var world = GetWorld2D();
            if (world == null) return false;

            var query = new PhysicsPointQueryParameters2D
            {
                Position          = GetGlobalMousePosition(),
                CollisionMask     = CollisionMask,
                CollideWithBodies = true,
                CollideWithAreas  = false,
            };

            var results = world.DirectSpaceState.IntersectPoint(query, maxResults: 16);
            foreach (var hit in results)
            {
                if (hit["collider"].AsGodotObject() is not Node2D node) continue;
                if (TryGrab(node)) return true;
            }

            var queryInvalid = new PhysicsPointQueryParameters2D
            {
                Position          = GetGlobalMousePosition(),
                CollisionMask     = uint.MaxValue,
                CollideWithBodies = true,
                CollideWithAreas  = false,
            };

            var invalidResults = world.DirectSpaceState.IntersectPoint(queryInvalid, maxResults: 16);
            foreach (var hit in invalidResults)
            {
                if (hit["collider"].AsGodotObject() is CollisionObject2D co)
                {
                    if ((co.CollisionLayer & CollisionMask) == 0 && co is IGrabbable)
                    {
                        Visuals?.ShowError();
                        return false;
                    }
                }
            }

            return false;
        }

        private void EndDrag()
        {
            _dragging = false;
            DropItem();
        }

        private void OnBodyEntered(Node2D body)
        {
            if (!_dragging || _heldItem != null) return;
            TryGrab(body);
        }

        private bool TryGrab(Node2D body)
        {
            if (body == null) return false;
            if (body is not IGrabbable grabbable) return false;
            if (!grabbable.CanBeGrabbed) return false;
            if (body.IsQueuedForDeletion()) return false;

            _heldItem = grabbable;
            grabbable.OnGrab();
            
            if (GrabSound != null) 
            {
                GrabSound.PitchScale = (float)GD.RandRange(0.9, 1.1);
                GrabSound.Play();
            }
            
            Visuals?.SetHolding();
            
            return true;
        }

        private void DropItem()
        {
            if (_heldItem == null) return;

            var item = _heldItem;
            _heldItem = null;

            item.OnRelease(_velocity * ThrowVelocityFactor);
            
            Visuals?.SetIdle();
        }
    }
}
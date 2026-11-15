using Godot;
using System.Collections.Generic;

namespace Game.Materials
{
    public partial class AlloyPool : Node2D
    {
        [Export] public PackedScene AlloyScene { get; set; }
        [Export] public int PrewarmCount { get; set; } = 6;

        [ExportGroup("Random Rotation")]
        [Export] public float MinAngularVelocity { get; set; } = -5f;
        [Export] public float MaxAngularVelocity { get; set; } = 5f;

        private readonly Stack<Alloy> _pool = new();
        private readonly HashSet<Alloy> _active = new();

        public int ActiveCount => _active.Count;

        public override void _Ready()
        {
#if DEBUG
            if (AlloyScene == null) GD.PushError($"{Name}: AlloyScene not assigned");
#endif
            for (int i = 0; i < PrewarmCount; i++) _pool.Push(CreateInstance());
        }

        public Alloy Spawn(Vector2 position, Vector2? velocity = null)
        {
            AlloyEnum type = Alloy.PickRandomType();
            return Spawn(type, position, velocity, false);
        }

        public Alloy Spawn(AlloyEnum type, Vector2 position, Vector2? velocity = null, bool isNeededByPot = false)
        {
            if (AlloyScene == null) return null;

            Alloy alloy = _pool.Count > 0 ? _pool.Pop() : CreateInstance();

            alloy.AlloyType = type;
            alloy.Freeze    = false;
            alloy.Sleeping  = false;

            var xform = new Transform2D(0f, position);
            alloy.GlobalTransform = xform;
            
            PhysicsServer2D.BodySetState(alloy.GetRid(), PhysicsServer2D.BodyState.Transform, xform);
            PhysicsServer2D.BodySetState(alloy.GetRid(), PhysicsServer2D.BodyState.LinearVelocity, velocity ?? Vector2.Zero);
            
            // Случайная скорость вращения
            alloy.AngularVelocity = (float)GD.RandRange(MinAngularVelocity, MaxAngularVelocity);

            Activate(alloy);
            _active.Add(alloy);

            alloy.VisualFactory?.Build(alloy, isNeededByPot);
            
            return alloy;
        }

        public void Despawn(Alloy alloy)
        {
            if (alloy == null) return;
            if (!_active.Remove(alloy)) return;

            Deactivate(alloy);
            _pool.Push(alloy);
        }

        private void Clear()
        {
            foreach (var alloy in new List<Alloy>(_active)) Despawn(alloy);

            foreach (var alloy in _pool) alloy.QueueFree();
            _pool.Clear();
        }

        public override void _ExitTree() => Clear();

        private Alloy CreateInstance()
        {
            var alloy = AlloyScene.Instantiate<Alloy>();
            AddChild(alloy);
            Deactivate(alloy);
            alloy.TreeExiting += () => _active.Remove(alloy);
            return alloy;
        }

        private static void Activate(Alloy alloy)
        {
            alloy.IsActive = true;
            alloy.Visible = true;
            alloy.SetDeferred(RigidBody2D.PropertyName.Freeze, false);
            alloy.CollisionLayer = 1u;
            alloy.CollisionMask  = 1u;
        }

        private static void Deactivate(Alloy alloy)
        {
            alloy.IsActive = false;
            alloy.Visible = false;
            alloy.CollisionLayer = 0u;
            alloy.CollisionMask  = 0u;
            alloy.SetDeferred(RigidBody2D.PropertyName.Freeze, true);
            alloy.SetDeferred(RigidBody2D.PropertyName.LinearVelocity, Vector2.Zero);
            alloy.SetDeferred(RigidBody2D.PropertyName.AngularVelocity, 0f);
            alloy.ResetGrabState();
        }
    }
}
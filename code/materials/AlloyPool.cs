using Godot;
using System.Collections.Generic;

namespace game.materials
{
    public partial class AlloyPool : Node2D
    {
        [Export] public PackedScene AlloyScene { get; set; }
        [Export] public int PrewarmCount { get; set; } = 32;

        private readonly Stack<Alloy>  pool   = new();
        private readonly HashSet<Alloy> active = new();

        public int ActiveCount => active.Count;
        public int PooledCount => pool.Count;

        public override void _Ready()
        {
            if (AlloyScene == null)
            {
                GD.PushError($"{nameof(AlloyPool)}: AlloyScene is not assigned");
				return;
            }

            for (int i = 0; i < PrewarmCount; i++) pool.Push(CreateInstance());
        }

        private Alloy CreateInstance()
        {
            var alloy = AlloyScene.Instantiate<Alloy>();

            alloy.Freeze       = true;
            alloy.FreezeMode   = RigidBody2D.FreezeModeEnum.Static;
            alloy.CollisionLayer = 0;
            alloy.CollisionMask  = 0;
            alloy.Visible        = false;
            alloy.ProcessMode    = ProcessModeEnum.Disabled;

            AddChild(alloy);

            alloy.TreeExiting += () => active.Remove(alloy);

            return alloy;
        }

        public Alloy Spawn(Vector2 position, Vector2? velocity = null)
        {
            if (AlloyScene == null) return null;

            Alloy alloy = pool.Count > 0 ? pool.Pop() : CreateInstance();

            alloy.GlobalPosition  = position;
            alloy.Rotation        = 0f;
            alloy.LinearVelocity  = velocity ?? Vector2.Zero;
            alloy.AngularVelocity = 0f;

            alloy.FreezeMode     = RigidBody2D.FreezeModeEnum.Static;
            alloy.Freeze         = false;
            alloy.Sleeping       = false;
            alloy.Visible        = true;
            alloy.ProcessMode    = ProcessModeEnum.Inherit;

			alloy.Set(CollisionShape2D.PropertyName.Disabled, false);

            active.Add(alloy);
            return alloy;
        }

        public void Despawn(Alloy alloy)
        {
            if (alloy == null) return;
            if (!active.Remove(alloy)) return;

            alloy.Freeze         = true;
            alloy.FreezeMode     = RigidBody2D.FreezeModeEnum.Static;
            alloy.LinearVelocity = Vector2.Zero;
            alloy.AngularVelocity = 0f;
            alloy.CollisionLayer = 0;
            alloy.CollisionMask  = 0;
            alloy.Visible        = false;
            alloy.ProcessMode    = ProcessModeEnum.Disabled;

			alloy.Set(CollisionShape2D.PropertyName.Disabled, true);

            pool.Push(alloy);
        }

        public void DespawnAll()
        {
            foreach (var alloy in new List<Alloy>(active)) Despawn(alloy);
        }

        public void Clear()
        {
            DespawnAll();
            
			foreach (var alloy in pool) alloy.QueueFree();

            pool.Clear();
        }
    }
}
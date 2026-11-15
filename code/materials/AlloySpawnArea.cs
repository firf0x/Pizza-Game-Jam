using System;
using System.Collections.Generic;
using Game.Anvil;
using Game.MeltingPot;
using Game.Shop;
using Godot;

namespace Game.Materials
{
    public partial class AlloySpawnArea : CollisionShape2D
    {
        [Export] public AlloyPool Pool { get; set; }
        [Export] public bool AutoSpawn { get; set; } = true;
        [Export] public float SpawnInterval { get; set; } = 1.0f;
        [Export] public int MaxActive { get; set; } = 20;
        [Export] public float SpawnImpulse { get; set; } = 80f;

        [ExportGroup("Needed Alloy Boost")]
        [Export] public Pot TargetPot { get; set; }

        [Export(PropertyHint.Range, "1,5,0.1")]
        public float NeededAlloyWeightMultiplier { get; set; } = 1.5f;

        [ExportGroup("Debug")]
        [Export] public bool DebugLog { get; set; } = false;

        [Signal] public delegate void SpawnSuppressedEventHandler();
        [Signal] public delegate void SpawnResumedEventHandler();

        private float _timer;
        private bool  _waitingForClear;
        private bool  _sawForgedItem;

        public bool IsSuppressed => _waitingForClear;

        public override void _Ready()
        {
#if DEBUG
            if (Pool == null)  GD.PushError($"{Name}: AlloyPool not assigned");
            if (Shape == null) GD.PushError($"{Name}: Shape is null");
#endif
            _timer = SpawnInterval;

            if (TargetPot != null && GodotObject.IsInstanceValid(TargetPot))
                TargetPot.Completed += OnPotCompleted;
        }

        public override void _ExitTree()
        {
            if (TargetPot != null && GodotObject.IsInstanceValid(TargetPot))
                TargetPot.Completed -= OnPotCompleted;
        }

        private void OnPotCompleted()
        {
            if (_waitingForClear) return;

            _waitingForClear = true;
            _sawForgedItem   = GetTree().GetNodesInGroup(ForgedItem.GroupName).Count > 0;

            if (DebugLog)
                GD.Print($"[AlloySpawnArea:{Name}] Pot заполнен — спавн остановлен.");

            EmitSignal(SignalName.SpawnSuppressed);
        }

        public override void _Process(double delta)
        {
            if (_waitingForClear)
            {
                int count = GetTree().GetNodesInGroup(ForgedItem.GroupName).Count;
                if (count > 0) _sawForgedItem = true;

                if (_sawForgedItem && count == 0)
                {
                    _waitingForClear = false;
                    _sawForgedItem   = false;
                    _timer           = 0f;

                    if (DebugLog)
                        GD.Print($"[AlloySpawnArea:{Name}] ForgedItem убран — спавн возобновлён.");

                    EmitSignal(SignalName.SpawnResumed);
                }
                return;
            }

            if (!AutoSpawn || Pool == null || Shape == null) return;

            float interval = SpawnInterval / Mathf.Max(0.01f, UpgradeSystem.SpawnMultiplier);

            _timer += (float)delta;
            if (_timer < interval) return;
            _timer = 0f;
            SpawnOne();
        }

        public Alloy SpawnOne()
        {
            if (Pool == null) return null;

            var multiplier = BuildWeightMultiplier();
            AlloyEnum type = multiplier != null
                ? Alloy.PickRandomType(weightMultiplier: multiplier)
                : Alloy.PickRandomType();

            Vector2 pos = GlobalTransform * GetRandomLocalPoint();
            Vector2 vel = SpawnImpulse > 0f
                ? new Vector2((float)GD.RandRange(-SpawnImpulse, SpawnImpulse),
                              (float)GD.RandRange(-SpawnImpulse, SpawnImpulse))
                : Vector2.Zero;

            return Pool.Spawn(type, pos, vel);
        }

        private Func<AlloyEnum, float> BuildWeightMultiplier()
        {
            if (TargetPot == null || !GodotObject.IsInstanceValid(TargetPot))
                return null;
            if (NeededAlloyWeightMultiplier <= 1f)
                return null;

            Dictionary<AlloyEnum, int> needed = TargetPot.GetRemainingAlloyCounts();
            if (needed == null || needed.Count == 0)
                return null;

            return type => needed.ContainsKey(type) ? NeededAlloyWeightMultiplier : 1f;
        }

        private Vector2 GetRandomLocalPoint()
        {
            switch (Shape)
            {
                case RectangleShape2D rect:
                {
                    float halfX = rect.Size.X * 0.5f;
                    float halfY = rect.Size.Y * 0.5f;
                    return new Vector2((float)GD.RandRange(-halfX, halfX), (float)GD.RandRange(-halfY, halfY));
                }
                case CircleShape2D circle: return RandomInCircle(circle.Radius);
                case CapsuleShape2D cap:
                {
                    float segHalf = Mathf.Max(cap.Height * 0.5f - cap.Radius, 0f);
                    float offsetY = (float)GD.RandRange(-segHalf, segHalf);
                    return RandomInCircle(cap.Radius) + new Vector2(0f, offsetY);
                }
                case ConvexPolygonShape2D conv when conv.Points.Length >= 3: return RandomInConvex(conv.Points);
                default:
#if DEBUG
                    GD.PushWarning($"{Name}: неподдерживаемый тип Shape ({Shape?.GetType().Name})");
#endif
                    return Vector2.Zero;
            }
        }

        private static Vector2 RandomInCircle(float radius)
        {
            float angle = (float)GD.RandRange(0.0, Mathf.Tau);
            float r     = radius * Mathf.Sqrt((float)GD.Randf());
            return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * r;
        }

        private static Vector2 RandomInConvex(Vector2[] pts)
        {
            int i = GD.RandRange(0, pts.Length - 3);
            Vector2 a = pts[0], b = pts[i + 1], c = pts[i + 2];

            float u = (float)GD.Randf();
            float v = (float)GD.Randf();
            if (u + v > 1f) { u = 1f - u; v = 1f - v; }
            return a + u * (b - a) + v * (c - a);
        }
    }
}
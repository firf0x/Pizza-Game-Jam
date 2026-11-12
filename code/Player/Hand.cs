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

        [ExportGroup("Diagnostics")]
        [Export] public bool DiagnosticLogs { get; set; } = true;

        private Vector2 _homePosition;
        private bool _dragging;
        private IGrabbable _heldItem;
        private Vector2 _velocity;

        public override void _Ready()
        {
            _homePosition = GlobalPosition;

            InputEvent  += OnHandInput;
            BodyEntered += OnBodyEntered;

            LogDiag($"[Hand] Ready: name='{Name}', " +
                    $"Monitoring={Monitoring}, Monitorable={Monitorable}, " +
                    $"InputPickable={InputPickable}, " +
                    $"CollisionLayer=0x{CollisionLayer:X}, CollisionMask=0x{CollisionMask:X}");

            if (!InputPickable)
                LogDiag("[Hand] ⚠ InputPickable == false — клик мыши не вызовет BeginDrag через InputEvent. " +
                        "Поставь InputPickable=true у Area2D.");

            if (!Monitoring)
                LogDiag("[Hand] ⚠ Monitoring == false — BodyEntered никогда не сработает, " +
                        "а GetOverlappingBodies() будет пустым.");

            int shapeCount = 0;
            foreach (var child in GetChildren())
            {
                if (child is CollisionShape2D) shapeCount++;
                else if (child is CollisionPolygon2D) shapeCount++;
            }

            if (shapeCount == 0)
                LogDiag("[Hand] ⚠ У Hand нет CollisionShape2D/CollisionPolygon2D — " +
                        "Area2D не сможет обнаружить тела.");
        }

        public override void _Input(InputEvent @event)
        {
            if (!_dragging) return;
            if (@event is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: false })
            {
                LogDiag("[Hand] Mouse release → EndDrag()");
                EndDrag();
            }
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
        }

        private void OnHandInput(Node viewport, InputEvent @event, long shapeIdx)
        {
            if (@event is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true })
            {
                LogDiag("[Hand] InputEvent (mouse press on Area2D) → BeginDrag()");
                BeginDrag();
            }
        }

        private void BeginDrag()
        {
            if (_dragging) return;
            _dragging = true;

            // Попытка 1: обычный список перекрытий.
            var bodies = GetOverlappingBodies();
            LogDiag($"[Hand] BeginDrag: overlapping bodies = {bodies.Count}, " +
                    $"Hand.CollisionLayer=0x{CollisionLayer:X}, Hand.CollisionMask=0x{CollisionMask:X}");

            if (bodies.Count > 0)
            {
                foreach (var body in bodies)
                {
                    LogCandidate(body);
                    if (TryGrab(body)) return;
                }
            }

            // Попытка 2: физический point-query прямо под мышью.
            // Работает даже если GetOverlappingBodies() ещё не обновился
            // (в _Input физика могла не успеть зафиксировать пересечение).
            bool grabbed = TryGrabAtMousePosition();
            if (grabbed)
            {
                LogDiag("[Hand] ✓ Захват через физический point-query (fallback).");
                return;
            }

            LogDiag("[Hand] ✗ BeginDrag завершён без захвата " +
                    "(GetOverlappingBodies пуст, point-query тоже ничего не нашёл).");
        }

        private void LogCandidate(Node2D body)
        {
            if (body is CollisionObject2D co)
            {
                LogDiag($"[Hand]   candidate: '{body.Name}' ({body.GetType().Name}) " +
                        $"layer=0x{co.CollisionLayer:X} mask=0x{co.CollisionMask:X}");
            }
            else
            {
                LogDiag($"[Hand]   candidate: '{body.Name}' ({body.GetType().Name}) " +
                        $"—— НЕ CollisionObject2D, у него нет CollisionLayer/Mask.");
            }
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
            LogDiag($"[Hand] point-query at {query.Position}: {results.Count} result(s)");

            foreach (var hit in results)
            {
                if (hit["collider"].AsGodotObject() is not Node2D node)
                {
                    LogDiag("[Hand]   point-query hit: <не Node2D>");
                    continue;
                }

                LogCandidate(node);
                if (TryGrab(node)) return true;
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
            LogDiag($"[Hand] BodyEntered: '{body?.Name}' ({body?.GetType().Name}), " +
                    $"_dragging={_dragging}, _heldItem={(_heldItem == null ? "null" : "set")}");

            if (!_dragging || _heldItem != null) return;
            TryGrab(body);
        }

        private bool TryGrab(Node2D body)
        {
            if (body == null)
            {
                LogDiag("[Hand] TryGrab: body == null");
                return false;
            }

            // 1. IGrabbable?
            if (body is not IGrabbable grabbable)
            {
                LogDiag($"[Hand] ✗ TryGrab '{body.Name}': НЕ реализует IGrabbable " +
                        $"(тип {body.GetType().Name}).");
                return false;
            }

            // 2. Детальный снапшот состояния
            if (body is AlloyBase alloyBase)
            {
                string colliderState =
                    alloyBase.Collider == null
                        ? "Collider=null (не найден CollisionShape2D с именем 'CollisionShape2D')"
                        : $"Collider.Disabled={alloyBase.Collider.Disabled}";

                LogDiag($"[Hand]   state of '{body.Name}': " +
                        $"IsActive={alloyBase.IsActive}, " +
                        $"IsHeld={alloyBase.IsHeld}, " +
                        $"CanBeGrabbed={alloyBase.CanBeGrabbed}, " +
                        $"CollisionLayer=0x{alloyBase.CollisionLayer:X}, " +
                        $"CollisionMask=0x{alloyBase.CollisionMask:X}, " +
                        $"{colliderState}");

                if (!alloyBase.IsActive)
                    LogDiag("[Hand]   ⚠ IsActive == false. Это значит, что объект не был " +
                            "активирован через AlloyPool.Activate() (или другой код). " +
                            "CanBeGrabbed всегда вернёт false, пока IsActive=false.");
            }
            else
            {
                string layerInfo = body is CollisionObject2D co
                    ? $"CollisionLayer=0x{co.CollisionLayer:X}, CollisionMask=0x{co.CollisionMask:X}"
                    : "не CollisionObject2D";

                LogDiag($"[Hand]   state of '{body.Name}': " +
                        $"CanBeGrabbed={grabbable.CanBeGrabbed}, " +
                        $"IsHeld={grabbable.IsHeld}, " +
                        $"{layerInfo}");
            }

            // 3. CanBeGrabbed?
            if (!grabbable.CanBeGrabbed)
            {
                LogDiag($"[Hand] ✗ TryGrab '{body.Name}': CanBeGrabbed == false.");
                return false;
            }

            // 4. Уже удаляется?
            if (body.IsQueuedForDeletion())
            {
                LogDiag($"[Hand] ✗ TryGrab '{body.Name}': IsQueuedForDeletion() == true.");
                return false;
            }

            // Успех
            _heldItem = grabbable;
            grabbable.OnGrab();
            LogDiag($"[Hand] ✓ Захвачен '{body.Name}' ({body.GetType().Name}).");
            return true;
        }

        private void DropItem()
        {
            if (_heldItem == null)
            {
                LogDiag("[Hand] DropItem: _heldItem == null, нечего отпускать.");
                return;
            }

            var item = _heldItem;
            _heldItem = null;

            LogDiag($"[Hand] DropItem: отпускаю '{((Node)item).Name}' " +
                    $"с velocity={_velocity * ThrowVelocityFactor}");

            item.OnRelease(_velocity * ThrowVelocityFactor);
        }

        private void LogDiag(string msg)
        {
            if (DiagnosticLogs) GD.Print(msg);
        }
    }
}
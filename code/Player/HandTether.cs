using Godot;

namespace Game.Player
{
    public partial class HandTether : Line2D
    {
        [Export] public Node2D HandTarget { get; set; } // Перетащите сюда узел TetherPoint
        [Export] public Node2D StartAnchor { get; set; } // Точка, откуда лента начинается (опционально)

        private Vector2 _startPos;
        private bool _initialized;

        public override void _Ready()
        {
            // Если галочка Top Level включена в инспекторе, Line2D использует глобальные координаты.
            TopLevel = true; 

            if (StartAnchor != null)
                _startPos = StartAnchor.GlobalPosition;
            else
                _startPos = GlobalPosition; 

            _initialized = true;
        }

        public override void _Process(double delta)
        {
            if (!_initialized || HandTarget == null) return;

            // Очищаем старые точки
            ClearPoints();

            // Добавляем точку старта и текущую точку руки (Берем GlobalPosition!)
            AddPoint(_startPos);
            AddPoint(HandTarget.GlobalPosition);
        }
    }
}
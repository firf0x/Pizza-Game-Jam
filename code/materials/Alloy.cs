using System;
using Game.Lib;
using Godot;

namespace Game.Materials
{
    public enum PupilBehavior
    {
        Static,
        Chaotic,
        LookAtCursor,
        SideToSide
    }

    public partial class Alloy : AlloyBase
    {
        public AlloyEnum AlloyType { get; internal set; }

        [Export] public Sprite2D LeftEye { get; private set; }
        [Export] public Sprite2D RightEye { get; private set; }
        [Export] public Sprite2D LeftPupil { get; private set; }
        [Export] public Sprite2D RightPupil { get; private set; }
        [Export] public Sprite2D Mouth { get; private set; }
        [Export] public Sprite2D Body { get; private set; }

        [Export] public AlloyVisualFactory VisualFactory { get; private set; }

        [ExportGroup("Pupil Behavior")]
        [Export] public PupilBehavior PupilMode { get; set; } = PupilBehavior.Static;
        [Export] public float MaxPupilOffset { get; set; } = 16f; // Для глаза 48x48 и зрачка 16x16

        private Vector2 _initialLeftPupilPos;
        private Vector2 _initialRightPupilPos;
        private Vector2 _targetLeftPupilPos;
        private Vector2 _targetRightPupilPos;
        private float   _chaosTimer;
        private float   _timeOffset;

        public static (AlloyEnum Type, float Weight)[] TypeWeights => AlloyTypeRoller.DefaultTypeWeights;
        public static AlloyEnum PickRandomType(Func<AlloyEnum, bool> isAvailable = null, Func<AlloyEnum, float> weightMultiplier = null) => AlloyTypeRoller.Default.Pick(isAvailable, weightMultiplier);

        public bool HasEyeWithRegion(Rect2 region)
        {
            return IsEyeWithRegion(LeftEye, region) || IsEyeWithRegion(RightEye, region);
        }

        private static bool IsEyeWithRegion(Sprite2D eye, Rect2 region)
        {
            if (eye == null) return false;
            if (eye.Texture is not AtlasTexture atlas) return false;
            return atlas.Region.Position.IsEqualApprox(region.Position)
                && atlas.Region.Size.IsEqualApprox(region.Size);
        }

        public override void _Ready()
        {
            base._Ready();

            if (LeftPupil != null)
            {
                _initialLeftPupilPos = LeftPupil.Position;
                _targetLeftPupilPos  = _initialLeftPupilPos;
            }

            if (RightPupil != null)
            {
                _initialRightPupilPos = RightPupil.Position;
                _targetRightPupilPos  = _initialRightPupilPos;
            }

            _timeOffset = (float)GD.RandRange(0.0, Mathf.Tau);
        }

        public override void _Process(double delta)
        {
            if (LeftPupil == null && RightPupil == null) return;

            float dt = (float)delta;

            switch (PupilMode)
            {
                case PupilBehavior.LookAtCursor:
                    Vector2 mousePos = GetGlobalMousePosition();
                    Vector2 dir = (mousePos - GlobalPosition).Normalized();
                    Vector2 lookOffset = dir * MaxPupilOffset;

                    if (LeftPupil != null)  LeftPupil.Position  = _initialLeftPupilPos + lookOffset;
                    if (RightPupil != null) RightPupil.Position = _initialRightPupilPos + lookOffset;
                    break;

                case PupilBehavior.Chaotic:
                    _chaosTimer -= dt;
                    if (_chaosTimer <= 0f)
                    {
                        _chaosTimer = (float)GD.RandRange(0.5, 1.5);
                        
                        _targetLeftPupilPos = _initialLeftPupilPos + new Vector2(
                            (float)GD.RandRange(-MaxPupilOffset, MaxPupilOffset),
                            (float)GD.RandRange(-MaxPupilOffset, MaxPupilOffset)
                        );
                        
                        _targetRightPupilPos = _initialRightPupilPos + new Vector2(
                            (float)GD.RandRange(-MaxPupilOffset, MaxPupilOffset),
                            (float)GD.RandRange(-MaxPupilOffset, MaxPupilOffset)
                        );
                    }

                    if (LeftPupil != null)  LeftPupil.Position  = LeftPupil.Position.Lerp(_targetLeftPupilPos, dt * 8f);
                    if (RightPupil != null) RightPupil.Position = RightPupil.Position.Lerp(_targetRightPupilPos, dt * 8f);
                    break;

                case PupilBehavior.SideToSide:
                    float t = Mathf.Sin((float)Time.GetTicksMsec() * 0.004f + _timeOffset);
                    Vector2 sideOffset = new Vector2(t * MaxPupilOffset, 0);

                    if (LeftPupil != null)  LeftPupil.Position  = _initialLeftPupilPos + sideOffset;
                    if (RightPupil != null) RightPupil.Position = _initialRightPupilPos + sideOffset;
                    break;

                case PupilBehavior.Static:
                default:
                    if (LeftPupil != null)  LeftPupil.Position  = _initialLeftPupilPos;
                    if (RightPupil != null) RightPupil.Position = _initialRightPupilPos;
                    break;
            }
        }
    }
}
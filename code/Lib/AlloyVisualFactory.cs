using Game.Materials;
using Godot;

namespace Game.Lib
{
    public partial class AlloyVisualFactory : Node2D
    {
        [ExportGroup("Heart Eye Settings")]
        [Export] public Color HeartEyeColor { get; set; } = new Color(1f, 0.3f, 0.6f);
        [Export(PropertyHint.Range, "0,1,0.01")] public float BaseHeartChance { get; set; } = 0.05f;
        [Export(PropertyHint.Range, "0,1,0.01")] public float NeededHeartChance { get; set; } = 0.4f;

        [ExportGroup("Pupil Atlas")]
        [Export] public int PupilCellSize { get; set; } = 16;
        [Export] public int PupilColumns { get; set; } = 3;
        [Export] public int PupilRows { get; set; } = 1;

        private RandomNumberGenerator rng = new RandomNumberGenerator();
        private static readonly Rect2 HeartRegion = new Rect2(0, 0, 16, 16);

        public override void _Ready()
        {
            rng.Randomize();
        }

        public void Build(Alloy alloy, bool isNeededByPot = false)
        {
            // body: 32×32, 5 col × 6 row;
            ApplyRegion(alloy.Body, RandCell(32, 32, 5, 6, forcedRow: (int)alloy.AlloyType));

            // mouth: 16×32, 5 col × 4 row;
            ApplyRegion(alloy.Mouth, RandCell(16, 32, 5, 4));

            // eyes: 16×16, 7 col × 2 row;
            BuildEye(alloy.LeftEye, isNeededByPot);
            BuildEye(alloy.RightEye, isNeededByPot);

            // pupils: случайный регион из атласа
            BuildPupil(alloy.LeftPupil);
            BuildPupil(alloy.RightPupil);

            // Случайное поведение зрачков
            alloy.PupilMode = (PupilBehavior)rng.RandiRange(0, 3);
        }

        private void BuildEye(Sprite2D eye, bool isNeededByPot)
        {
            if (eye == null) return;

            float chance = isNeededByPot ? NeededHeartChance : BaseHeartChance;
            Rect2 region;

            if (rng.Randf() < chance)
            {
                region = HeartRegion;
                eye.Modulate = HeartEyeColor;
            }
            else
            {
                int index = rng.RandiRange(1, 13);
                int col = index % 7;
                int row = index / 7;
                region = new Rect2(col * 16, row * 16, 16, 16);
                eye.Modulate = Colors.White;
            }

            ApplyRegion(eye, region);
        }

        private void BuildPupil(Sprite2D pupil)
        {
            if (pupil == null) return;

            Rect2 region = RandCell(PupilCellSize, PupilCellSize, PupilColumns, PupilRows);
            ApplyRegion(pupil, region);
        }

        private Rect2 RandCell(int cellW, int cellH, int cols, int rows, int? forcedRow = null)
        {
            int col = rng.RandiRange(0, cols - 1);
            int row = forcedRow ?? rng.RandiRange(0, rows - 1);
            return new Rect2(col * cellW, row * cellH, cellW, cellH);
        }

        private void ApplyRegion(Sprite2D sprite, Rect2 region)
        {
            if (sprite?.Texture is AtlasTexture atlas)
            {
                var local = (AtlasTexture)atlas.Duplicate();
                local.Region = region;
                sprite.Texture = local;
            }
        }
    }
}
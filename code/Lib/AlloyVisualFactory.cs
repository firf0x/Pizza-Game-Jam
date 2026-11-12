using Game.Materials;
using Godot;

namespace Game.Lib
{
    public partial class AlloyVisualFactory : Node2D
    {
        private RandomNumberGenerator rng = new RandomNumberGenerator();

        public override void _Ready()
        {
            rng.Randomize();
        }

        public void Build(Alloy alloy)
        {
            // body: 32×32, 5 col × 6 row;
            ApplyRegion(alloy.Body, RandCell(32, 32, 5, 6, forcedRow: (int)alloy.AlloyType));

            // mouth: 16×32, 5 col × 4 row;
            ApplyRegion(alloy.Mouth, RandCell(16, 32, 5, 4));

            // eyes: 16×16, 7 col × 2 row;
            ApplyRegion(alloy.LeftEye, RandCell(16, 16, 7, 2));
            ApplyRegion(alloy.RightEye, RandCell(16, 16, 7, 2));

            // emotion: 16×16, 2 col × 2 row;
            // ApplyRegion(alloy.Emotion, RandCell(16, 16, 2, 2));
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
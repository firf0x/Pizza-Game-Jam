using Game.Utils;
using Godot;

namespace Game.UI
{
    public partial class ScoreLabel : Label
    {
        [Export] public string Format   { get; set; } = "Score: {0}";
        [Export] public bool   ShowBest { get; set; } = false;

        public override void _Ready()
        {
            ScoreSystem.ScoreChanged += OnScoreChanged;
            ScoreSystem.BestChanged  += OnBestChanged;
            Refresh();
        }

        public override void _ExitTree()
        {
            ScoreSystem.ScoreChanged -= OnScoreChanged;
            ScoreSystem.BestChanged  -= OnBestChanged;
        }

        private void OnScoreChanged(int _) => Refresh();
        private void OnBestChanged(int _)  => Refresh();

        private void Refresh()
        {
            string current = string.Format(Format, ScoreSystem.Current);
            Text = ShowBest ? $"{current}  (Best: {ScoreSystem.Best})" : current;
        }
    }
}
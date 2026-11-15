using Game.Audio;
using Game.Shop;
using Game.Utils;
using Godot;

namespace Game.UI
{
    public partial class ShopItemUI : Control
    {
        [ExportGroup("Config")]
        [Export] public UpgradeType Type       { get; set; } = UpgradeType.SpawnCount;
        [Export] public string      Title      { get; set; } = "Upgrade";
        [Export] public int         BaseCost   { get; set; } = 50;
        [Export] public float       CostGrowth { get; set; } = 1.6f;

        [ExportGroup("UI")]
        [Export] public Label        TitleLabel  { get; set; }
        [Export] public Label        LevelLabel  { get; set; }
        [Export] public Label        EffectLabel { get; set; }
        [Export] public Label        CostLabel   { get; set; }
        [Export] public TextureButton BuyButton  { get; set; }

        public override void _Ready()
        {
            if (BuyButton != null)
                BuyButton.Pressed += OnBuyPressed;

            Refresh();
        }

        public void Refresh()
        {
            if (TitleLabel != null)
                TitleLabel.Text = Title;

            int level = UpgradeSystem.GetLevel(Type);

            if (LevelLabel != null)
                LevelLabel.Text = $"Lvl {level} / {UpgradeSystem.MaxLevel}";

            if (EffectLabel != null)
            {
                float bonus = (UpgradeSystem.GetMultiplier(Type) - 1f) * 100f;
                string suffix = Type switch
                {
                    UpgradeType.SpawnCount => "появление",
                    UpgradeType.Heating    => "нагрев",
                    UpgradeType.Value      => "цена сплавов",
                    _ => ""
                };
                EffectLabel.Text = $"Бонус: +{bonus:F0}% ({suffix})";
            }

            bool maxed = UpgradeSystem.IsMaxLevel(Type);
            int  cost  = GetCost();

            if (CostLabel != null)
                CostLabel.Text = maxed ? "MAX" : $"Цена: {cost}";

            if (BuyButton != null)
                BuyButton.Disabled = maxed || ScoreSystem.Current < cost;
        }

        public int GetCost()
        {
            int level = UpgradeSystem.GetLevel(Type);
            return Mathf.RoundToInt(BaseCost * Mathf.Pow(CostGrowth, level));
        }

        private void OnBuyPressed()
        {
            if (UpgradeSystem.TryUpgrade(Type, GetCost()))
            {
                AudioManager.Instance?.PlayBuy();
                Refresh();
            }
            else
            {
                AudioManager.Instance?.PlayButton();
            }
        }
    }
}
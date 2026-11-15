using Godot;

namespace Game.Audio
{
    public partial class AudioManager : Node
    {
        public static AudioManager Instance { get; private set; }

        [ExportGroup("UI Sounds")]
        [Export] public AudioStream BuySound { get; set; }
        [Export] public AudioStream ButtonSound { get; set; }
        [Export] public AudioStream MoneySound { get; set; }

        private AudioStreamPlayer _uiPlayer;
        private AudioStreamPlayer _moneyPlayer;

        public override void _Ready()
        {
            Instance = this;
            
            _uiPlayer = new AudioStreamPlayer();
            _uiPlayer.Bus = "SFX";
            AddChild(_uiPlayer);

            _moneyPlayer = new AudioStreamPlayer();
            _moneyPlayer.Bus = "SFX";
            AddChild(_moneyPlayer);
        }

        public void PlayBuy() => PlaySound(_uiPlayer, BuySound);
        public void PlayButton() => PlaySound(_uiPlayer, ButtonSound);
        public void PlayMoney() => PlaySound(_moneyPlayer, MoneySound);

        private void PlaySound(AudioStreamPlayer player, AudioStream stream)
        {
            if (stream == null || player == null) return;
            player.Stream = stream;
            player.Play();
        }
    }
}
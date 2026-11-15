using Game.Audio;
using Godot;

namespace Game.UI
{
    public partial class AudioSettingsUI : CanvasLayer
    {
        [Export] public Control Root { get; set; }
        [Export] public TextureButton OpenButton { get; set; }
        [Export] public Button CloseButton { get; set; }

        [ExportGroup("Sliders")]
        [Export] public HSlider MasterSlider { get; set; }
        [Export] public HSlider MusicSlider { get; set; }
        [Export] public HSlider SfxSlider { get; set; }

        public override void _Ready()
        {
            ProcessMode = ProcessModeEnum.Always; // Работает на паузе

            if (Root != null) Root.Visible = false;
            if (OpenButton != null) OpenButton.Pressed += () => SetOpen(true);
            if (CloseButton != null) CloseButton.Pressed += () => SetOpen(false);

            // Настройка ползунков (от 0 до 1)
            SetupSlider(MasterSlider);
            SetupSlider(MusicSlider);
            SetupSlider(SfxSlider);

            // Синхронизация с текущими значениями
            if (AudioSettings.Instance != null)
            {
                if (MasterSlider != null) MasterSlider.Value = AudioSettings.Instance.MasterVolume;
                if (MusicSlider != null)  MusicSlider.Value  = AudioSettings.Instance.MusicVolume;
                if (SfxSlider != null)    SfxSlider.Value    = AudioSettings.Instance.SfxVolume;
            }

            // Подписка на изменения
            if (MasterSlider != null) MasterSlider.ValueChanged += OnMasterChanged;
            if (MusicSlider != null)  MusicSlider.ValueChanged  += OnMusicChanged;
            if (SfxSlider != null)    SfxSlider.ValueChanged    += OnSfxChanged;
        }

        private void SetupSlider(HSlider slider)
        {
            if (slider == null) return;
            slider.MinValue = 0.0;
            slider.MaxValue = 1.0;
            slider.Step = 0.01;
        }

        private void SetOpen(bool open)
        {
            if (Root != null) Root.Visible = open;
            
            if (open)
                GetTree().Paused = true;
            else
                GetTree().Paused = false; 
        }

        private void OnMasterChanged(double value)
        {
            AudioSettings.Instance?.SetMasterVolume((float)value);
        }

        private void OnMusicChanged(double value)
        {
            AudioSettings.Instance?.SetMusicVolume((float)value);
        }

        private void OnSfxChanged(double value)
        {
            AudioSettings.Instance?.SetSfxVolume((float)value);
        }
        
        public override void _Input(InputEvent @event)
        {
            if (Root != null && Root.Visible && @event.IsActionPressed("ui_cancel"))
                SetOpen(false);
        }
    }
}
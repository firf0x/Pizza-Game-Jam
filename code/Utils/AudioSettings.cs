using Godot;

namespace Game.Audio
{
    public partial class AudioSettings : Node
    {
        public static AudioSettings Instance { get; private set; }

        public float MasterVolume { get; private set; } = 0.7f;
        public float MusicVolume { get; private set; } = 0.1f;
        public float SfxVolume { get; private set; } = 0.4f;

        public override void _Ready()
        {
            Instance = this;
            
            SetMasterVolume(MasterVolume);
            SetMusicVolume(MusicVolume);
            SetSfxVolume(SfxVolume);
        }

        public void SetMasterVolume(float linearValue)
        {
            MasterVolume = Mathf.Clamp(linearValue, 0f, 1f);
            ApplyVolume("Master", MasterVolume);
        }

        public void SetMusicVolume(float linearValue)
        {
            MusicVolume = Mathf.Clamp(linearValue, 0f, 1f);
            ApplyVolume("Music", MusicVolume);
        }

        public void SetSfxVolume(float linearValue)
        {
            SfxVolume = Mathf.Clamp(linearValue, 0f, 1f);
            ApplyVolume("SFX", SfxVolume);
        }

        private void ApplyVolume(string busName, float linearValue)
        {
            int busIndex = AudioServer.GetBusIndex(busName);
            if (busIndex < 0) return;

            // В Godot громкость измеряется в децибелах (dB). 
            // Линейное значение 0..1 конвертируем в dB.
            float db = Mathf.LinearToDb(linearValue);
            
            // Если значение 0, принудительно ставим -80 dB (полная тишина)
            if (linearValue <= 0.001f) db = -80f;

            AudioServer.SetBusVolumeDb(busIndex, db);
        }
    }
}
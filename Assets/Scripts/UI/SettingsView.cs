using UnityEngine;
using UnityEngine.UI;

namespace EndlessRunner
{
    /// <summary>
    /// Wires the Master, Music and SFX sliders in the Settings panel to
    /// <see cref="AudioManager"/>. Slider values are stored as 0..1 and saved by
    /// AudioManager through PlayerPrefs.
    /// </summary>
    public sealed class SettingsView : MonoBehaviour
    {
        [Header("Master")]
        [SerializeField] private Slider masterSlider;
        [SerializeField] private Text masterValueText;

        [Header("Music")]
        [SerializeField] private Slider musicSlider;
        [SerializeField] private Text musicValueText;

        [Header("Sound Effects")]
        [SerializeField] private Slider sfxSlider;
        [SerializeField] private Text sfxValueText;

        private AudioManager _audioManager;
        private bool _bound;

        /// <summary>Connects sliders to the audio manager. Safe to call more than once.</summary>
        public void Bind(AudioManager audioManager)
        {
            _audioManager = audioManager;

            if (masterSlider != null && !_bound)
            {
                masterSlider.minValue = 0f;
                masterSlider.maxValue = 1f;
                masterSlider.onValueChanged.AddListener(OnMasterSliderChanged);
            }

            if (musicSlider != null && !_bound)
            {
                musicSlider.minValue = 0f;
                musicSlider.maxValue = 1f;
                musicSlider.onValueChanged.AddListener(OnMusicSliderChanged);
            }

            if (sfxSlider != null && !_bound)
            {
                sfxSlider.minValue = 0f;
                sfxSlider.maxValue = 1f;
                sfxSlider.onValueChanged.AddListener(OnSfxSliderChanged);
            }

            _bound = true;
            SyncFromAudio();
        }

        /// <summary>Updates the sliders to match the current saved volumes.</summary>
        public void SyncFromAudio()
        {
            if (_audioManager == null) return;

            if (masterSlider != null)
            {
                masterSlider.SetValueWithoutNotify(_audioManager.MasterVolume);
            }

            if (musicSlider != null)
            {
                musicSlider.SetValueWithoutNotify(_audioManager.MusicVolume);
            }

            if (sfxSlider != null)
            {
                sfxSlider.SetValueWithoutNotify(_audioManager.SfxVolume);
            }

            UpdateLabels();
        }

        private void OnMasterSliderChanged(float value)
        {
            if (_audioManager != null) _audioManager.SetMasterVolume(value);
            UpdateLabels();
        }

        private void OnMusicSliderChanged(float value)
        {
            if (_audioManager != null) _audioManager.SetMusicVolume(value);
            UpdateLabels();
        }

        private void OnSfxSliderChanged(float value)
        {
            if (_audioManager != null) _audioManager.SetSfxVolume(value);
            UpdateLabels();
        }

        private void UpdateLabels()
        {
            if (masterValueText != null && masterSlider != null)
            {
                masterValueText.text = Mathf.RoundToInt(masterSlider.value * 100f) + "%";
            }

            if (musicValueText != null && musicSlider != null)
            {
                musicValueText.text = Mathf.RoundToInt(musicSlider.value * 100f) + "%";
            }

            if (sfxValueText != null && sfxSlider != null)
            {
                sfxValueText.text = Mathf.RoundToInt(sfxSlider.value * 100f) + "%";
            }
        }
    }
}

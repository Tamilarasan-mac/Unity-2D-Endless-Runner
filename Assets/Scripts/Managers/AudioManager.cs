using System.Collections;
using UnityEngine;

namespace EndlessRunner
{
    /// <summary>Background music tracks.</summary>
    public enum MusicTrack
    {
        None,
        Menu,
        Gameplay
    }

    /// <summary>One-shot sound effects.</summary>
    public enum SfxId
    {
        Jump,
        DoubleJump,
        Land,
        Coin,
        Hit,
        GameOver,
        ButtonClick
    }

    /// <summary>
    /// Plays music and sound effects for the whole game. Volumes are stored in
    /// PlayerPrefs so the player's settings survive restarts. Music switches use a
    /// short cross-fade for a polished feel.
    /// </summary>
    [DefaultExecutionOrder(-90)]
    public sealed class AudioManager : Singleton<AudioManager>
    {
        [Header("Audio Sources")]
        [SerializeField] private AudioSource musicSource;
        [SerializeField] private AudioSource sfxSource;

        [Header("Music")]
        [SerializeField] private AudioClip menuMusic;
        [SerializeField] private AudioClip gameplayMusic;

        [Header("Sound Effects")]
        [SerializeField] private AudioClip jumpClip;
        [SerializeField] private AudioClip doubleJumpClip;
        [SerializeField] private AudioClip landClip;
        [SerializeField] private AudioClip coinClip;
        [SerializeField] private AudioClip hitClip;
        [SerializeField] private AudioClip gameOverClip;
        [SerializeField] private AudioClip buttonClickClip;

        [Header("Mix")]
        [Tooltip("Default master volume for all audio (music + SFX).")]
        [Range(0f, 1f)]
        [SerializeField] private float defaultMasterVolume = 1f;

        [Range(0f, 1f)]
        [SerializeField] private float defaultMusicVolume = 0.55f;

        [Range(0f, 1f)]
        [SerializeField] private float defaultSfxVolume = 0.8f;

        [Tooltip("Duration of the music cross-fade in seconds.")]
        [SerializeField] private float crossfadeDuration = 0.35f;

        private float _masterVolume;
        private float _musicVolume;
        private float _sfxVolume;
        private float _musicFade; // 0..1 multiplier used by the cross-fade.
        private MusicTrack _currentTrack = MusicTrack.None;
        private Coroutine _fadeRoutine;

        /// <summary>Current master volume (0..1) applied on top of music and SFX volumes.</summary>
        public float MasterVolume => _masterVolume;

        /// <summary>Current music volume (0..1).</summary>
        public float MusicVolume => _musicVolume;

        /// <summary>Current sound-effect volume (0..1).</summary>
        public float SfxVolume => _sfxVolume;

        /// <summary>The track that is currently selected.</summary>
        public MusicTrack CurrentTrack => _currentTrack;

        protected override void OnSingletonAwake()
        {
            _masterVolume = PlayerPrefs.GetFloat(PlayerPrefsKeys.MasterVolume, defaultMasterVolume);
            _musicVolume = PlayerPrefs.GetFloat(PlayerPrefsKeys.MusicVolume, defaultMusicVolume);
            _sfxVolume = PlayerPrefs.GetFloat(PlayerPrefsKeys.SfxVolume, defaultSfxVolume);

            if (musicSource != null)
            {
                musicSource.loop = true;
                musicSource.playOnAwake = false;
                musicSource.volume = 0f;
            }

            if (sfxSource != null)
            {
                sfxSource.loop = false;
                sfxSource.playOnAwake = false;
                sfxSource.volume = _masterVolume * _sfxVolume;
            }
        }

        private void Update()
        {
            if (musicSource != null)
            {
                musicSource.volume = _masterVolume * _musicVolume * _musicFade;
            }
        }

        // ---------------------------------------------------------------- Music

        /// <summary>Switches to a music track with a short cross-fade.</summary>
        public void PlayMusic(MusicTrack track)
        {
            if (musicSource == null) return;
            if (track == _currentTrack && musicSource.isPlaying) return;

            _currentTrack = track;
            AudioClip clip = GetMusicClip(track);

            if (_fadeRoutine != null)
            {
                StopCoroutine(_fadeRoutine);
                _fadeRoutine = null;
            }

            if (clip == null)
            {
                musicSource.Stop();
                _musicFade = 0f;
                return;
            }

            _fadeRoutine = StartCoroutine(CrossfadeTo(clip));
        }

        /// <summary>Pauses or resumes the music (used by the pause menu).</summary>
        public void SetMusicPaused(bool paused)
        {
            if (musicSource == null) return;

            if (paused)
            {
                musicSource.Pause();
            }
            else
            {
                musicSource.UnPause();
            }
        }

        private IEnumerator CrossfadeTo(AudioClip nextClip)
        {
            // Fade out whatever is currently playing.
            float startFade = _musicFade;
            float elapsed = 0f;
            while (elapsed < crossfadeDuration && musicSource.isPlaying)
            {
                elapsed += Time.unscaledDeltaTime;
                _musicFade = Mathf.Lerp(startFade, 0f, elapsed / crossfadeDuration);
                yield return null;
            }

            musicSource.Stop();
            musicSource.clip = nextClip;
            musicSource.loop = true;
            _musicFade = 0f;
            musicSource.Play();

            // Fade the new track in.
            elapsed = 0f;
            while (elapsed < crossfadeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                _musicFade = Mathf.Lerp(0f, 1f, elapsed / crossfadeDuration);
                yield return null;
            }

            _musicFade = 1f;
            _fadeRoutine = null;
        }

        private AudioClip GetMusicClip(MusicTrack track)
        {
            switch (track)
            {
                case MusicTrack.Menu: return menuMusic;
                case MusicTrack.Gameplay: return gameplayMusic;
                default: return null;
            }
        }

        // ------------------------------------------------------------------ SFX

        /// <summary>Plays a one-shot sound effect at the current SFX volume.</summary>
        public void PlaySfx(SfxId id, float volumeScale = 1f)
        {
            if (sfxSource == null) return;

            AudioClip clip = GetSfxClip(id);
            if (clip == null) return;

            sfxSource.PlayOneShot(clip, Mathf.Clamp01(volumeScale));
        }

        private AudioClip GetSfxClip(SfxId id)
        {
            switch (id)
            {
                case SfxId.Jump: return jumpClip;
                case SfxId.DoubleJump: return doubleJumpClip;
                case SfxId.Land: return landClip;
                case SfxId.Coin: return coinClip;
                case SfxId.Hit: return hitClip;
                case SfxId.GameOver: return gameOverClip;
                case SfxId.ButtonClick: return buttonClickClip;
                default: return null;
            }
        }

        // -------------------------------------------------------------- Volumes

        /// <summary>Changes master volume (0..1) and saves the preference.</summary>
        public void SetMasterVolume(float volume)
        {
            _masterVolume = Mathf.Clamp01(volume);
            PlayerPrefs.SetFloat(PlayerPrefsKeys.MasterVolume, _masterVolume);
            ApplySfxVolume();
        }

        /// <summary>Changes music volume (0..1) and saves the preference.</summary>
        public void SetMusicVolume(float volume)
        {
            _musicVolume = Mathf.Clamp01(volume);
            PlayerPrefs.SetFloat(PlayerPrefsKeys.MusicVolume, _musicVolume);
        }

        /// <summary>Changes SFX volume (0..1) and saves the preference.</summary>
        public void SetSfxVolume(float volume)
        {
            _sfxVolume = Mathf.Clamp01(volume);
            PlayerPrefs.SetFloat(PlayerPrefsKeys.SfxVolume, _sfxVolume);
            ApplySfxVolume();
        }

        private void ApplySfxVolume()
        {
            if (sfxSource != null)
            {
                sfxSource.volume = _masterVolume * _sfxVolume;
            }
        }

        private void OnDisable()
        {
            // Flush volume changes once when leaving the scene.
            PlayerPrefs.Save();
        }
    }
}

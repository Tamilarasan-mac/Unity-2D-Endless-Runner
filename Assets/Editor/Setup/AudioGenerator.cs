using System;
using System.IO;
using UnityEngine;

namespace EndlessRunner.EditorTools
{
    /// <summary>
    /// Synthesises the game's chiptune music and retro sound effects as standard
    /// 44.1 kHz 16-bit mono WAV files. Everything is generated from code, so the
    /// project has no external audio licensing requirements.
    /// </summary>
    public static class AudioGenerator
    {
        private const int SampleRate = 44100;

        private enum Wave
        {
            Sine,
            Triangle,
            Square,
            Saw,
            Noise
        }

        public static void GenerateAll()
        {
            Directory.CreateDirectory(SetupPaths.Absolute(SetupPaths.MusicFolder));
            Directory.CreateDirectory(SetupPaths.Absolute(SetupPaths.SfxFolder));

            GenerateMenuTheme();
            GenerateGameplayTheme();
            GenerateJump();
            GenerateDoubleJump();
            GenerateLand();
            GenerateCoin();
            GenerateHit();
            GenerateGameOver();
            GenerateButtonClick();
        }

        // ----------------------------------------------------------- Music

        private static void GenerateMenuTheme()
        {
            const float beat = 0.6f;          // 100 BPM
            const float totalBeats = 16f;
            float totalSeconds = beat * totalBeats;
            float[] buffer = NewBuffer(totalSeconds);

            // Four bars, four beats each: Am - F - C - G.
            float[][] arps =
            {
                new[] { 220.00f, 261.63f, 329.63f, 440.00f, 329.63f, 261.63f, 329.63f, 220.00f },
                new[] { 174.61f, 220.00f, 261.63f, 349.23f, 261.63f, 220.00f, 261.63f, 174.61f },
                new[] { 261.63f, 329.63f, 392.00f, 523.25f, 392.00f, 329.63f, 392.00f, 261.63f },
                new[] { 196.00f, 246.94f, 293.66f, 392.00f, 293.66f, 246.94f, 293.66f, 196.00f }
            };

            float[][] pads =
            {
                new[] { 220.00f, 261.63f, 329.63f },
                new[] { 174.61f, 220.00f, 261.63f },
                new[] { 261.63f, 329.63f, 392.00f },
                new[] { 196.00f, 246.94f, 293.66f }
            };

            float[] bassRoots = { 110.00f, 87.31f, 130.81f, 98.00f };

            for (int bar = 0; bar < 4; bar++)
            {
                float barStart = bar * 4f * beat;

                // Soft pad chord held for the whole bar.
                for (int n = 0; n < pads[bar].Length; n++)
                {
                    AddNote(buffer, barStart, 4f * beat, pads[bar][n], pads[bar][n], Wave.Sine, 0.055f, attack: 0.25f, decay: 0.35f, release: 0.4f);
                }

                // Dreamy triangle arpeggio in eighth notes.
                for (int i = 0; i < 8; i++)
                {
                    float start = barStart + i * 0.5f * beat;
                    AddNote(buffer, start, 0.5f * beat, arps[bar][i], arps[bar][i], Wave.Triangle, 0.11f, attack: 0.01f, decay: 2.2f, release: 0.09f);
                }

                // Bass pulse on every beat.
                for (int b = 0; b < 4; b++)
                {
                    float start = barStart + b * beat;
                    AddNote(buffer, start, beat * 0.92f, bassRoots[bar], bassRoots[bar], Wave.Sine, 0.20f, attack: 0.01f, decay: 1.6f, release: 0.12f);
                }

                // Very light off-beat shaker.
                for (int i = 0; i < 8; i++)
                {
                    if (i % 2 == 1) AddHat(buffer, barStart + i * 0.5f * beat, 0.018f, 0.035f);
                }
            }

            FinishAndWrite(SetupPaths.MenuMusicPath, buffer, true);
        }

        private static void GenerateGameplayTheme()
        {
            const float beat = 60f / 140f;     // 140 BPM
            float totalSeconds = 16f * beat;   // four bars
            float[] buffer = NewBuffer(totalSeconds);

            // Lead melody (eighth notes, 8 per bar).
            float[][] melodies =
            {
                new[] { 329.63f, 392.00f, 523.25f, 392.00f, 329.63f, 392.00f, 440.00f, 392.00f },
                new[] { 293.66f, 392.00f, 493.88f, 392.00f, 293.66f, 392.00f, 440.00f, 392.00f },
                new[] { 329.63f, 440.00f, 523.25f, 440.00f, 329.63f, 440.00f, 493.88f, 440.00f },
                new[] { 349.23f, 440.00f, 523.25f, 440.00f, 349.23f, 440.00f, 523.25f, 523.25f }
            };

            // Lower triangle arpeggio to fill the harmony.
            float[][] chords =
            {
                new[] { 261.63f, 329.63f, 392.00f, 329.63f },
                new[] { 246.94f, 293.66f, 392.00f, 293.66f },
                new[] { 220.00f, 261.63f, 329.63f, 261.63f },
                new[] { 174.61f, 220.00f, 261.63f, 220.00f }
            };

            float[] bassRoots = { 130.81f, 98.00f, 110.00f, 87.31f };

            for (int bar = 0; bar < 4; bar++)
            {
                float barStart = bar * 4f * beat;

                // Lead melody.
                for (int i = 0; i < 8; i++)
                {
                    float start = barStart + i * 0.5f * beat;
                    AddNote(buffer, start, 0.5f * beat * 0.88f, melodies[bar][i], melodies[bar][i], Wave.Square, 0.10f, attack: 0.004f, decay: 5.5f, release: 0.025f);
                    AddNote(buffer, start, 0.5f * beat * 0.88f, melodies[bar][i] * 2f, melodies[bar][i] * 2f, Wave.Sine, 0.025f, attack: 0.004f, decay: 7f, release: 0.025f);
                }

                // Harmony arpeggio.
                for (int i = 0; i < 8; i++)
                {
                    float start = barStart + i * 0.5f * beat;
                    float f = chords[bar][i % 4];
                    AddNote(buffer, start, 0.5f * beat * 0.9f, f, f, Wave.Triangle, 0.06f, attack: 0.006f, decay: 3.5f, release: 0.03f);
                }

                // Bass: root notes on each beat, octave pop on the off beats.
                for (int b = 0; b < 4; b++)
                {
                    float start = barStart + b * beat;
                    float root = bassRoots[bar];
                    AddNote(buffer, start, beat * 0.85f, root, root, Wave.Square, 0.13f, attack: 0.004f, decay: 3.2f, release: 0.04f);
                    AddNote(buffer, start, beat * 0.85f, root, root, Wave.Sine, 0.16f, attack: 0.004f, decay: 3.2f, release: 0.04f);
                    AddNote(buffer, start + 0.5f * beat, beat * 0.3f, root * 2f, root * 2f, Wave.Triangle, 0.06f, attack: 0.004f, decay: 6f, release: 0.03f);
                }

                // Drums: kick, snare, hats.
                for (int b = 0; b < 4; b++)
                {
                    float start = barStart + b * beat;
                    if (b == 0 || b == 2) AddKick(buffer, start, 0.32f);
                    if (b == 1 || b == 3) AddSnare(buffer, start, 0.13f);
                }

                for (int i = 0; i < 8; i++)
                {
                    AddHat(buffer, barStart + i * 0.5f * beat, i % 2 == 0 ? 0.022f : 0.034f, 0.03f);
                }
            }

            FinishAndWrite(SetupPaths.GameplayMusicPath, buffer, true);
        }

        // --------------------------------------------------------- SFX

        private static void GenerateJump()
        {
            float[] buffer = NewBuffer(0.17f);
            AddNote(buffer, 0f, 0.15f, 260f, 720f, Wave.Square, 0.30f, attack: 0.003f, decay: 7f, release: 0.03f);
            AddNote(buffer, 0f, 0.15f, 520f, 1440f, Wave.Sine, 0.08f, attack: 0.003f, decay: 9f, release: 0.03f);
            FinishAndWrite(SetupPaths.JumpSfxPath, buffer, false);
        }

        private static void GenerateDoubleJump()
        {
            float[] buffer = NewBuffer(0.18f);
            AddNote(buffer, 0f, 0.14f, 480f, 1080f, Wave.Square, 0.26f, attack: 0.002f, decay: 8f, release: 0.025f);
            AddNote(buffer, 0.05f, 0.12f, 1568f, 1568f, Wave.Sine, 0.10f, attack: 0.002f, decay: 10f, release: 0.02f);
            FinishAndWrite(SetupPaths.DoubleJumpSfxPath, buffer, false);
        }

        private static void GenerateLand()
        {
            float[] buffer = NewBuffer(0.12f);
            AddNote(buffer, 0f, 0.1f, 120f, 55f, Wave.Sine, 0.38f, attack: 0.002f, decay: 16f, release: 0.02f);
            AddNote(buffer, 0f, 0.07f, 0f, 0f, Wave.Noise, 0.16f, attack: 0.001f, decay: 28f, release: 0.02f);
            FinishAndWrite(SetupPaths.LandSfxPath, buffer, false);
        }

        private static void GenerateCoin()
        {
            float[] buffer = NewBuffer(0.2f);
            AddNote(buffer, 0f, 0.07f, 987.77f, 987.77f, Wave.Square, 0.20f, attack: 0.002f, decay: 6f, release: 0.015f);
            AddNote(buffer, 0f, 0.07f, 987.77f, 987.77f, Wave.Sine, 0.12f, attack: 0.002f, decay: 6f, release: 0.015f);
            AddNote(buffer, 0.06f, 0.12f, 1318.51f, 1318.51f, Wave.Square, 0.20f, attack: 0.002f, decay: 4.5f, release: 0.04f);
            AddNote(buffer, 0.06f, 0.12f, 1318.51f, 1318.51f, Wave.Sine, 0.12f, attack: 0.002f, decay: 4.5f, release: 0.04f);
            FinishAndWrite(SetupPaths.CoinSfxPath, buffer, false);
        }

        private static void GenerateHit()
        {
            float[] buffer = NewBuffer(0.36f);
            AddNote(buffer, 0f, 0.32f, 240f, 55f, Wave.Square, 0.34f, attack: 0.002f, decay: 5.5f, release: 0.04f);
            AddNote(buffer, 0f, 0.22f, 0f, 0f, Wave.Noise, 0.26f, attack: 0.001f, decay: 9f, release: 0.03f);
            FinishAndWrite(SetupPaths.HitSfxPath, buffer, false);
        }

        private static void GenerateGameOver()
        {
            float[] buffer = NewBuffer(0.95f);
            float[] notes = { 523.25f, 392.00f, 329.63f, 261.63f };
            for (int i = 0; i < notes.Length; i++)
            {
                float start = i * 0.19f;
                float dur = i == notes.Length - 1 ? 0.36f : 0.18f;
                AddNote(buffer, start, dur, notes[i], notes[i], Wave.Triangle, 0.24f, attack: 0.008f, decay: 2.4f, release: 0.07f);
                AddNote(buffer, start, dur, notes[i] * 0.5f, notes[i] * 0.5f, Wave.Sine, 0.12f, attack: 0.008f, decay: 2.0f, release: 0.07f);
            }
            FinishAndWrite(SetupPaths.GameOverSfxPath, buffer, false);
        }

        private static void GenerateButtonClick()
        {
            float[] buffer = NewBuffer(0.07f);
            AddNote(buffer, 0f, 0.05f, 1250f, 900f, Wave.Square, 0.16f, attack: 0.001f, decay: 26f, release: 0.012f);
            AddNote(buffer, 0f, 0.05f, 1250f, 900f, Wave.Sine, 0.10f, attack: 0.001f, decay: 26f, release: 0.012f);
            FinishAndWrite(SetupPaths.ButtonClickSfxPath, buffer, false);
        }

        // ------------------------------------------------------- Synthesis

        private static float[] NewBuffer(float seconds)
        {
            return new float[Mathf.RoundToInt(seconds * SampleRate)];
        }

        /// <summary>Adds a single synth note (with envelope and optional pitch sweep) into the buffer.</summary>
        private static void AddNote(float[] buffer, float startSeconds, float durationSeconds, float freqStart, float freqEnd,
            Wave wave, float amplitude, float attack = 0.005f, float decay = 0f, float release = 0.02f)
        {
            int startSample = Mathf.RoundToInt(startSeconds * SampleRate);
            int noteSamples = Mathf.RoundToInt(durationSeconds * SampleRate);
            if (noteSamples <= 0) return;

            // Guard against NaN / zero frequencies for noise notes.
            bool isNoise = wave == Wave.Noise;
            float phase = 0f;
            float releaseSamples = Mathf.Max(1f, release * SampleRate);
            float attackSamples = Mathf.Max(1f, attack * SampleRate);
            uint noiseState = (uint)(startSample * 2654435761u + noteSamples * 40503u + 12345u);

            for (int i = 0; i < noteSamples; i++)
            {
                int index = startSample + i;
                if (index < 0 || index >= buffer.Length) break;

                float t = i / (float)SampleRate;
                float progress = i / (float)noteSamples;

                // Envelope: linear attack, exponential decay, linear release.
                float env = 1f;
                if (i < attackSamples) env *= i / attackSamples;
                if (decay > 0f) env *= Mathf.Exp(-decay * t);
                float remaining = noteSamples - i;
                if (remaining < releaseSamples) env *= remaining / releaseSamples;

                float sample;
                if (isNoise)
                {
                    // Fast xorshift noise, deterministic for reproducible builds.
                    noiseState ^= noiseState << 13;
                    noiseState ^= noiseState >> 17;
                    noiseState ^= noiseState << 5;
                    sample = (noiseState / (float)uint.MaxValue) * 2f - 1f;
                }
                else
                {
                    float freq = Mathf.Lerp(freqStart, freqEnd, progress);
                    phase += freq / SampleRate;
                    if (phase >= 1f) phase -= Mathf.Floor(phase);
                    sample = Oscillate(wave, phase);
                }

                buffer[index] += sample * amplitude * env;
            }
        }

        private static float Oscillate(Wave wave, float phase)
        {
            switch (wave)
            {
                case Wave.Sine: return Mathf.Sin(phase * Mathf.PI * 2f);
                case Wave.Triangle: return 4f * Mathf.Abs(phase - 0.5f) - 1f;
                case Wave.Square: return phase < 0.5f ? 1f : -1f;
                case Wave.Saw: return phase * 2f - 1f;
                default: return 0f;
            }
        }

        private static void AddKick(float[] buffer, float startSeconds, float amplitude)
        {
            int startSample = Mathf.RoundToInt(startSeconds * SampleRate);
            int samples = Mathf.RoundToInt(0.14f * SampleRate);
            float phase = 0f;

            for (int i = 0; i < samples; i++)
            {
                int index = startSample + i;
                if (index < 0 || index >= buffer.Length) break;

                float t = i / (float)SampleRate;
                float freq = Mathf.Lerp(140f, 45f, Mathf.Clamp01(t / 0.09f));
                phase += freq / SampleRate;
                float env = Mathf.Exp(-16f * t);
                buffer[index] += Mathf.Sin(phase * Mathf.PI * 2f) * amplitude * env;
            }
        }

        private static void AddSnare(float[] buffer, float startSeconds, float amplitude)
        {
            int startSample = Mathf.RoundToInt(startSeconds * SampleRate);
            int samples = Mathf.RoundToInt(0.1f * SampleRate);
            uint state = (uint)(startSample * 747796405u + 2891336453u);

            for (int i = 0; i < samples; i++)
            {
                int index = startSample + i;
                if (index < 0 || index >= buffer.Length) break;

                float t = i / (float)SampleRate;
                state ^= state << 13;
                state ^= state >> 17;
                state ^= state << 5;
                float noise = (state / (float)uint.MaxValue) * 2f - 1f;
                float env = Mathf.Exp(-24f * t);
                buffer[index] += noise * amplitude * env;
            }
        }

        private static void AddHat(float[] buffer, float startSeconds, float amplitude, float durationSeconds)
        {
            int startSample = Mathf.RoundToInt(startSeconds * SampleRate);
            int samples = Mathf.RoundToInt(durationSeconds * SampleRate);
            uint state = (uint)(startSample * 1103515245u + 12345u);

            for (int i = 0; i < samples; i++)
            {
                int index = startSample + i;
                if (index < 0 || index >= buffer.Length) break;

                float t = i / (float)SampleRate;
                state ^= state << 13;
                state ^= state >> 17;
                state ^= state << 5;
                float noise = (state / (float)uint.MaxValue) * 2f - 1f;
                float env = Mathf.Exp(-55f * t);
                buffer[index] += noise * amplitude * env;
            }
        }

        // ------------------------------------------------------- WAV output

        private static void FinishAndWrite(string assetPath, float[] buffer, bool isMusic)
        {
            // Soft clip + normalisation so tracks never distort.
            float peak = 0f;
            for (int i = 0; i < buffer.Length; i++)
            {
                peak = Mathf.Max(peak, Mathf.Abs(buffer[i]));
            }

            if (peak > 0.92f)
            {
                float scale = 0.92f / peak;
                for (int i = 0; i < buffer.Length; i++) buffer[i] *= scale;
            }

            // 3 ms fade at both ends removes clicks and keeps loops clean.
            int fade = Mathf.Min(SampleRate / 300, buffer.Length / 2);
            for (int i = 0; i < fade; i++)
            {
                float t = i / (float)fade;
                buffer[i] *= t;
                buffer[buffer.Length - 1 - i] *= t;
            }

            WriteWav(assetPath, buffer);
            AudioImportSettings.Configure(assetPath, isMusic);
        }

        private static void WriteWav(string assetPath, float[] samples)
        {
            string fullPath = SetupPaths.Absolute(assetPath);
            string directory = Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);

            using (FileStream stream = new FileStream(fullPath, FileMode.Create))
            using (BinaryWriter writer = new BinaryWriter(stream))
            {
                int dataSize = samples.Length * 2;

                writer.Write(new[] { 'R', 'I', 'F', 'F' });
                writer.Write(36 + dataSize);
                writer.Write(new[] { 'W', 'A', 'V', 'E' });

                writer.Write(new[] { 'f', 'm', 't', ' ' });
                writer.Write(16);                          // PCM header size
                writer.Write((short)1);                    // PCM format
                writer.Write((short)1);                    // mono
                writer.Write(SampleRate);
                writer.Write(SampleRate * 2);              // byte rate
                writer.Write((short)2);                    // block align
                writer.Write((short)16);                   // bits per sample

                writer.Write(new[] { 'd', 'a', 't', 'a' });
                writer.Write(dataSize);

                for (int i = 0; i < samples.Length; i++)
                {
                    float clamped = Mathf.Clamp(samples[i], -1f, 1f);
                    writer.Write((short)Mathf.RoundToInt(clamped * 32767f));
                }
            }
        }
    }
}

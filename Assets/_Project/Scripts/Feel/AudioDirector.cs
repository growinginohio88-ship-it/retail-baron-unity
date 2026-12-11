using System.Collections.Generic;
using RetailBaron.Core;
using RetailBaron.Simulation;
using RetailBaron.UI;
using UnityEngine;

namespace RetailBaron.Feel
{
    /// <summary>
    /// Synthesized placeholder audio: procedural sine blips per trigger so the game
    /// is never silent before final banks land (JUICE_AND_FEEDBACK_NOTES §4).
    /// Gated by GameSettings.SoundOn / MusicOn. Swap clips for final banks later.
    /// </summary>
    public class AudioDirector : MonoBehaviour
    {
        public GameLoop game;

        AudioSource _sfx, _music;
        readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>();
        StoreSimulation _hooked;

        void Awake()
        {
            if (game == null) game = FindFirstObjectByType<GameLoop>();
            _sfx = gameObject.AddComponent<AudioSource>();
            _music = gameObject.AddComponent<AudioSource>();
            _music.loop = true;
            _music.volume = 0.12f;
            _music.clip = PadLoop();
            BuildClips();
        }

        void Update()
        {
            bool wantMusic = GameSettings.MusicOn;
            if (wantMusic && !_music.isPlaying) _music.Play();
            else if (!wantMusic && _music.isPlaying) _music.Stop();
            if (_hooked != null && _hooked.Rushing) _music.pitch = 1.06f; // intensity lift
            else _music.pitch = 1f;
            if (game != null && game.Sim != null) Hook(game.Sim);
        }

        void Hook(StoreSimulation s)
        {
            if (_hooked == s) return;
            _hooked = s;
            s.OnSale += (c, amt, manual) => Play(manual ? "saleManual" : "saleAuto", manual ? 0.9f : 0.55f,
                1f + Mathf.Min(0.5f, (s.Combo - 1f) * 0.6f)); // combo raises pitch
            s.OnRestock += (sh, units, cost) => Play("restock", 0.6f);
            s.OnSoldOut += (c, sh) => Play("soldOut", 0.7f);
            s.OnWalkout += c => Play("walkout", 0.8f);
            s.OnGoalComplete += (n, g) => Play("goal", 0.95f);
            s.OnTierUp += t => Play("tierUp", 1f);
            s.OnUpgrade += (id, lvl) => Play("upgrade", 0.8f);
            s.OnRushStart += () => Play("rushStart", 0.9f);
            s.OnRushEnd += () => Play("rushEnd", 0.7f);
            s.OnBuyout += r => Play("buyout", 1f);
            s.OnShelfBuilt += sh => Play("restock", 0.7f, 0.85f);
        }

        public void Play(string key, float volume = 0.8f, float pitch = 1f)
        {
            if (!GameSettings.SoundOn) return;
            if (!_clips.TryGetValue(key, out var clip) || clip == null) return;
            _sfx.pitch = pitch;
            _sfx.PlayOneShot(clip, volume);
        }

        void BuildClips()
        {
            _clips["saleManual"] = Tone("saleManual", new[] { 1320f, 1760f }, 0.09f, 0.5f);
            _clips["saleAuto"] = Tone("saleAuto", new[] { 990f, 1320f }, 0.07f, 0.35f);
            _clips["restock"] = Tone("restock", new[] { 330f, 440f }, 0.10f, 0.45f);
            _clips["soldOut"] = Tone("soldOut", new[] { 392f, 311f }, 0.14f, 0.45f);
            _clips["walkout"] = Tone("walkout", new[] { 440f, 349f, 262f }, 0.16f, 0.5f);
            _clips["goal"] = Tone("goal", new[] { 659f, 880f, 1318f }, 0.22f, 0.55f);
            _clips["tierUp"] = Tone("tierUp", new[] { 523f, 659f, 784f, 1046f, 1318f }, 0.45f, 0.6f);
            _clips["upgrade"] = Tone("upgrade", new[] { 784f, 1046f }, 0.14f, 0.5f);
            _clips["rushStart"] = Tone("rushStart", new[] { 392f, 523f, 659f, 880f }, 0.30f, 0.55f);
            _clips["rushEnd"] = Tone("rushEnd", new[] { 659f, 523f, 392f }, 0.25f, 0.45f);
            _clips["buyout"] = Tone("buyout", new[] { 523f, 784f, 1046f, 1568f }, 0.55f, 0.65f);
        }

        // Short arpeggio of sine notes with exponential decay — dry, phone-speaker safe.
        static AudioClip Tone(string name, float[] freqs, float seconds, float amp)
        {
            const int rate = 44100;
            int total = Mathf.Max(1, (int)(rate * seconds));
            var data = new float[total];
            int per = total / freqs.Length;
            for (int i = 0; i < total; i++)
            {
                int note = Mathf.Min(freqs.Length - 1, i / Mathf.Max(1, per));
                float t = i / (float)rate;
                float env = Mathf.Exp(-3.5f * i / (float)total);
                data[i] = amp * env * (Mathf.Sin(2f * Mathf.PI * freqs[note] * t)
                                       + 0.3f * Mathf.Sin(4f * Mathf.PI * freqs[note] * t));
            }
            var clip = AudioClip.Create(name, total, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        // Quiet warm pad: two detuned sines on a slow swell, looped.
        static AudioClip PadLoop()
        {
            const int rate = 44100;
            int total = rate * 8;
            var data = new float[total];
            for (int i = 0; i < total; i++)
            {
                float t = i / (float)rate;
                float swell = 0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * t / 8f);
                data[i] = 0.25f * swell * (Mathf.Sin(2f * Mathf.PI * 261.6f * t)
                                         + 0.7f * Mathf.Sin(2f * Mathf.PI * 329.6f * t)
                                         + 0.5f * Mathf.Sin(2f * Mathf.PI * 392f * t));
            }
            var clip = AudioClip.Create("musicPad", total, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}

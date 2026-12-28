using System.Collections.Generic;
using UnityEngine;

namespace PizzaHustle
{
    public enum Sfx { Cut, Cardboard, Register, Good, Bad, Fanfare, Ding, Warn, Print, Tick }

    /// <summary>Every noise is made sample by sample: kitchen textures while the finger works, and short cues.</summary>
    [RequireComponent(typeof(AudioSource))]
    public class Sound : MonoBehaviour
    {
        public volatile float Wet, Rustle, Sizzle, Room;        // 0 to 1, set while things happen
        public volatile int Thumps, Rips;
        public float Sauce, Cheese, OvenNear;                    // 0 to 1, for the recorded loops and strokes
        int _thumps, _rips;
        double _thump = -1, _rip = -1, _rate = 48000;
        float _wet, _dry, _low, _mid, _grain, _sizzle, _spit, _room, _hum, _phase;
        uint _seed = 2463534242u;

        struct Voice { public float freq, to, level, noise; public double at, length; }
        readonly List<Voice> _voices = new();
        readonly object _lock = new();

        // the delivered recordings; anything missing falls back to the made-up noise
        readonly Dictionary<string, AudioClip> _clips = new();
        AudioSource _shots, _ambience, _oven, _fry, _sauce, _cheese;
        float _slapped, _placed;
        volatile bool _hasFry, _hasRoom;
        public bool HasSauce => _sauce && _sauce.clip;
        public bool HasCheese => _cheese && _cheese.clip;
        public bool Recorded => _clips.Count > 0;

        void Awake()
        {
            _rate = AudioSettings.outputSampleRate;
            GetComponent<AudioSource>().Play();
            foreach (var c in Resources.LoadAll<AudioClip>("Sounds")) _clips[c.name] = c;
            _shots = Source(null, false);
            _ambience = Source("kitchen_ambience_loop", true);
            _oven = Source("oven_loop", true);
            _fry = Source("sizzle_loop", true);
            _sauce = Source("sauce_spread", false);
            _cheese = Source("cheese_sprinkle", false);
            _hasFry = _fry.clip;
            _hasRoom = _ambience.clip;
        }

        // each on its own object, so the hand-made noise filter does not touch them
        AudioSource Source(string clip, bool loop)
        {
            var go = new GameObject(clip ?? "shots");
            go.transform.SetParent(transform, false);
            var a = go.AddComponent<AudioSource>();
            a.playOnAwake = false;
            a.loop = loop;
            a.volume = clip == null ? 1f : 0f;
            if (clip != null && _clips.TryGetValue(clip, out var c)) a.clip = c;
            return a;
        }

        bool Shot(string name, float level)
        {
            if (!_clips.TryGetValue(name, out var c)) return false;
            _shots.PlayOneShot(c, level);
            return true;
        }

        /// <summary>Dough landing on wood.</summary>
        public void Slap()
        {
            if (Time.unscaledTime - _slapped < 0.12f) return;
            _slapped = Time.unscaledTime;
            if (!Shot("dough_slap", 0.8f)) Thumps++;
        }

        /// <summary>A topping set down; dragging a trail does not machine-gun it.</summary>
        public void Place()
        {
            if (Time.unscaledTime - _placed < 0.07f) return;
            _placed = Time.unscaledTime;
            Shot("topping_place", 0.55f);
        }

        static void Ease(AudioSource a, float to)
        {
            if (!a.clip) return;
            a.volume = Mathf.MoveTowards(a.volume, to, Time.unscaledDeltaTime * 2.5f);
            if (a.volume > 0.001f && !a.isPlaying) a.Play();
            else if (a.volume <= 0.001f && a.isPlaying) a.Stop();
        }

        static void Stroke(AudioSource a, float level)
        {
            if (!a.clip) return;
            if (level > 0.05f)
            {
                a.volume = 0.35f + 0.45f * level;
                if (!a.isPlaying) a.Play();
            }
            else if (a.isPlaying)
            {
                a.volume = Mathf.MoveTowards(a.volume, 0f, Time.unscaledDeltaTime * 4f);
                if (a.volume <= 0.001f) a.Stop();
            }
        }

        void LateUpdate()
        {
            Ease(_ambience, Room * 0.45f);
            Ease(_oven, OvenNear * 0.4f);
            Ease(_fry, Sizzle * 0.55f);
            Stroke(_sauce, Sauce);
            Stroke(_cheese, Cheese);
        }

        void Note(float freq, float delay, float length, float level = 0.25f, float noise = 0f, float to = 0f)
        {
            lock (_lock) _voices.Add(new Voice { freq = freq, to = to <= 0f ? freq : to, level = level, noise = noise, at = -delay, length = length });
        }

        public void Play(Sfx s)
        {
            string clip = s == Sfx.Print ? "ticket_print" : s == Sfx.Cut ? "pizza_cut" : s == Sfx.Cardboard ? "box_fold" : s == Sfx.Register ? "register" : s == Sfx.Fanfare ? "promotion" : null;
            if (clip != null && Shot(clip, 0.8f)) return;
            switch (s)
            {
                case Sfx.Cut: Note(1800, 0, 0.14f, 0.3f, 0.85f, 500); break;
                case Sfx.Cardboard: for (int i = 0; i < 5; i++) Note(300 + i * 90, i * 0.035f, 0.05f, 0.35f, 0.95f); break;
                case Sfx.Register: Note(1318, 0, 0.12f); Note(1760, 0.08f, 0.35f); Note(2637, 0.08f, 0.25f, 0.1f); break;
                case Sfx.Good: Note(660, 0, 0.14f); Note(880, 0.1f, 0.14f); Note(1100, 0.2f, 0.3f); break;
                case Sfx.Bad: Note(220, 0, 0.25f, 0.3f); Note(155, 0.2f, 0.45f, 0.3f); break;
                case Sfx.Fanfare: Note(523, 0, 0.16f); Note(659, 0.13f, 0.16f); Note(784, 0.26f, 0.16f); Note(1046, 0.39f, 0.55f, 0.3f); Note(784, 0.39f, 0.55f, 0.15f); break;
                case Sfx.Ding: Note(2093, 0, 0.6f, 0.22f); Note(3136, 0, 0.3f, 0.08f); break;
                case Sfx.Warn: for (int i = 0; i < 3; i++) Note(940, i * 0.16f, 0.09f, 0.22f); break;
                case Sfx.Print: for (int i = 0; i < 9; i++) Note(2400, i * 0.045f, 0.018f, 0.18f, 0.6f); break;
                case Sfx.Tick: Note(1500, 0, 0.04f, 0.15f); break;
            }
        }

        float Noise()
        {
            _seed ^= _seed << 13; _seed ^= _seed >> 17; _seed ^= _seed << 5;
            return (_seed & 0xffff) / 32768f - 1f;
        }

        void OnAudioFilterRead(float[] data, int channels)
        {
            if (Thumps != _thumps) { _thumps = Thumps; _thump = 0; }
            if (Rips != _rips) { _rips = Rips; _rip = 0; }
            for (int i = 0; i < data.Length; i += channels)
            {
                _wet += (Wet - _wet) * 0.0008f;
                _dry += (Rustle - _dry) * 0.0008f;
                float w = Noise();
                _low += (w - _low) * 0.03f;
                _mid += (w - _mid) * 0.18f;
                if (Mathf.Abs(Noise()) > 0.9993f) _grain = 1f;
                _grain *= 0.992f;
                float s = (_mid - _low) * (0.25f + _grain) * _wet * 0.5f + (w - _mid) * _grain * _dry * 0.5f;
                _sizzle += (Sizzle - _sizzle) * 0.0004f;
                if (Mathf.Abs(Noise()) > 0.998f) _spit = 1f;
                float made = _hasFry ? 0f : 1f;
                _spit *= 0.96f;
                s += (w - _mid) * (0.05f + _spit * 0.35f) * _sizzle * made;
                // the room: extractor hum and a murmur from out front
                _room += (Room - _room) * 0.0002f;
                _hum += (w - _hum) * 0.008f;
                _phase += (float)(2 * Mathf.PI * 60 / _rate);
                s += (_hum * 0.22f + Mathf.Sin(_phase) * 0.006f) * _room * (_hasRoom ? 0f : 1f);
                if (_thump >= 0)
                {
                    s += (Mathf.Sin((float)(_thump * 2 * Mathf.PI * 85)) * 0.35f + _low * 1.2f) * Mathf.Exp((float)-_thump * 28f);
                    _thump += 1 / _rate;
                    if (_thump > 0.2) _thump = -1;
                }
                if (_rip >= 0)
                {
                    s += (w - _low) * _grain * 0.7f * Mathf.Exp((float)-_rip * 9f);
                    _rip += 1 / _rate;
                    if (_rip > 0.4) _rip = -1;
                }
                lock (_lock)
                    for (int k = _voices.Count - 1; k >= 0; k--)
                    {
                        var v = _voices[k];
                        if (v.at >= 0)
                        {
                            float part = (float)(v.at / v.length), env = Mathf.Min(1f, (float)v.at * 400f) * (1f - part) * (1f - part);
                            float tone = Mathf.Sin((float)(v.at * 2 * Mathf.PI * Mathf.Lerp(v.freq, v.to, part)));
                            s += Mathf.Lerp(tone, w, v.noise) * env * v.level;
                        }
                        v.at += 1 / _rate;
                        if (v.at >= v.length) _voices.RemoveAt(k);
                        else _voices[k] = v;
                    }
                for (int c = 0; c < channels; c++) data[i + c] = s;
            }
        }
    }
}

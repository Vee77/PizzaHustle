using UnityEngine;

namespace PizzaHustle
{
    /// <summary>Kitchen noises made sample by sample: dough thumps, wet sauce, dry cheese, a ripping tear.</summary>
    [RequireComponent(typeof(AudioSource))]
    public class Sound : MonoBehaviour
    {
        public volatile float Wet, Rustle, Sizzle;           // 0 to 1, set while the finger works
        public volatile int Thumps, Rips;
        int _thumps, _rips;
        double _thump = -1, _rip = -1, _rate = 48000;
        float _wet, _dry, _low, _mid, _grain, _sizzle, _spit;
        uint _seed = 2463534242u;

        void Awake()
        {
            _rate = AudioSettings.outputSampleRate;
            GetComponent<AudioSource>().Play();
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
                _spit *= 0.96f;
                s += (w - _mid) * (0.05f + _spit * 0.35f) * _sizzle;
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
                for (int c = 0; c < channels; c++) data[i + c] = s;
            }
        }
    }
}

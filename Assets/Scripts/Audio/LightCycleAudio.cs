using UnityEngine;

namespace GridLegacy
{
    /// <summary>
    /// Procedural Web/DSP-style synth audio for the Light Cycle engine hum,
    /// pitch-shifting with speed and adding harmonic grit on Boost and Graze.
    /// Zero external audio clips required.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    [RequireComponent(typeof(LightCycleController))]
    public class LightCycleAudio : MonoBehaviour
    {
        [SerializeField] private float baseFrequency = 58f;
        [SerializeField] private float maxFrequency = 148f;
        [SerializeField] private float masterVolume = 0.14f;

        private LightCycleController _cycle;
        private AudioSource _audioSource;
        private double _phase1;
        private double _phase2;
        private float _sampleRate = 48000f;
        private float _currentFreq;
        private bool _isBoosting;
        private bool _isGrazing;
        private bool _isAlive = true;

        private void Awake()
        {
            _cycle = GetComponent<LightCycleController>();
            _audioSource = GetComponent<AudioSource>();
            _sampleRate = AudioSettings.outputSampleRate;

            _audioSource.playOnAwake = true;
            _audioSource.loop = true;
            _audioSource.spatialBlend = _cycle.IsPlayer ? 0f : 0.85f;
            _audioSource.minDistance = 8f;
            _audioSource.maxDistance = 85f;
            _currentFreq = baseFrequency;
        }

        private void Update()
        {
            if (_cycle == null) return;
            _isAlive = _cycle.IsAlive;
            _isBoosting = _cycle.IsBoosting;
            _isGrazing = _cycle.IsGrazing;

            float speedNorm = Mathf.Clamp01((_cycle.CurrentSpeed - 30f) / 45f);
            _currentFreq = Mathf.Lerp(baseFrequency, maxFrequency, speedNorm);
        }

        private void OnAudioFilterRead(float[] data, int channels)
        {
            if (!_isAlive)
            {
                for (int i = 0; i < data.Length; i++) data[i] = 0f;
                return;
            }

            double inc1 = _currentFreq / _sampleRate;
            double inc2 = (_currentFreq * (_isBoosting ? 1.505 : 1.005)) / _sampleRate;
            float vol = masterVolume * (_isBoosting ? 1.35f : 1f);

            for (int i = 0; i < data.Length; i += channels)
            {
                _phase1 = (_phase1 + inc1) % 1.0;
                _phase2 = (_phase2 + inc2) % 1.0;

                // Dual sawtooth + sub-sine blend
                float saw1 = (float)(_phase1 * 2.0 - 1.0);
                float saw2 = (float)(_phase2 * 2.0 - 1.0);
                float sub = Mathf.Sin((float)(_phase1 * Mathf.PI * 2.0));

                float sample = (saw1 * 0.25f + saw2 * 0.25f + sub * 0.5f) * vol;

                if (_isGrazing)
                {
                    // High-frequency electric crackle
                    sample += (((float)_phase2 - 0.5f) * 0.18f);
                }

                for (int c = 0; c < channels; c++)
                {
                    data[i + c] = sample;
                }
            }
        }
    }
}

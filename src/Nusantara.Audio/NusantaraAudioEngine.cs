using System.Numerics;
using Blitz.Net.Audio;
using Blitz.Net.Audio.OpenAL;
using Nusantara.Core.Simulation;

namespace Nusantara.Audio;

/// <summary>
/// Procedural Indonesian Nusantara audio engine powered by Blitz.Net.Audio and OpenAL Soft.
/// Synthesizes authentic Pelog-scale gamelan chimes, Kendang/Bedug war drums, Lantaka cannons,
/// keris clashes, mystic rift swells, and a looping Nusantara gamelan ambient loop.
/// </summary>
public sealed class NusantaraAudioEngine : IDisposable
{
    private const int SampleRate = 48000;
    private readonly AudioMixer _mixer;
    private IAudioOutput? _output;
    private readonly Dictionary<AudioCueKind, AudioClip> _clips = new();
    private readonly AudioClip _gamelanAmbient;
    private bool _started;
    private bool _muted;
    private float _masterVolume = 0.65f;
    private readonly float[] _cooldowns = new float[16];

    public bool Muted
    {
        get => _muted;
        set
        {
            _muted = value;
            _mixer.Master.Volume = value ? 0f : _masterVolume;
        }
    }

    public float MasterVolume
    {
        get => _masterVolume;
        set
        {
            _masterVolume = Math.Clamp(value, 0f, 1f);
            if (!_muted) _mixer.Master.Volume = _masterVolume;
        }
    }

    public NusantaraAudioEngine(bool enableHardwareOutput = true)
    {
        _mixer = new AudioMixer(SampleRate, maxVoices: 48, masterLimiter: true);
        _mixer.Master.Volume = _masterVolume;
        _mixer.Music.Volume = 0.24f;
        _mixer.Sfx.Volume = 0.72f;
        _mixer.Ui.Volume = 0.65f;

        // Synthesize Pelog gamelan & Nusantara combat clips
        _clips[AudioCueKind.Select] = SynthesizeGamelanNote(587.33f, 0.16f, 0.35f);            // D5 Pelog chime
        _clips[AudioCueKind.MoveOrder] = SynthesizeGamelanChord([440f, 554.37f], 0.20f, 0.32f);
        _clips[AudioCueKind.AttackOrder] = SynthesizeWarDrum(118f, 0.28f, 0.55f);             // Kendang strike
        _clips[AudioCueKind.SwordHit] = SynthesizeKerisClash(0.14f);
        _clips[AudioCueKind.ArrowShot] = SynthesizeArrowTwang(0.12f);
        _clips[AudioCueKind.CannonBoom] = SynthesizeLantakaCannon(0.55f);
        _clips[AudioCueKind.HeroSkill] = SynthesizeMysticChord([293.66f, 440f, 587.33f, 830.61f], 0.75f);
        _clips[AudioCueKind.BuildingComplete] = SynthesizeGamelanChord([392f, 523.25f, 659.25f], 0.55f, 0.45f);
        _clips[AudioCueKind.UnitTrained] = SynthesizeGamelanChord([440f, 587.33f], 0.35f, 0.38f);
        _clips[AudioCueKind.LevelUp] = SynthesizeGamelanArpeggio([293.66f, 349.23f, 440f, 587.33f, 783.99f], 0.85f);
        _clips[AudioCueKind.RiftOpen] = SynthesizeRiftThunder(0.95f);
        _clips[AudioCueKind.VictoryFanfare] = SynthesizeGamelanArpeggio([293.66f, 392f, 440f, 587.33f, 659.25f, 880f], 1.45f);
        _clips[AudioCueKind.DefeatGong] = SynthesizeGongAgeng(110f, 1.8f);
        _clips[AudioCueKind.ArtifactFound] = SynthesizeGamelanArpeggio([523.25f, 659.25f, 783.99f, 1046.5f], 0.9f);

        _gamelanAmbient = SynthesizePelogAmbientLoop(12.0f);

        if (enableHardwareOutput)
        {
            try
            {
                _output = OpenALAudioOutput.CreateOrFallback(_mixer, _ => { });
                _started = true;
                _mixer.PlayMusic(_gamelanAmbient, crossfadeSeconds: 1.5f, volume: 0.32f, loop: true);
            }
            catch
            {
                _started = false;
            }
        }
    }

    public void Update(float dt)
    {
        for (int i = 0; i < _cooldowns.Length; i++)
            if (_cooldowns[i] > 0f) _cooldowns[i] = MathF.Max(0f, _cooldowns[i] - dt);
    }

    public void PlayCue(AudioCue cue, Vector2 cameraWorldCenter)
    {
        if (!_started || _muted) return;
        int id = (int)cue.Kind;
        if ((uint)id >= (uint)_cooldowns.Length) return;
        if (_cooldowns[id] > 0f) return;

        // Prevent audio spam during 1,000-unit clashes
        _cooldowns[id] = cue.Kind switch
        {
            AudioCueKind.SwordHit or AudioCueKind.ArrowShot => 0.10f,
            AudioCueKind.CannonBoom => 0.16f,
            _ => 0.05f
        };

        if (!_clips.TryGetValue(cue.Kind, out var clip)) return;

        float dist = Vector2.Distance(cue.WorldPos, cameraWorldCenter);
        bool isUi = cue.Kind is AudioCueKind.Select or AudioCueKind.MoveOrder or AudioCueKind.AttackOrder
            or AudioCueKind.VictoryFanfare or AudioCueKind.DefeatGong or AudioCueKind.LevelUp or AudioCueKind.ArtifactFound;

        float atten = isUi ? 1f : Math.Clamp(1f - dist / 1450f, 0f, 1f);
        if (atten < 0.05f) return;

        float pan = isUi ? 0f : Math.Clamp((cue.WorldPos.X - cameraWorldCenter.X) / 700f, -0.75f, 0.75f);
        float pitch = cue.Kind is AudioCueKind.SwordHit or AudioCueKind.ArrowShot or AudioCueKind.CannonBoom
            ? 0.92f + (cue.WorldPos.X % 17f) / 100f
            : 1.0f;

        _mixer.Play(clip, cue.Volume * atten, pan, pitch, loop: false, bus: isUi ? _mixer.Ui : _mixer.Sfx);
    }

    // ------------------------------------------------------------------ Procedural Nusantara Synthesizers

    private static AudioClip SynthesizeGamelanNote(float freq, float duration, float gain)
    {
        int n = (int)(SampleRate * duration);
        float[] buf = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SampleRate;
            float env = MathF.Min(1f, t * 140f) * MathF.Exp(-t * 9.5f);
            // Bronze metallophone harmonics (fundamental + inharmonic overtones characteristic of Javanese Saron/Bonang)
            float s = MathF.Sin(2f * MathF.PI * freq * t) * 0.65f
                    + MathF.Sin(2f * MathF.PI * freq * 2.756f * t) * 0.22f * MathF.Exp(-t * 14f)
                    + MathF.Sin(2f * MathF.PI * freq * 5.404f * t) * 0.13f * MathF.Exp(-t * 22f);
            buf[i] = s * env * gain;
        }
        return new AudioClip(buf, 1, SampleRate);
    }

    private static AudioClip SynthesizeGamelanChord(float[] freqs, float duration, float gain)
    {
        int n = (int)(SampleRate * duration);
        float[] buf = new float[n];
        float norm = gain / freqs.Length;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SampleRate;
            float env = MathF.Min(1f, t * 120f) * MathF.Exp(-t * 6.5f);
            float sum = 0f;
            for (int f = 0; f < freqs.Length; f++)
            {
                float fr = freqs[f];
                sum += MathF.Sin(2f * MathF.PI * fr * t) * 0.7f
                     + MathF.Sin(2f * MathF.PI * fr * 2.76f * t) * 0.3f * MathF.Exp(-t * 11f);
            }
            buf[i] = sum * env * norm;
        }
        return new AudioClip(buf, 1, SampleRate);
    }

    private static AudioClip SynthesizeGamelanArpeggio(float[] freqs, float duration)
    {
        int n = (int)(SampleRate * duration);
        float[] buf = new float[n];
        float step = duration * 0.52f / freqs.Length;
        for (int k = 0; k < freqs.Length; k++)
        {
            int start = (int)(k * step * SampleRate);
            float fr = freqs[k];
            for (int i = start; i < n; i++)
            {
                float t = (i - start) / (float)SampleRate;
                float env = MathF.Min(1f, t * 140f) * MathF.Exp(-t * 5.2f);
                buf[i] += (MathF.Sin(2f * MathF.PI * fr * t) * 0.7f + MathF.Sin(2f * MathF.PI * fr * 2.76f * t) * 0.25f) * env * 0.26f;
            }
        }
        return new AudioClip(buf, 1, SampleRate);
    }

    private static AudioClip SynthesizeGongAgeng(float baseFreq, float duration)
    {
        int n = (int)(SampleRate * duration);
        float[] buf = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SampleRate;
            float ombak = 0.78f + 0.22f * MathF.Sin(2f * MathF.PI * 2.6f * t); // Characteristic Javanese gong beating ("ombak")
            float env = MathF.Min(1f, t * 45f) * MathF.Exp(-t * 1.85f) * ombak;
            float s = MathF.Sin(2f * MathF.PI * baseFreq * t) * 0.65f
                    + MathF.Sin(2f * MathF.PI * baseFreq * 1.49f * t) * 0.22f
                    + MathF.Sin(2f * MathF.PI * baseFreq * 2.02f * t) * 0.13f;
            buf[i] = s * env * 0.55f;
        }
        return new AudioClip(buf, 1, SampleRate);
    }

    private static AudioClip SynthesizeWarDrum(float freq, float duration, float gain)
    {
        int n = (int)(SampleRate * duration);
        float[] buf = new float[n];
        float phase = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SampleRate;
            float f = freq * (0.55f + 0.95f * MathF.Exp(-t * 22f));
            phase += 2f * MathF.PI * f / SampleRate;
            float env = MathF.Min(1f, t * 250f) * MathF.Exp(-t * 11f);
            buf[i] = MathF.Sin(phase) * env * gain;
        }
        return new AudioClip(buf, 1, SampleRate);
    }

    private static AudioClip SynthesizeKerisClash(float duration)
    {
        int n = (int)(SampleRate * duration);
        float[] buf = new float[n];
        var rng = new Random(42);
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SampleRate;
            float env = MathF.Exp(-t * 26f);
            float metal = MathF.Sin(2f * MathF.PI * 1940f * t) * 0.35f + MathF.Sin(2f * MathF.PI * 3180f * t) * 0.25f;
            float noise = ((float)rng.NextDouble() * 2f - 1f) * 0.4f;
            buf[i] = (metal + noise) * env * 0.35f;
        }
        return new AudioClip(buf, 1, SampleRate);
    }

    private static AudioClip SynthesizeArrowTwang(float duration)
    {
        int n = (int)(SampleRate * duration);
        float[] buf = new float[n];
        var rng = new Random(19);
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SampleRate;
            float env = MathF.Exp(-t * 32f);
            float f = 680f - t * 2100f;
            float s = MathF.Sin(2f * MathF.PI * MathF.Max(140f, f) * t) * 0.45f + ((float)rng.NextDouble() * 2f - 1f) * 0.25f;
            buf[i] = s * env * 0.28f;
        }
        return new AudioClip(buf, 1, SampleRate);
    }

    private static AudioClip SynthesizeLantakaCannon(float duration)
    {
        int n = (int)(SampleRate * duration);
        float[] buf = new float[n];
        var rng = new Random(99);
        float lp = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SampleRate;
            float env = MathF.Min(1f, t * 200f) * MathF.Exp(-t * 5.2f);
            float white = (float)rng.NextDouble() * 2f - 1f;
            lp = lp * 0.88f + white * 0.12f;
            float boom = MathF.Sin(2f * MathF.PI * (82f * MathF.Exp(-t * 4f) + 34f) * t);
            buf[i] = (boom * 0.55f + lp * 1.4f) * env * 0.55f;
        }
        return new AudioClip(buf, 1, SampleRate);
    }

    private static AudioClip SynthesizeMysticChord(float[] freqs, float duration)
    {
        int n = (int)(SampleRate * duration);
        float[] buf = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SampleRate;
            float env = MathF.Min(1f, t * 14f) * MathF.Exp(-t * 3.1f);
            float s = 0f;
            for (int f = 0; f < freqs.Length; f++)
                s += MathF.Sin(2f * MathF.PI * freqs[f] * (1f + 0.008f * MathF.Sin(t * 9f)) * t);
            buf[i] = (s / freqs.Length) * env * 0.48f;
        }
        return new AudioClip(buf, 1, SampleRate);
    }

    private static AudioClip SynthesizeRiftThunder(float duration)
    {
        int n = (int)(SampleRate * duration);
        float[] buf = new float[n];
        var rng = new Random(77);
        float lp = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SampleRate;
            float env = MathF.Min(1f, t * 25f) * MathF.Exp(-t * 2.6f);
            lp = lp * 0.92f + ((float)rng.NextDouble() * 2f - 1f) * 0.08f;
            float sub = MathF.Sin(2f * MathF.PI * (55f + 22f * MathF.Sin(t * 14f)) * t);
            buf[i] = (sub * 0.45f + lp * 1.6f) * env * 0.55f;
        }
        return new AudioClip(buf, 1, SampleRate);
    }

    private static AudioClip SynthesizePelogAmbientLoop(float seconds)
    {
        // Authentic Pelog Bem pentatonic scale (Hz): D3, Eb3, G3, A3, Bb3, D4, Eb4, G4, A4
        float[] pelog = [293.66f, 311.13f, 392.00f, 440.00f, 466.16f, 587.33f, 622.25f, 783.99f];
        int[] melody = [0, 2, 3, 5, 3, 2, 4, 3, 0, 2, 5, 6, 5, 3, 2, 0];

        int n = (int)(SampleRate * seconds);
        float[] buf = new float[n];
        float stepSec = seconds / melody.Length;

        // Soft Gong Ageng drone + gentle Pelog Saron/Gender pulses
        for (int k = 0; k < melody.Length; k++)
        {
            int start = (int)(k * stepSec * SampleRate);
            int len = Math.Min(n - start, (int)(SampleRate * 1.8f));
            float fr = pelog[melody[k]];
            bool gongBeat = k % 8 == 0;
            for (int j = 0; j < len; j++)
            {
                float t = j / (float)SampleRate;
                float env = MathF.Min(1f, t * 80f) * MathF.Exp(-t * 3.1f);
                float note = (MathF.Sin(2f * MathF.PI * fr * t) * 0.72f + MathF.Sin(2f * MathF.PI * fr * 2.75f * t) * 0.18f * MathF.Exp(-t * 7f)) * env * 0.18f;
                if (gongBeat)
                {
                    float gEnv = MathF.Min(1f, t * 18f) * MathF.Exp(-t * 1.2f);
                    note += MathF.Sin(2f * MathF.PI * 146.83f * t) * gEnv * 0.20f;
                }
                buf[start + j] += note;
            }
        }
        return new AudioClip(buf, 1, SampleRate, "PelogAmbient");
    }

    public void Dispose()
    {
        try
        {
            _output?.Stop();
            _output?.Dispose();
        }
        catch { }
    }
}

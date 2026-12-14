using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Весь звук игры синтезируется в рантайме: у команды нет аудио-ассетов, а процедурный
/// саундтрек не тянет за собой лицензии и мегабайты. Один AudioDirector на сцену.
/// </summary>
public class AudioDirector : MonoBehaviour
{
    public static AudioDirector Instance { get; private set; }

    const int Rate = 22050;

    AudioSource _music;
    AudioSource _ambience;
    AudioSource[] _sfxSources;
    AudioClip[] _sfx;
    AudioClip _exploreMusic;
    AudioClip _bossMusic;
    AudioClip _ambienceClip;
    int _sfxCursor;

    public float MusicVolume => SettingsStore.MusicVolume * 0.55f;
    public float SfxVolume => SettingsStore.SfxVolume;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        BuildSources();
        BuildClips();
        ApplyVolumes();
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    void BuildSources()
    {
        _music = CreateSource("Music", true);
        _ambience = CreateSource("Ambience", true);

        _sfxSources = new AudioSource[10];
        for (int i = 0; i < _sfxSources.Length; i++)
            _sfxSources[i] = CreateSource("Sfx" + i, false);
    }

    AudioSource CreateSource(string sourceName, bool loop)
    {
        GameObject go = new GameObject(sourceName);
        go.transform.SetParent(transform, false);
        AudioSource source = go.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = loop;
        source.spatialBlend = 0f;
        source.volume = 1f;
        return source;
    }

    void BuildClips()
    {
        _exploreMusic = BuildExploreMusic();
        _bossMusic = BuildBossMusic();
        _ambienceClip = BuildAmbience();

        _sfx = new AudioClip[Enum.GetValues(typeof(Sfx)).Length];
        foreach(Sfx id in Enum.GetValues(typeof(Sfx))) _sfx[(int)id]=SpiritSoundBank.Build(id);

        _sfx[(int)Sfx.Hurt] = Synth("sfx_hurt", 0.3f, (t, i) => (Saw(300f - t * 700f, t) * 0.35f + Noise(i) * 0.12f) * Env(t, 0.3f, 0.005f, 0.25f));
        _sfx[(int)Sfx.Die] = Synth("sfx_die", 0.9f, (t, i) => (Saw(420f - t * 380f, t) * 0.3f + Sine(70f, t) * 0.35f) * Env(t, 0.9f, 0.01f, 0.8f));
        _sfx[(int)Sfx.Slash] = Synth("sfx_slash", 0.14f, (t, i) => Noise(i) * Mathf.Exp(-t * 34f) * 0.55f + Sine(900f - t * 2500f, t) * 0.1f);
        _sfx[(int)Sfx.Hit] = Synth("sfx_hit", 0.09f, (t, i) => (Square(180f - t * 700f, t) * 0.3f + Noise(i) * 0.35f) * Mathf.Exp(-t * 40f));
        _sfx[(int)Sfx.Bash] = Synth("sfx_bash", 0.38f, (t, i) => Noise(i) * Mathf.Exp(-t * 10f) * 0.35f + Bell(880f, t) * 0.25f + Bell(1320f, t) * 0.15f);
        _sfx[(int)Sfx.Pickup] = Synth("sfx_pickup", 0.34f, (t, i) => (Bell(1046f, t) + Bell(1568f, t) * 0.6f) * Env(t, 0.34f, 0.005f, 0.3f) * 0.5f);
        _sfx[(int)Sfx.Checkpoint] = Synth("sfx_checkpoint", 1.1f, (t, i) => (Bell(523f, t) + Bell(659f, t) * 0.7f + Bell(784f, t) * 0.5f) * 0.35f * Env(t, 1.1f, 0.02f, 1f));
        _sfx[(int)Sfx.Heal] = Synth("sfx_heal", 0.6f, (t, i) => (Bell(660f + t * 400f, t) + Bell(990f + t * 400f, t) * 0.5f) * 0.4f * Env(t, 0.6f, 0.02f, 0.55f));
        _sfx[(int)Sfx.Shrine] = Synth("sfx_shrine", 1.4f, (t, i) =>
        {
            float a = Bell(392f, t, 3f);
            float b = Bell(523f, t - 0.15f, 3f);
            float c = Bell(784f, t - 0.3f, 3f);
            return (a + b + c) * 0.28f;
        });
        _sfx[(int)Sfx.Unlock] = Synth("sfx_unlock", 1.2f, (t, i) => (Bell(523f, t) + Bell(784f, t - 0.12f) + Bell(1046f, t - 0.24f)) * 0.3f);
        _sfx[(int)Sfx.BossRoar] = Synth("sfx_roar", 1.4f, (t, i) =>
        {
            float f = 70f - t * 20f;
            return (Saw(f, t) * 0.3f + Saw(f * 1.5f, t) * 0.2f + Noise(i) * 0.12f) * Env(t, 1.4f, 0.05f, 1.3f);
        });
        _sfx[(int)Sfx.BossSlam] = Synth("sfx_slam", 0.7f, (t, i) => (Sine(70f - t * 40f, t) * 0.6f + Noise(i) * 0.25f) * Mathf.Exp(-t * 6f));
        _sfx[(int)Sfx.Victory] = Synth("sfx_victory", 2.2f, (t, i) =>
        {
            float s = Bell(523f, t) + Bell(659f, t - 0.18f) + Bell(784f, t - 0.36f) + Bell(1046f, t - 0.54f);
            return s * 0.24f;
        });
        _sfx[(int)Sfx.MenuClick] = Synth("sfx_click", 0.08f, (t, i) => Sine(720f - t * 2000f, t) * Mathf.Exp(-t * 50f) * 0.35f);
        _sfx[(int)Sfx.MenuHover] = Synth("sfx_hover", 0.05f, (t, i) => Sine(980f, t) * Mathf.Exp(-t * 90f) * 0.18f);
    }

    // ------------------------------------------------------------------ воспроизведение

    public void ApplyVolumes()
    {
        if (_music != null)
            _music.volume = MusicVolume * 0.8f;
        if (_ambience != null)
            _ambience.volume = SettingsStore.MusicVolume * 0.35f;
        foreach (AudioSource source in _sfxSources)
            if (source != null)
                source.volume = 1f;
    }

    public void PlayExploreMusic(float fade = 1.2f)
    {
        CrossfadeTo(_exploreMusic, fade);
    }

    public void PlayBossMusic(float fade = 0.6f)
    {
        CrossfadeTo(_bossMusic, fade);
    }

    void CrossfadeTo(AudioClip clip, float fade)
    {
        if (_music == null || clip == null)
            return;

        if (_music.clip == clip && _music.isPlaying)
            return;

        StopAllCoroutines();
        StartCoroutine(CrossfadeRoutine(clip, fade));
    }

    System.Collections.IEnumerator CrossfadeRoutine(AudioClip clip, float fade)
    {
        float startVolume = _music.volume;
        float targetVolume = MusicVolume * 0.8f;

        if (_music.isPlaying)
        {
            float t = 0f;
            while (t < fade * 0.5f)
            {
                t += Time.unscaledDeltaTime;
                _music.volume = Mathf.Lerp(startVolume, 0f, t / (fade * 0.5f));
                yield return null;
            }
        }

        _music.clip = clip;
        _music.volume = 0f;
        _music.Play();

        float t2 = 0f;
        while (t2 < fade * 0.5f)
        {
            t2 += Time.unscaledDeltaTime;
            _music.volume = Mathf.Lerp(0f, targetVolume, t2 / (fade * 0.5f));
            yield return null;
        }

        _music.volume = targetVolume;
    }

    public void StartAmbience()
    {
        if (_ambience == null || _ambienceClip == null || _ambience.isPlaying)
            return;
        _ambience.clip = _ambienceClip;
        _ambience.volume = SettingsStore.MusicVolume * 0.35f;
        _ambience.Play();
    }

    internal AudioClip GetSfxClip(Sfx id)
    {
        int index=(int)id;
        return _sfx!=null&&index>=0&&index<_sfx.Length?_sfx[index]:null;
    }

    public void PlaySfx(Sfx id, float volume = 1f, float pitchJitter = 0.06f)
    {
        if (_sfx == null || _sfxSources == null)
            return;

        int index = (int)id;
        if (index < 0 || index >= _sfx.Length || _sfx[index] == null)
            return;

        PlayClip(_sfx[index], volume, 1f + UnityEngine.Random.Range(-pitchJitter, pitchJitter));
    }

    // Footsteps must not perturb Unity's gameplay RNG.
    internal void PlayMotionSfx(Sfx id,float volume,float pitch)
    {
        if(_sfxSources==null||SfxVolume<=0f)return;
        var clip=GetSfxClip(id);
        if(clip)PlayClip(clip,volume,pitch);
    }

    void PlayClip(AudioClip clip,float volume,float pitch)
    {
        AudioSource source = _sfxSources[_sfxCursor];
        _sfxCursor = (_sfxCursor + 1) % _sfxSources.Length;
        source.pitch = pitch;
        source.PlayOneShot(clip, Mathf.Clamp01(volume) * SfxVolume);
    }

    public void PlaySfxAt(Sfx id, Vector3 worldPosition, float volume = 1f)
    {
        // позиционные эффекты не критичны: игра 2D, панорама не нужна
        PlaySfx(id, volume);
    }

    // ------------------------------------------------------------------ синтез

    delegate float SampleFunc(float t, int index);

    static AudioClip Synth(string clipName, float duration, SampleFunc func)
    {
        int samples = Mathf.Max(1, Mathf.RoundToInt(duration * Rate));
        float[] data = new float[samples];
        for (int i = 0; i < samples; i++)
        {
            float t = (float)i / Rate;
            data[i] = Mathf.Clamp(func(t, i), -1f, 1f);
        }
        AudioClip clip = AudioClip.Create(clipName, samples, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    static float Env(float t, float duration, float attack, float release)
    {
        if (t < 0f || t > duration)
            return 0f;
        if (t < attack)
            return t / attack;
        float remain = duration - t;
        if (remain < release)
            return Mathf.Clamp01(remain / release);
        return 1f;
    }

    static float Sine(float freq, float t) => Mathf.Sin(2f * Mathf.PI * freq * t);

    static float Saw(float freq, float t)
    {
        float phase = freq * t;
        return 2f * (phase - Mathf.Floor(phase + 0.5f));
    }

    static float Square(float freq, float t)
    {
        return Mathf.Sign(Sine(freq, t)) * 0.7f;
    }

    static float Bell(float freq, float t, float decay = 6f)
    {
        if (t < 0f)
            return 0f;
        return (Sine(freq, t) + Sine(freq * 2.01f, t) * 0.35f + Sine(freq * 3.03f, t) * 0.15f)
               * Mathf.Exp(-t * decay);
    }

    static float Sweep(float t, float duration, float from, float to, float amp)
    {
        float f = Mathf.Lerp(from, to, Mathf.Clamp01(t / duration));
        return Sine(f, t) * amp;
    }

    static float Noise(int seed)
    {
        // детерминированный «белый шум» без Random, чтобы клип был одинаковым
        uint x = (uint)(seed * 1664525 + 1013904223);
        x ^= x >> 16;
        x *= 0x7feb352d;
        x ^= x >> 15;
        return ((x & 0xffff) / 32768f) - 1f;
    }

    static AudioClip BuildExploreMusic()
    {
        const float duration = 32f;
        int samples = Mathf.RoundToInt(duration * Rate);
        float[] data = new float[samples];

        // Am — F — C — G, по 8 секунд
        float[][] chords =
        {
            new[] { 110.00f, 130.81f, 164.81f, 220.00f },
            new[] { 87.31f, 110.00f, 130.81f, 174.61f },
            new[] { 130.81f, 164.81f, 196.00f, 261.63f },
            new[] { 98.00f, 123.47f, 146.83f, 196.00f }
        };

        float[] melody = { 440.00f, 523.25f, 587.33f, 659.25f, 783.99f, 880.00f };

        for (int i = 0; i < samples; i++)
        {
            float t = (float)i / Rate;
            int chordIndex = Mathf.Min(3, (int)(t / 8f));
            float chordT = t % 8f;

            float pad = 0f;
            float[] chord = chords[chordIndex];
            for (int n = 0; n < chord.Length; n++)
            {
                float f = chord[n];
                float detune = 1f + (n - 1.5f) * 0.0015f;
                pad += Mathf.Sin(2f * Mathf.PI * f * detune * t) * 0.16f;
                pad += Mathf.Sin(2f * Mathf.PI * f * 2f * t) * 0.04f;
            }

            // мягкая атака и затухание внутри аккорда
            float swell = Mathf.Sin(Mathf.PI * Mathf.Clamp01(chordT / 8f));
            pad *= 0.22f + 0.78f * swell;

            // бас — редкие длинные ноты
            float root = chord[0] * 0.5f;
            float bass = Mathf.Sin(2f * Mathf.PI * root * t) * 0.12f;

            // колокольчики: пентатоника, случайные редкие ноты
            float bell = 0f;
            for (int step = 0; step < 4; step++)
            {
                float noteStart = step * 2f + (chordIndex % 2) * 0.5f;
                float local = chordT - noteStart;
                if (local >= 0f && local < 2.2f)
                {
                    int noteIndex = (chordIndex * 3 + step * 2) % melody.Length;
                    bell += Bell(melody[noteIndex], local, 2.2f) * 0.09f;
                }
            }

            // ветер
            float wind = Mathf.PerlinNoise(t * 0.07f, 0.37f) * 0.035f - 0.017f;

            data[i] = (pad + bass + bell + wind);
        }

        Normalize(data, 0.62f);
        AudioClip clip = AudioClip.Create("music_explore", samples, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    static AudioClip BuildBossMusic()
    {
        const float duration = 24f;
        int samples = Mathf.RoundToInt(duration * Rate);
        float[] data = new float[samples];
        float[] melody = { 220f, 261.63f, 311.13f, 349.23f, 415.30f };

        for (int i = 0; i < samples; i++)
        {
            float t = (float)i / Rate;
            int beat = (int)(t * 2f);          // 120 BPM, полудоли
            float beatT = t * 2f - beat;

            float drone = Mathf.Sin(2f * Mathf.PI * 55f * t) * 0.16f
                          + Mathf.Sin(2f * Mathf.PI * 82.5f * t) * 0.08f;

            float pulse = Mathf.Exp(-beatT * 8f) * (Sine(70f, t) * 0.4f + Noise(i) * 0.12f);

            float stringStab = 0f;
            if (beat % 4 == 0)
            {
                float f = melody[(beat / 4) % melody.Length];
                stringStab = (Saw(f, t) * 0.1f + Saw(f * 1.5f, t) * 0.05f) * Mathf.Exp(-beatT * 2.2f);
            }

            float hat = (beat % 2 == 1) ? Noise(i) * Mathf.Exp(-beatT * 40f) * 0.06f : 0f;

            data[i] = drone + pulse + stringStab + hat;
        }

        Normalize(data, 0.7f);
        AudioClip clip = AudioClip.Create("music_boss", samples, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    static AudioClip BuildAmbience()
    {
        const float duration = 20f;
        int samples = Mathf.RoundToInt(duration * Rate);
        float[] data = new float[samples];

        for (int i = 0; i < samples; i++)
        {
            float t = (float)i / Rate;
            float wind = Mathf.PerlinNoise(t * 0.12f, 0.7f) * 0.12f
                         + Mathf.PerlinNoise(t * 0.5f, 1.7f) * 0.04f;

            // редкие птичьи трели
            float bird = 0f;
            float cycle = t % 6.5f;
            if (cycle < 0.35f)
            {
                float f = 1800f + Mathf.Sin(cycle * 40f) * 600f;
                bird = Sine(f, t) * Mathf.Sin(cycle / 0.35f * Mathf.PI) * 0.05f;
            }

            data[i] = (wind - 0.06f) + bird;
        }

        Normalize(data, 0.5f);
        AudioClip clip = AudioClip.Create("ambience_forest", samples, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    static void Normalize(float[] data, float peak)
    {
        float max = 0.0001f;
        for (int i = 0; i < data.Length; i++)
            max = Mathf.Max(max, Mathf.Abs(data[i]));

        float k = peak / max;
        for (int i = 0; i < data.Length; i++)
            data[i] *= k;

        // плавный фейд по краям, чтобы петля не щёлкала
        int fade = Mathf.Min(data.Length / 20, Rate / 2);
        for (int i = 0; i < fade; i++)
        {
            float a = (float)i / fade;
            data[i] *= a;
            data[data.Length - 1 - i] *= a;
        }
    }
}

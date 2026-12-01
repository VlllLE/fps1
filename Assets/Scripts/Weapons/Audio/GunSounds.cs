using System.Collections.Generic;
using UnityEngine;

/// <summary>The sound family a weapon's shot belongs to.</summary>
public enum GunSoundClass
{
    None = 0,
    Pistol,
    Smg,
    Rifle,
    Lmg,
    Shotgun,
    Dmr,
    Sniper
}

/// <summary>
/// Shot sounds for every firearm, generated procedurally (no audio assets): one family per weapon class and a separate
/// muffled suppressed family. The player's own shots play flat on the weapon's source; everyone else's (bots) play from a pool of
/// 3D sources that fall off with distance, and a suppressed shot carries far less far than an unsuppressed one.
/// </summary>
public static class GunSounds
{
    public const string VolumeKey = "GunSoundVolume";
    public const float DefaultVolume = 0.8f;
    public const int VariantsPerFamily = 3;
    public const float SuppressedGain = 0.7f;

    private const int SampleRate = 32000;
    private const int PoolSize = 24;

    private struct Family
    {
        public float duration;
        public float thumpFrom;
        public float thumpTo;
        public float thumpDecay;
        public float thumpLevel;
        public float crackLevel;
        public float crackDecay;
        public float crackBrightness;
        public float tailLevel;
        public float tailDecay;
        public float tailDarkness;
        public float minDistance;
        public float maxDistance;
    }

    /// <summary>What the latest shot looked like, for tests and debugging.</summary>
    public struct ShotRecord
    {
        public GunSoundClass soundClass;
        public bool suppressed;
        public bool spatial;
        public float volume;
        public Vector3 position;
        public AudioClip clip;
    }

    /// <summary>What the latest bolt sound looked like, for tests.</summary>
    public struct BoltRecord
    {
        public BoltStage stage;
        public bool spatial;
        public float volume;
        public float delay;
        public Vector3 position;
        public AudioClip clip;
    }

    public const float BoltVolume = 0.6f;
    private const float BoltMinDistance = 3f;
    private const float BoltMaxDistance = 45f;
    private static readonly AudioClip[] BoltClips = new AudioClip[3];

    private static readonly Dictionary<long, AudioClip> Clips = new Dictionary<long, AudioClip>();
    private static readonly List<AudioSource> Pool = new List<AudioSource>();
    private static GameObject poolRoot;
    private static int poolCursor;
    private static float masterVolume = -1f;
    private static readonly System.Random VariantRng = new System.Random(417);

    public static int ShotCount { get; private set; }

    /// <summary>Bolt-handle sounds played so far.</summary>
    public static int BoltCount { get; private set; }

    public static BoltRecord LastBolt { get; private set; }

    public static ShotRecord LastShot { get; private set; }

    /// <summary>The pooled 3D source the latest <see cref="PlayAt"/> used.</summary>
    public static AudioSource LastSource { get; private set; }

    /// <summary>Player setting, 0 to 1, saved in <see cref="PlayerPrefs"/>.</summary>
    public static float MasterVolume
    {
        get
        {
            if (masterVolume < 0f)
                masterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey, DefaultVolume));
            return masterVolume;
        }
        set
        {
            masterVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(VolumeKey, masterVolume);
        }
    }

    /// <summary>Re-reads the saved volume (tests that wipe the preference call this).</summary>
    public static void ReloadVolume()
    {
        masterVolume = -1f;
    }

    public static GunSoundClass ClassOf(WeaponConfig config)
    {
        if (config == null)
            return GunSoundClass.None;

        WeaponConfig source = config.BaseConfig;
        switch (source.weaponType)
        {
            case WeaponType.Pistol:
                return GunSoundClass.Pistol;
            case WeaponType.SMG:
                return GunSoundClass.Smg;
            case WeaponType.AssaultRifle:
                return GunSoundClass.Rifle;
            case WeaponType.LMG:
                return GunSoundClass.Lmg;
            case WeaponType.Shotgun:
                return GunSoundClass.Shotgun;
            case WeaponType.Sniper:
                return source.fireRate <= 90f ? GunSoundClass.Sniper : GunSoundClass.Dmr;
            default:
                return GunSoundClass.None;
        }
    }

    public static bool IsSuppressed(WeaponConfig config)
    {
        return config != null && WeaponAttachments.IsSuppressed(config);
    }

    /// <summary>Linear volume of a shot of <paramref name="config"/>, including the player volume setting.</summary>
    public static float Volume(WeaponConfig config)
    {
        if (config == null)
            return 0f;

        float volume = config.BaseConfig.fireSoundVolume * MasterVolume;
        if (IsSuppressed(config))
            volume *= SuppressedGain;
        volume *= WeaponAttachments.MuzzleVolume(config);
        return volume;
    }

    /// <summary>Distance at which the shot is at full volume and where it can no longer be heard.</summary>
    public static void Range(WeaponConfig config, out float minDistance, out float maxDistance)
    {
        Family family = FamilyOf(ClassOf(config));
        minDistance = family.minDistance;
        maxDistance = family.maxDistance;
        if (IsSuppressed(config))
        {
            minDistance = Mathf.Max(1.5f, minDistance * 0.25f);
            maxDistance *= 0.28f;
        }

        maxDistance *= WeaponAttachments.MuzzleSoundRange(config);
        if (WeaponAttachments.Has(config, WeaponAttachment.MuzzleBrake))
            minDistance *= WeaponAttachments.MuzzleBrakeNearRadius;
    }

    /// <summary>Plays the player's own shot on <paramref name="source"/> (flat, no distance).</summary>
    public static void PlayLocal(AudioSource source, WeaponConfig config)
    {
        GunSoundClass soundClass = ClassOf(config);
        if (soundClass == GunSoundClass.None || source == null)
            return;

        bool suppressed = IsSuppressed(config);
        AudioClip clip = ChooseClip(config, soundClass, suppressed);
        float volume = Volume(config);
        Record(soundClass, suppressed, false, volume, source.transform.position, clip);
        if (volume > 0.001f)
            source.PlayOneShot(clip, volume);
    }

    /// <summary>Plays a shot from <paramref name="position"/> as a 3D sound that fades with distance.</summary>
    public static void PlayAt(Vector3 position, WeaponConfig config, float volumeScale = 1f)
    {
        GunSoundClass soundClass = ClassOf(config);
        if (soundClass == GunSoundClass.None)
            return;

        bool suppressed = IsSuppressed(config);
        AudioClip clip = ChooseClip(config, soundClass, suppressed);
        float volume = Volume(config) * volumeScale;
        Record(soundClass, suppressed, true, volume, position, clip);
        if (volume <= 0.001f)
            return;

        Range(config, out float minDistance, out float maxDistance);
        AudioSource source = NextSource();
        source.transform.position = position;
        source.minDistance = minDistance;
        source.maxDistance = maxDistance;
        source.SetCustomCurve(AudioSourceCurveType.CustomRolloff, RolloffCurve(minDistance, maxDistance));
        source.volume = Mathf.Clamp01(volume);
        source.pitch = 1f;
        source.clip = clip;

        AudioLowPassFilter filter = source.GetComponent<AudioLowPassFilter>();
        if (filter != null)
        {
            float distance = DistanceToListener(position);
            filter.cutoffFrequency = Mathf.Lerp(22000f, 2200f, Mathf.Clamp01(distance / maxDistance));
        }

        source.Play();
        LastSource = source;
    }

    /// <summary>Plays one beat of working a bolt on the player's own gun (flat). The suppressor does not silence the bolt.</summary>
    public static void PlayBoltLocal(AudioSource source, BoltStage stage)
    {
        if (source == null)
            return;

        AudioClip clip = GetBoltClip(stage);
        float volume = BoltVolume * MasterVolume;
        RecordBolt(stage, false, volume, 0f, source.transform.position, clip);
        if (volume > 0.001f)
            source.PlayOneShot(clip, volume);
    }

    /// <summary>Plays one beat of someone else's bolt as a quiet 3D sound, <paramref name="delay"/> seconds from now.</summary>
    public static void PlayBoltAt(Vector3 position, BoltStage stage, float delay = 0f)
    {
        AudioClip clip = GetBoltClip(stage);
        float volume = BoltVolume * MasterVolume;
        RecordBolt(stage, true, volume, delay, position, clip);
        if (volume <= 0.001f)
            return;

        AudioSource source = NextSource();
        source.transform.position = position;
        source.minDistance = BoltMinDistance;
        source.maxDistance = BoltMaxDistance;
        source.SetCustomCurve(AudioSourceCurveType.CustomRolloff, RolloffCurve(BoltMinDistance, BoltMaxDistance));
        source.volume = Mathf.Clamp01(volume);
        source.pitch = 1f;
        source.clip = clip;
        AudioLowPassFilter filter = source.GetComponent<AudioLowPassFilter>();
        if (filter != null)
            filter.cutoffFrequency = Mathf.Lerp(22000f, 2500f, Mathf.Clamp01(DistanceToListener(position) / BoltMaxDistance));

        if (delay > 0.001f)
            source.PlayScheduled(AudioSettings.dspTime + delay);
        else
            source.Play();
        LastSource = source;
    }

    public static AudioClip GetBoltClip(BoltStage stage)
    {
        int index = (int)stage;
        if (BoltClips[index] != null)
            return BoltClips[index];

        BoltClips[index] = SynthesizeBolt(stage);
        return BoltClips[index];
    }

    private static void RecordBolt(BoltStage stage, bool spatial, float volume, float delay, Vector3 position, AudioClip clip)
    {
        BoltCount++;
        LastBolt = new BoltRecord { stage = stage, spatial = spatial, volume = volume, delay = delay, position = position, clip = clip };
    }

    private static AudioClip SynthesizeBolt(BoltStage stage)
    {
        float duration = stage == BoltStage.Close ? 0.2f : 0.14f;
        int samples = Mathf.RoundToInt(SampleRate * duration);
        var data = new float[samples];
        uint seed = 9173u + (uint)stage * 7919u;
        float lowPass = 0f;

        for (int i = 0; i < samples; i++)
        {
            float time = i / (float)SampleRate;
            seed = seed * 1664525u + 1013904223u;
            float noise = ((seed & 0xffff) / 32768f) - 1f;
            lowPass += 0.35f * (noise - lowPass);

            float sample;
            switch (stage)
            {
                case BoltStage.Open:
                    sample = Click(time, 0f, 3600f, 90f) * 0.8f + Click(time, 0.012f, 2300f, 110f) * 0.5f + (noise - lowPass) * Mathf.Exp(-260f * time) * 0.4f;
                    break;
                case BoltStage.Back:
                    sample = Click(time, 0f, 1500f, 55f) * 0.9f + Click(time, 0f, 210f, 40f) * 0.7f + Click(time, 0.03f, 3000f, 120f) * 0.25f + (noise - lowPass) * Mathf.Exp(-180f * time) * 0.35f;
                    break;
                default:
                    sample = Click(time, 0f, 150f, 36f) * 0.9f + Click(time, 0f, 1900f, 70f) * 0.55f + Click(time, 0.07f, 3300f, 130f) * 0.7f + Click(time, 0.07f, 1100f, 90f) * 0.4f + (noise - lowPass) * Mathf.Exp(-200f * time) * 0.3f;
                    break;
            }

            float fadeOut = Mathf.Clamp01((1f - i / (float)samples) * 10f);
            data[i] = Mathf.Clamp((float)System.Math.Tanh(sample * 1.2f) * fadeOut, -1f, 1f);
        }

        AudioClip clip = AudioClip.Create("Bolt_" + stage, samples, 1, SampleRate, false);
        clip.SetData(data, 0);
        clip.hideFlags = HideFlags.HideAndDontSave;
        return clip;
    }

    private static float Click(float time, float start, float frequency, float decay)
    {
        float local = time - start;
        if (local < 0f)
            return 0f;
        return Mathf.Sin(2f * Mathf.PI * frequency * local) * Mathf.Exp(-decay * local);
    }

    /// <summary>Volume (0 to 1, before the player's setting) of a shot heard from <paramref name="distance"/> metres.</summary>
    public static float Falloff(float distance, float minDistance, float maxDistance)
    {
        if (distance >= maxDistance)
            return 0f;
        if (distance <= minDistance)
            return 1f;
        float inverse = minDistance / distance;
        float fade = 1f - (distance - minDistance) / (maxDistance - minDistance);
        return inverse * Mathf.Clamp01(fade * 1.6f);
    }

    public static AudioClip GetClip(GunSoundClass soundClass, bool suppressed, int variant)
    {
        if (soundClass == GunSoundClass.None)
            return null;

        variant = Mathf.Abs(variant) % VariantsPerFamily;
        long key = ((long)soundClass << 8) | (suppressed ? 0x80L : 0L) | (long)variant;
        if (Clips.TryGetValue(key, out AudioClip clip) && clip != null)
            return clip;

        clip = Synthesize(soundClass, suppressed, variant);
        Clips[key] = clip;
        return clip;
    }

    public static void ClearCache()
    {
        foreach (KeyValuePair<long, AudioClip> pair in Clips)
        {
            if (pair.Value != null)
                DestroyObject(pair.Value);
        }

        Clips.Clear();
        for (int i = 0; i < BoltClips.Length; i++)
        {
            if (BoltClips[i] != null)
                DestroyObject(BoltClips[i]);
            BoltClips[i] = null;
        }

        foreach (AudioSource source in Pool)
        {
            if (source != null)
                DestroyObject(source.gameObject);
        }

        Pool.Clear();
        poolRoot = null;
        poolCursor = 0;
        ShotCount = 0;
        BoltCount = 0;
        LastBolt = default;
        LastShot = default;
        LastSource = null;
    }

    private static void DestroyObject(Object target)
    {
        if (Application.isPlaying)
            Object.Destroy(target);
        else
            Object.DestroyImmediate(target);
    }

    private static AudioClip ChooseClip(WeaponConfig config, GunSoundClass soundClass, bool suppressed)
    {
        if (!suppressed && config.fireSound != null)
            return config.fireSound;
        return GetClip(soundClass, suppressed, VariantRng.Next(VariantsPerFamily));
    }

    private static void Record(GunSoundClass soundClass, bool suppressed, bool spatial, float volume, Vector3 position, AudioClip clip)
    {
        ShotCount++;
        LastShot = new ShotRecord
        {
            soundClass = soundClass,
            suppressed = suppressed,
            spatial = spatial,
            volume = volume,
            position = position,
            clip = clip
        };
    }

    private static float DistanceToListener(Vector3 position)
    {
        Camera camera = Camera.main;
        return camera != null ? Vector3.Distance(camera.transform.position, position) : 0f;
    }

    private static AnimationCurve RolloffCurve(float minDistance, float maxDistance)
    {
        var keys = new List<Keyframe>();
        const int steps = 12;
        for (int i = 0; i <= steps; i++)
        {
            float t = i / (float)steps;
            float distance = Mathf.Lerp(0f, maxDistance, t);
            keys.Add(new Keyframe(t, Falloff(distance, minDistance, maxDistance)));
        }

        var curve = new AnimationCurve(keys.ToArray());
        for (int i = 0; i < curve.length; i++)
            curve.SmoothTangents(i, 0f);
        return curve;
    }

    private static AudioSource NextSource()
    {
        if (poolRoot == null)
        {
            Pool.Clear();
            poolRoot = new GameObject("GunSoundPool");
            poolRoot.hideFlags = HideFlags.HideAndDontSave;
            if (Application.isPlaying)
                Object.DontDestroyOnLoad(poolRoot);
        }

        if (Pool.Count < PoolSize)
        {
            var go = new GameObject("GunSound" + Pool.Count);
            go.hideFlags = HideFlags.HideAndDontSave;
            go.transform.SetParent(poolRoot.transform, false);
            AudioSource created = go.AddComponent<AudioSource>();
            created.playOnAwake = false;
            created.spatialBlend = 1f;
            created.rolloffMode = AudioRolloffMode.Custom;
            created.dopplerLevel = 0f;
            created.spread = 20f;
            go.AddComponent<AudioLowPassFilter>();
            Pool.Add(created);
            return created;
        }

        for (int i = 0; i < Pool.Count; i++)
        {
            int index = (poolCursor + i) % Pool.Count;
            if (Pool[index] != null && !Pool[index].isPlaying)
            {
                poolCursor = index + 1;
                return Pool[index];
            }
        }

        poolCursor = (poolCursor + 1) % Pool.Count;
        return Pool[poolCursor];
    }

    private static Family FamilyOf(GunSoundClass soundClass)
    {
        switch (soundClass)
        {
            case GunSoundClass.Pistol:
                return new Family { duration = 0.24f, thumpFrom = 210f, thumpTo = 95f, thumpDecay = 38f, thumpLevel = 0.45f, crackLevel = 0.85f, crackDecay = 70f, crackBrightness = 0.82f, tailLevel = 0.1f, tailDecay = 14f, tailDarkness = 0.35f, minDistance = 6f, maxDistance = 110f };
            case GunSoundClass.Smg:
                return new Family { duration = 0.22f, thumpFrom = 170f, thumpTo = 80f, thumpDecay = 34f, thumpLevel = 0.5f, crackLevel = 0.8f, crackDecay = 62f, crackBrightness = 0.7f, tailLevel = 0.09f, tailDecay = 16f, tailDarkness = 0.3f, minDistance = 6f, maxDistance = 120f };
            case GunSoundClass.Rifle:
                return new Family { duration = 0.34f, thumpFrom = 130f, thumpTo = 52f, thumpDecay = 22f, thumpLevel = 0.7f, crackLevel = 0.95f, crackDecay = 48f, crackBrightness = 0.6f, tailLevel = 0.2f, tailDecay = 9f, tailDarkness = 0.45f, minDistance = 8f, maxDistance = 170f };
            case GunSoundClass.Lmg:
                return new Family { duration = 0.38f, thumpFrom = 105f, thumpTo = 42f, thumpDecay = 19f, thumpLevel = 0.85f, crackLevel = 0.85f, crackDecay = 40f, crackBrightness = 0.46f, tailLevel = 0.24f, tailDecay = 8f, tailDarkness = 0.55f, minDistance = 9f, maxDistance = 190f };
            case GunSoundClass.Shotgun:
                return new Family { duration = 0.55f, thumpFrom = 95f, thumpTo = 34f, thumpDecay = 13f, thumpLevel = 1f, crackLevel = 0.75f, crackDecay = 24f, crackBrightness = 0.38f, tailLevel = 0.32f, tailDecay = 6f, tailDarkness = 0.6f, minDistance = 10f, maxDistance = 150f };
            case GunSoundClass.Dmr:
                return new Family { duration = 0.5f, thumpFrom = 120f, thumpTo = 46f, thumpDecay = 15f, thumpLevel = 0.8f, crackLevel = 1f, crackDecay = 36f, crackBrightness = 0.88f, tailLevel = 0.3f, tailDecay = 5.5f, tailDarkness = 0.5f, minDistance = 10f, maxDistance = 230f };
            case GunSoundClass.Sniper:
                return new Family { duration = 0.95f, thumpFrom = 85f, thumpTo = 28f, thumpDecay = 8f, thumpLevel = 1f, crackLevel = 1f, crackDecay = 30f, crackBrightness = 0.92f, tailLevel = 0.42f, tailDecay = 3.4f, tailDarkness = 0.62f, minDistance = 14f, maxDistance = 280f };
            default:
                return new Family { duration = 0.2f, thumpFrom = 120f, thumpTo = 60f, thumpDecay = 20f, thumpLevel = 0.5f, crackLevel = 0.5f, crackDecay = 50f, crackBrightness = 0.5f, tailLevel = 0.1f, tailDecay = 10f, tailDarkness = 0.5f, minDistance = 6f, maxDistance = 100f };
        }
    }

    private static AudioClip Synthesize(GunSoundClass soundClass, bool suppressed, int variant)
    {
        Family family = FamilyOf(soundClass);
        float duration = suppressed ? Mathf.Min(family.duration, 0.16f + family.duration * 0.35f) : family.duration;
        int samples = Mathf.Max(1, Mathf.RoundToInt(SampleRate * duration));
        var data = new float[samples];

        uint seed = (uint)(((int)soundClass * 7919) ^ (variant * 104729) ^ (suppressed ? 0x5bd1 : 0x2f6b)) | 1u;
        float phase = 0f;
        float crackLow = 0f;
        float tailLow = 0f;
        float variantPitch = 1f + (variant - 1) * 0.045f;
        float crackAlpha = suppressed ? 0.12f : Mathf.Lerp(0.18f, 0.95f, family.crackBrightness);
        float tailAlpha = Mathf.Lerp(0.5f, 0.08f, family.tailDarkness);

        for (int i = 0; i < samples; i++)
        {
            float time = i / (float)SampleRate;
            float u = i / (float)samples;

            seed = seed * 1664525u + 1013904223u;
            float noise = ((seed & 0xffff) / 32768f) - 1f;

            float freq = Mathf.Lerp(family.thumpFrom, family.thumpTo, Mathf.Clamp01(time * 9f)) * variantPitch;
            phase += 2f * Mathf.PI * freq / SampleRate;
            float thump = Mathf.Sin(phase) * Mathf.Exp(-family.thumpDecay * time) * family.thumpLevel;

            crackLow += crackAlpha * (noise - crackLow);
            float crackSignal = suppressed ? crackLow : noise - crackLow * (1f - family.crackBrightness * 0.5f);
            float crack = crackSignal * Mathf.Exp(-family.crackDecay * time) * family.crackLevel;

            tailLow += tailAlpha * (noise - tailLow);
            float tail = tailLow * Mathf.Exp(-family.tailDecay * time) * family.tailLevel * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(time * 40f));

            float sample;
            if (suppressed)
            {
                float puff = crack * 0.55f + thump * 0.5f + tail * 0.25f;
                float click = i < 160 ? noise * (1f - i / 160f) * 0.12f : 0f;
                sample = puff + click;
            }
            else
            {
                sample = crack + thump + tail;
            }

            float fadeOut = Mathf.Clamp01((1f - u) * 12f);
            data[i] = Mathf.Clamp((float)System.Math.Tanh(sample * 1.35f) * fadeOut, -1f, 1f);
        }

        string name = "Shot_" + soundClass + (suppressed ? "_Suppressed_" : "_") + variant;
        AudioClip clip = AudioClip.Create(name, samples, 1, SampleRate, false);
        clip.SetData(data, 0);
        clip.hideFlags = HideFlags.HideAndDontSave;
        return clip;
    }
}

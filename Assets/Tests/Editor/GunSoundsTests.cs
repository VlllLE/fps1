using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

public class GunSoundsTests
{
    private readonly List<UnityEngine.Object> created = new List<UnityEngine.Object>();

    [SetUp]
    public void SetUp()
    {
        PlayerPrefs.DeleteKey(GunSounds.VolumeKey);
        GunSounds.ReloadVolume();
    }

    [TearDown]
    public void TearDown()
    {
        PlayerPrefs.DeleteKey(GunSounds.VolumeKey);
        GunSounds.ReloadVolume();
        WeaponAttachments.ClearCache();
        GunSounds.ClearCache();
        for (int i = created.Count - 1; i >= 0; i--)
        {
            if (created[i] != null)
                UnityEngine.Object.DestroyImmediate(created[i]);
        }

        created.Clear();
    }

    private WeaponConfig NewConfig(WeaponType type, float fireRate = 600f)
    {
        var config = ScriptableObject.CreateInstance<WeaponConfig>();
        config.name = type + "_" + fireRate;
        config.weaponType = type;
        config.fireRate = fireRate;
        config.magazineSize = 30;
        config.fireSoundVolume = 1f;
        config.damage = 30f;
        config.range = 100f;
        config.damageFalloff = AnimationCurve.Linear(0f, 1f, 100f, 0.5f);
        created.Add(config);
        return config;
    }

    private static readonly GunSoundClass[] Firearms =
    {
        GunSoundClass.Pistol, GunSoundClass.Smg, GunSoundClass.Rifle, GunSoundClass.Lmg,
        GunSoundClass.Shotgun, GunSoundClass.Dmr, GunSoundClass.Sniper
    };

    private static float[] Samples(AudioClip clip)
    {
        var data = new float[clip.samples * clip.channels];
        Assert.IsTrue(clip.GetData(data, 0));
        return data;
    }

    private static float Rms(float[] data)
    {
        double sum = 0;
        foreach (float sample in data)
            sum += sample * sample;
        return (float)Math.Sqrt(sum / Math.Max(1, data.Length));
    }

    private static float Peak(float[] data)
    {
        float peak = 0f;
        foreach (float sample in data)
            peak = Mathf.Max(peak, Mathf.Abs(sample));
        return peak;
    }

    private static float ZeroCrossRate(float[] data)
    {
        int crossings = 0;
        for (int i = 1; i < data.Length; i++)
        {
            if ((data[i - 1] < 0f) != (data[i] < 0f))
                crossings++;
        }

        return crossings / (float)data.Length;
    }

    // ------------------------------------------------------------ classes

    [Test]
    public void ClassOf_MapsEveryWeaponTypeToItsFamily()
    {
        Assert.AreEqual(GunSoundClass.Pistol, GunSounds.ClassOf(NewConfig(WeaponType.Pistol)));
        Assert.AreEqual(GunSoundClass.Smg, GunSounds.ClassOf(NewConfig(WeaponType.SMG)));
        Assert.AreEqual(GunSoundClass.Rifle, GunSounds.ClassOf(NewConfig(WeaponType.AssaultRifle)));
        Assert.AreEqual(GunSoundClass.Lmg, GunSounds.ClassOf(NewConfig(WeaponType.LMG)));
        Assert.AreEqual(GunSoundClass.Shotgun, GunSounds.ClassOf(NewConfig(WeaponType.Shotgun, 70f)));
    }

    [Test]
    public void ClassOf_SeparatesTheBoltSniperFromTheDmr()
    {
        Assert.AreEqual(GunSoundClass.Sniper, GunSounds.ClassOf(NewConfig(WeaponType.Sniper, 60f)));
        Assert.AreEqual(GunSoundClass.Dmr, GunSounds.ClassOf(NewConfig(WeaponType.Sniper, 180f)));
    }

    [Test]
    public void ClassOf_MeleeLauncherAndNullMakeNoShotSound()
    {
        Assert.AreEqual(GunSoundClass.None, GunSounds.ClassOf(NewConfig(WeaponType.Melee)));
        Assert.AreEqual(GunSoundClass.None, GunSounds.ClassOf(NewConfig(WeaponType.Launcher)));
        Assert.AreEqual(GunSoundClass.None, GunSounds.ClassOf(null));
        Assert.IsNull(GunSounds.GetClip(GunSoundClass.None, false, 0));
    }

    [Test]
    public void ClassOf_IsUnchangedByAttachments()
    {
        WeaponConfig rifle = NewConfig(WeaponType.AssaultRifle);
        WeaponConfig fitted = WeaponAttachments.Apply(rifle, WeaponAttachment.Suppressor | WeaponAttachment.ExtendedMag);
        Assert.AreNotSame(rifle, fitted);
        Assert.AreEqual(GunSoundClass.Rifle, GunSounds.ClassOf(fitted));
        Assert.IsTrue(GunSounds.IsSuppressed(fitted));
        Assert.IsFalse(GunSounds.IsSuppressed(rifle));
    }

    // ------------------------------------------------------------ clips

    [Test]
    public void EveryFamily_HasAudibleNonClippingClipsForEveryVariant()
    {
        foreach (GunSoundClass soundClass in Firearms)
        {
            foreach (bool suppressed in new[] { false, true })
            {
                for (int variant = 0; variant < GunSounds.VariantsPerFamily; variant++)
                {
                    AudioClip clip = GunSounds.GetClip(soundClass, suppressed, variant);
                    string label = soundClass + (suppressed ? " suppressed " : " ") + variant;
                    Assert.IsNotNull(clip, label);
                    Assert.Greater(clip.length, 0.1f, label);
                    Assert.Less(clip.length, 1.2f, label);
                    float[] data = Samples(clip);
                    Assert.Greater(Rms(data), 0.01f, label + " is silent");
                    Assert.LessOrEqual(Peak(data), 1f, label);
                }
            }
        }
    }

    [Test]
    public void Clips_AreCachedAndVariantsDiffer()
    {
        AudioClip a = GunSounds.GetClip(GunSoundClass.Rifle, false, 0);
        Assert.AreSame(a, GunSounds.GetClip(GunSoundClass.Rifle, false, 0));
        AudioClip b = GunSounds.GetClip(GunSoundClass.Rifle, false, 1);
        Assert.AreNotSame(a, b);
        Assert.AreNotSame(a, GunSounds.GetClip(GunSoundClass.Rifle, true, 0));
        Assert.AreSame(a, GunSounds.GetClip(GunSoundClass.Rifle, false, 3), "variant index wraps");
        CollectionAssert.AreNotEqual(Samples(a), Samples(b));
    }

    [Test]
    public void Families_AreAudiblyDistinct()
    {
        float pistol = GunSounds.GetClip(GunSoundClass.Pistol, false, 0).length;
        float rifle = GunSounds.GetClip(GunSoundClass.Rifle, false, 0).length;
        float sniper = GunSounds.GetClip(GunSoundClass.Sniper, false, 0).length;
        Assert.Less(pistol, rifle);
        Assert.Less(rifle, sniper);

        var fingerprints = new HashSet<string>();
        foreach (GunSoundClass soundClass in Firearms)
        {
            float[] data = Samples(GunSounds.GetClip(soundClass, false, 0));
            fingerprints.Add(data.Length + ":" + Rms(data).ToString("F3") + ":" + ZeroCrossRate(data).ToString("F3"));
        }

        Assert.AreEqual(Firearms.Length, fingerprints.Count, "every class sounds different");
    }

    [Test]
    public void SuppressedClips_AreQuieterDuller_AndShorter()
    {
        foreach (GunSoundClass soundClass in Firearms)
        {
            AudioClip open = GunSounds.GetClip(soundClass, false, 0);
            AudioClip muffled = GunSounds.GetClip(soundClass, true, 0);
            float[] openData = Samples(open);
            float[] muffledData = Samples(muffled);
            Assert.Less(Rms(muffledData), Rms(openData), soundClass + " loudness");
            Assert.Less(ZeroCrossRate(muffledData), ZeroCrossRate(openData), soundClass + " brightness");
            Assert.LessOrEqual(muffled.length, open.length, soundClass + " length");
        }
    }

    // ------------------------------------------------------------ volume and range

    [Test]
    public void Volume_FollowsTheSettingAndTheSuppressor()
    {
        WeaponConfig rifle = NewConfig(WeaponType.AssaultRifle);
        GunSounds.MasterVolume = 1f;
        Assert.AreEqual(1f, GunSounds.Volume(rifle), 1e-4f);

        GunSounds.MasterVolume = 0.5f;
        Assert.AreEqual(0.5f, GunSounds.Volume(rifle), 1e-4f);

        WeaponConfig fitted = WeaponAttachments.Apply(rifle, WeaponAttachment.Suppressor);
        Assert.AreEqual(0.5f * GunSounds.SuppressedGain, GunSounds.Volume(fitted), 1e-4f);

        GunSounds.MasterVolume = 0f;
        Assert.AreEqual(0f, GunSounds.Volume(rifle), 1e-4f);
        Assert.AreEqual(0f, GunSounds.Volume(null));
    }

    [Test]
    public void MasterVolume_IsClampedAndPersisted()
    {
        Assert.AreEqual(GunSounds.DefaultVolume, GunSounds.MasterVolume, 1e-4f);
        GunSounds.MasterVolume = 3f;
        Assert.AreEqual(1f, GunSounds.MasterVolume);
        GunSounds.MasterVolume = 0.35f;
        GunSounds.ReloadVolume();
        Assert.AreEqual(0.35f, GunSounds.MasterVolume, 1e-4f);
        GunSounds.MasterVolume = -2f;
        Assert.AreEqual(0f, GunSounds.MasterVolume);
    }

    [Test]
    public void Range_ScalesWithTheWeaponAndShrinksWhenSuppressed()
    {
        WeaponConfig pistol = NewConfig(WeaponType.Pistol);
        WeaponConfig rifle = NewConfig(WeaponType.AssaultRifle);
        WeaponConfig sniper = NewConfig(WeaponType.Sniper, 60f);

        GunSounds.Range(pistol, out float pistolMin, out float pistolMax);
        GunSounds.Range(rifle, out float rifleMin, out float rifleMax);
        GunSounds.Range(sniper, out float sniperMin, out float sniperMax);
        Assert.Less(pistolMax, rifleMax);
        Assert.Less(rifleMax, sniperMax);
        Assert.Less(pistolMin, pistolMax);

        WeaponConfig quiet = WeaponAttachments.Apply(rifle, WeaponAttachment.Suppressor);
        GunSounds.Range(quiet, out float quietMin, out float quietMax);
        Assert.Less(quietMax, rifleMax * 0.4f, "a suppressed shot carries much less far");
        Assert.Less(quietMin, rifleMin);
        Assert.Less(quietMin, quietMax);
    }

    [Test]
    public void Falloff_FadesWithDistanceToSilenceAtTheMaximum()
    {
        Assert.AreEqual(1f, GunSounds.Falloff(0f, 8f, 170f));
        Assert.AreEqual(1f, GunSounds.Falloff(8f, 8f, 170f));
        float previous = 1f;
        for (float distance = 10f; distance < 170f; distance += 10f)
        {
            float value = GunSounds.Falloff(distance, 8f, 170f);
            Assert.LessOrEqual(value, previous, "monotonic at " + distance);
            previous = value;
        }

        Assert.Less(GunSounds.Falloff(60f, 8f, 170f), 0.2f);
        Assert.AreEqual(0f, GunSounds.Falloff(170f, 8f, 170f));
        Assert.AreEqual(0f, GunSounds.Falloff(400f, 8f, 170f));
    }

    // ------------------------------------------------------------ playing

    [Test]
    public void PlayLocal_RecordsTheShotAndHonoursAnAssetClipOnlyWhenUnsuppressed()
    {
        var holder = new GameObject("GunSoundsTest");
        created.Add(holder);
        AudioSource source = holder.AddComponent<AudioSource>();
        WeaponConfig rifle = NewConfig(WeaponType.AssaultRifle);

        GunSounds.MasterVolume = 0.6f;
        int before = GunSounds.ShotCount;
        GunSounds.PlayLocal(source, rifle);
        Assert.AreEqual(before + 1, GunSounds.ShotCount);
        Assert.AreEqual(GunSoundClass.Rifle, GunSounds.LastShot.soundClass);
        Assert.IsFalse(GunSounds.LastShot.suppressed);
        Assert.IsFalse(GunSounds.LastShot.spatial);
        Assert.AreEqual(0.6f, GunSounds.LastShot.volume, 1e-4f);
        Assert.IsNotNull(GunSounds.LastShot.clip);

        AudioClip custom = AudioClip.Create("Custom", 1000, 1, 22050, false);
        created.Add(custom);
        rifle.fireSound = custom;
        GunSounds.PlayLocal(source, rifle);
        Assert.AreSame(custom, GunSounds.LastShot.clip, "an assigned clip still wins");

        WeaponConfig quiet = WeaponAttachments.Apply(rifle, WeaponAttachment.Suppressor);
        GunSounds.PlayLocal(source, quiet);
        Assert.IsTrue(GunSounds.LastShot.suppressed);
        Assert.AreNotSame(custom, GunSounds.LastShot.clip, "suppressed shots use the muffled family");
    }

    [Test]
    public void PlayLocal_IgnoresMeleeAndMissingSources()
    {
        int before = GunSounds.ShotCount;
        GunSounds.PlayLocal(null, NewConfig(WeaponType.AssaultRifle));
        var holder = new GameObject("GunSoundsTest");
        created.Add(holder);
        GunSounds.PlayLocal(holder.AddComponent<AudioSource>(), NewConfig(WeaponType.Melee));
        Assert.AreEqual(before, GunSounds.ShotCount);
    }
}

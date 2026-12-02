using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Everyone moves with one shared <see cref="MovementConfig"/> (the former Acrobat numbers). These tests pin those values and
/// make sure the movement archetype system, its menu tab and its assets are really gone.
/// </summary>
public class MovementConfigProfileTests
{
    private const string ConfigPath = "Assets/Configs/DefaultMovementConfig.asset";

    private static MovementConfig Shipped => AssetDatabase.LoadAssetAtPath<MovementConfig>(ConfigPath);

    [Test]
    public void TheSharedMovementConfig_CarriesTheFormerAcrobatValues()
    {
        MovementConfig c = Shipped;
        Assert.That(c, Is.Not.Null);
        Assert.That(c.walkSpeed, Is.EqualTo(6.4f));
        Assert.That(c.sprintMultiplier, Is.EqualTo(1.55f));
        Assert.That(c.jumpForce, Is.EqualTo(9f));
        Assert.That(c.gravityMultiplier, Is.EqualTo(2.3f));
        Assert.That(c.coyoteTime, Is.EqualTo(0.16f));
        Assert.That(c.airControl, Is.EqualTo(0.45f));
        Assert.That(c.slideBoostSpeed, Is.EqualTo(12f));
        Assert.That(c.slideDuration, Is.EqualTo(1f));
        Assert.That(c.bhopMaxSpeed, Is.EqualTo(14f));
        Assert.That(c.diveForwardSpeed, Is.EqualTo(16f));
        Assert.That(c.wallBounceForce, Is.EqualTo(12f));
        Assert.That(c.wallBounceUpForce, Is.EqualTo(7.5f));
        Assert.That(c.mantleDuration, Is.EqualTo(0.25f));
    }

    [Test]
    public void TheSharedMovementConfig_KeepsWallBounceMantleAndSlideOn()
    {
        MovementConfig c = Shipped;
        Assert.That(c.enableWallBounce, Is.True);
        Assert.That(c.enableMantle, Is.True);
        Assert.That(c.slideBoostSpeed, Is.GreaterThan(0f));
        Assert.That(c.jumpForce, Is.GreaterThan(0f));
    }

    [Test]
    public void ThePlayerPrefabs_UseTheSharedMovementConfig()
    {
        foreach (string path in new[] { "Assets/Prefabs/Player.prefab", "Assets/Characters/Player/PlayerCharacter.prefab" })
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.That(prefab, Is.Not.Null, path);
            var movement = prefab.GetComponentInChildren<MovementController>(true);
            Assert.That(movement, Is.Not.Null, path);
            Assert.That(movement.Config, Is.SameAs(Shipped), path);
        }
    }

    [Test]
    public void ThereIsExactlyOneMovementConfigAsset()
    {
        string[] paths = AssetDatabase.FindAssets("t:MovementConfig").Select(AssetDatabase.GUIDToAssetPath).ToArray();
        CollectionAssert.AreEqual(new[] { ConfigPath }, paths);
    }

    [Test]
    public void MovementArchetypes_AreGone()
    {
        Assert.That(System.AppDomain.CurrentDomain.GetAssemblies()
            .SelectMany(a => a.GetTypes())
            .Where(t => t.Name.Contains("MovementArchetype") || t.Name.StartsWith("MovementSelection") || t.Name == "MovementStatSheet"),
            Is.Empty);
        Assert.That(File.Exists("Assets/Resources/MovementArchetypeCatalog.asset"), Is.False);
        Assert.That(Directory.GetFiles("Assets/Configs/Movement", "MovementConfig_*"), Is.Empty);
        Assert.That(Resources.Load("MovementArchetypeCatalog"), Is.Null);
    }

    [Test]
    public void TheMenu_HasNoMovementTab()
    {
        CollectionAssert.AreEquivalent(new[] { "Hub", "Loadout", "Map" }, System.Enum.GetNames(typeof(LoadoutPauseMenu.MenuTab)));
        Assert.That(typeof(LoadoutPauseMenu).GetProperty("MovementHotkey"), Is.Null);
        Assert.That(typeof(LoadoutMenuPages).GetProperty("MovementPage"), Is.Null);
    }

    [Test]
    public void MovementController_SetConfig_ReplacesProfileWithoutNull()
    {
        var go = new GameObject("MovementConfigTest");
        go.AddComponent<CharacterController>();
        go.AddComponent<InputHandler>();
        var movement = go.AddComponent<MovementController>();

        var a = ScriptableObject.CreateInstance<MovementConfig>();
        var b = ScriptableObject.CreateInstance<MovementConfig>();
        a.walkSpeed = 6f;
        b.walkSpeed = 9f;

        movement.SetConfig(a);
        Assert.That(movement.Config, Is.SameAs(a));
        movement.SetConfig(b);
        Assert.That(movement.Config, Is.SameAs(b));
        movement.SetConfig(null);
        Assert.That(movement.Config, Is.SameAs(b));

        Object.DestroyImmediate(a);
        Object.DestroyImmediate(b);
        Object.DestroyImmediate(go);
    }
}

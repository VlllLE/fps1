using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public class WallBouncePlayModeTests
{
    private static readonly Vector2[] Directions =
    {
        Vector2.up, Vector2.left, Vector2.down, Vector2.right,
        new Vector2(-1, 1).normalized, new Vector2(1, 1).normalized,
        new Vector2(-1, -1).normalized, new Vector2(1, -1).normalized,
        new Vector2(0.6f, 0.2f) // Non-digital move input
    };

    private GameObject player;
    private BoxCollider wall;
    private InputHandler input;
    private MovementController movement;
    private MovementConfig config;
    private int bounces;
    private Vector3 launch;

    [SetUp]
    public void SetUp()
    {
        config = ScriptableObject.CreateInstance<MovementConfig>();
        config.wallLayers = 1 << 0;
        config.enableMantle = false;
        player = new GameObject("Wall bounce player");
        player.SetActive(false);
        player.transform.position = Vector3.up * 100f;
        player.AddComponent<CharacterController>().radius = 0.4f;
        input = player.AddComponent<InputHandler>();
        input.SetTestInputLocked(true);
        input.SetMoveInput(Vector2.up);
        movement = player.AddComponent<MovementController>();
        movement.SetConfig(config);

        // Wall face at 0.9 m, reach 1 m. At 8 m/s and a valid 37° approach,
        // the velocity ray reaches just 0.8 m towards it. Only the input ray hits.
        wall = new GameObject("Bounce wall").AddComponent<BoxCollider>();
        wall.size = new Vector3(4f, 4f, 0.2f);
        wall.transform.position = player.transform.position + Vector3.forward;
        movement.AddImpulse(new Vector3(4.8f, 1f, 6.4f));
        bounces = 0;
        movement.WallBounced += () =>
        {
            bounces++;
            launch = movement.Velocity; // Before the rest of the frame's air control and gravity.
        };
    }

    private void BeginApproach(bool pressJump = true)
    {
        // Unity can tick between SetUp and the test coroutine. Keep the player inactive
        // until jump input is ready so air control and cached speed can't change first.
        Assert.That(movement.CurrentSpeed, Is.Zero);
        if (pressJump)
            input.SimulateJumpPress();
        else
            input.SetJumpHeld(true);

        player.SetActive(true);
        Physics.SyncTransforms();
    }

    [TearDown]
    public void TearDown()
    {
        Object.Destroy(player);
        Object.Destroy(wall.gameObject);
        Object.Destroy(config);
    }

    [UnityTest]
    public IEnumerator SteeringIntoWall_ReflectsActualMomentum([ValueSource(nameof(Directions))] Vector2 move)
    {
        // Turn so each local direction points at the same world-space wall.
        player.transform.rotation = Quaternion.Inverse(Quaternion.LookRotation(new Vector3(move.x, 0f, move.y)));
        input.SetMoveInput(move);
        BeginApproach();
        yield return null;

        Assert.That(bounces, Is.EqualTo(1));
        Assert.That(input.JumpPressed, Is.False);
        Assert.That(movement.LastWallNormal, Is.EqualTo(Vector3.back));
        Vector3 expected = new Vector3(0.6f, 0f, -0.8f) * (8f + config.wallBounceForce);
        expected.y = config.wallBounceUpForce;
        Assert.That(Vector3.Distance(launch, expected), Is.LessThan(0.001f));
    }

    [UnityTest]
    public IEnumerator NoInput_CoastingIntoWallStillBounces()
    {
        input.SetMoveInput(Vector2.zero);
        movement.SetVelocity(Vector3.forward * 8f);
        BeginApproach();
        yield return null;
        Assert.That(bounces, Is.EqualTo(1));
    }

    [UnityTest]
    public IEnumerator NoInput_DoesNotProbeForward()
    {
        input.SetMoveInput(Vector2.zero);
        BeginApproach();
        yield return null;
        Assert.That(bounces, Is.Zero);
    }

    [UnityTest]
    public IEnumerator IdleNextToWall_DoesNotBounce()
    {
        input.SetMoveInput(Vector2.zero);
        movement.SetVelocity(Vector3.zero);
        BeginApproach();
        yield return null;
        Assert.That(bounces, Is.Zero);
    }

    [UnityTest]
    public IEnumerator SteeringAway_DoesNotProbeUnrelatedDirections()
    {
        input.SetMoveInput(Vector2.left);
        BeginApproach();
        yield return null;
        Assert.That(bounces, Is.Zero);
    }

    [UnityTest]
    public IEnumerator HoldingJumpWithoutPress_DoesNotBounce()
    {
        BeginApproach(pressJump: false);
        yield return null;
        Assert.That(bounces, Is.Zero);
    }

    [UnityTest]
    public IEnumerator SteeringIntoWall_RequiresHorizontalSpeed()
    {
        movement.SetVelocity(new Vector3(0f, 10f, config.minWallBounceSpeed - 0.1f));
        BeginApproach();
        yield return null;
        Assert.That(bounces, Is.Zero);
    }

    [UnityTest]
    public IEnumerator SteeringIntoWall_CannotBypassApproachAngle()
    {
        movement.SetVelocity(new Vector3(6.4f, 1f, 4.8f));
        BeginApproach();
        yield return null;
        Assert.That(bounces, Is.Zero);
    }

    [UnityTest]
    public IEnumerator SteeringIntoWall_IgnoresTriggers()
    {
        wall.isTrigger = true;
        BeginApproach();
        yield return null;
        Assert.That(bounces, Is.Zero);
    }

    [UnityTest]
    public IEnumerator SteeringIntoWall_RespectsLayerMask()
    {
        config.wallLayers = 0;
        BeginApproach();
        yield return null;
        Assert.That(bounces, Is.Zero);
    }

    [UnityTest]
    public IEnumerator SteeringIntoWall_RespectsCooldown()
    {
        Vector3 incoming = movement.Velocity;
        BeginApproach();
        yield return null;
        Assert.That(bounces, Is.EqualTo(1));

        player.transform.position = Vector3.up * 100f;
        Physics.SyncTransforms();
        movement.SetVelocity(incoming);
        input.SimulateJumpPress();
        yield return null;
        Assert.That(bounces, Is.EqualTo(1));
    }
}

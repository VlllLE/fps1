using NUnit.Framework;
using UnityEngine;

public class SupportArmClearanceTests
{
    private static readonly Bounds Mag = new Bounds(new Vector3(0f, -0.1f, 0.08f), new Vector3(0.03f, 0.2f, 0.08f));

    [Test]
    public void Depth_IsZeroOutsideAndPositiveInside()
    {
        Assert.AreEqual(0f, SupportArmClearance.Depth(Mag, new Vector3(0.5f, -0.1f, 0.08f), 0.05f));
        Assert.Greater(SupportArmClearance.Depth(Mag, new Vector3(0f, -0.1f, 0.08f), 0.05f), 0.05f);
        Assert.AreEqual(0f, SupportArmClearance.Depth(Mag, new Vector3(0.1f, -0.1f, 0.08f), 0.05f), "beyond the grown box on x");
    }

    [Test]
    public void PushWristClear_LeavesAClearWristAlone()
    {
        Vector3 wrist = new Vector3(-0.2f, -0.1f, 0.08f);
        Assert.AreEqual(wrist, SupportArmClearance.PushWristClear(Mag, wrist, 0.075f, new Vector3(-0.4f, -0.6f, -0.4f), 0.7f));
    }

    [Test]
    public void PushWristClear_SlidesForwardAlongTheHandguardWhenThatIsShorterAndReachable()
    {
        Vector3 wrist = new Vector3(-0.03f, -0.1f, 0.11f);
        Vector3 shoulder = new Vector3(-0.1f, -0.3f, 0f);
        Vector3 pushed = SupportArmClearance.PushWristClear(Mag, wrist, 0.075f, shoulder, 2f);
        Assert.AreEqual(wrist.x, pushed.x, 1e-5f);
        Assert.AreEqual(Mag.max.z + 0.075f, pushed.z, 1e-5f);
        Assert.AreEqual(0f, SupportArmClearance.Depth(Mag, pushed, 0.075f), 1e-5f);
    }

    [Test]
    public void PushWristClear_SlidesOutToTheLeftWhenForwardIsOutOfReach()
    {
        Vector3 wrist = new Vector3(-0.03f, -0.1f, 0.11f);
        Vector3 shoulder = new Vector3(-0.4f, -0.5f, -0.5f);
        float reach = (wrist - shoulder).magnitude + 0.005f;
        Vector3 pushed = SupportArmClearance.PushWristClear(Mag, wrist, 0.075f, shoulder, reach);
        Assert.AreEqual(wrist.z, pushed.z, 1e-5f, "no forward slide");
        Assert.Less(pushed.x, wrist.x);
        Assert.AreEqual(Mag.min.x - SupportArmClearance.OutwardMargin, pushed.x, 1e-5f);
    }

    [Test]
    public void SwingElbowClear_KeepsAnElbowThatIsAlreadyClear()
    {
        Vector3 shoulder = new Vector3(-0.4f, -0.5f, -0.4f);
        Vector3 wrist = new Vector3(-0.2f, -0.1f, 0.3f);
        Vector3 elbow = new Vector3(-0.5f, -0.4f, 0.2f);
        Vector3 result = SupportArmClearance.SwingElbowClear(Mag, shoulder, elbow, wrist, out float angle);
        Assert.AreEqual(0f, angle);
        Assert.AreEqual(elbow, result);
    }

    [Test]
    public void SwingElbowClear_MovesABlockedElbowOutOfTheMagazineKeepingBoneLengths()
    {
        Vector3 shoulder = new Vector3(0f, -0.5f, -0.2f);
        Vector3 wrist = new Vector3(0f, 0.1f, 0.3f);
        Vector3 elbow = new Vector3(0f, -0.1f, 0.08f);
        float before = SupportArmClearance.ArmPenetration(Mag, shoulder, elbow, wrist);
        Assert.Greater(before, 0f, "the default elbow sits in the magazine");

        Vector3 result = SupportArmClearance.SwingElbowClear(Mag, shoulder, elbow, wrist, out float angle);
        Assert.AreNotEqual(0f, angle);
        Assert.Less(SupportArmClearance.ArmPenetration(Mag, shoulder, result, wrist), before);
        Assert.AreEqual((elbow - shoulder).magnitude, (result - shoulder).magnitude, 1e-4f);
        Assert.AreEqual((wrist - elbow).magnitude, (wrist - result).magnitude, 1e-4f);
    }
}

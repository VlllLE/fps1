using System;

/// <summary>
/// Resolves bone names from imported FBX armatures (Blender/Mixamo dotted names, extras like wings/plumes)
/// onto the game's <see cref="HumanoidBone"/> set used by <see cref="SoldierModelBinder"/>.
/// </summary>
public static class HumanoidBoneNaming
{
    public static bool TryParse(string boneName, out HumanoidBone bone)
    {
        bone = default;
        if (string.IsNullOrEmpty(boneName))
            return false;

        if (Enum.TryParse(boneName, true, out bone) && Enum.IsDefined(typeof(HumanoidBone), bone))
            return true;

        string compact = boneName.Replace(".", string.Empty).Replace(" ", string.Empty).Replace("_", string.Empty);
        if (Enum.TryParse(compact, true, out bone) && Enum.IsDefined(typeof(HumanoidBone), bone))
            return true;

        switch (boneName)
        {
            case "Shoulder.R": bone = HumanoidBone.ShoulderR; return true;
            case "Shoulder.L": bone = HumanoidBone.ShoulderL; return true;
            case "UpperArm.R": bone = HumanoidBone.UpperArmR; return true;
            case "UpperArm.L": bone = HumanoidBone.UpperArmL; return true;
            case "LowerArm.R": bone = HumanoidBone.ForearmR; return true;
            case "LowerArm.L": bone = HumanoidBone.ForearmL; return true;
            case "Hand.R": bone = HumanoidBone.HandR; return true;
            case "Hand.L": bone = HumanoidBone.HandL; return true;
            case "UpperLeg.R": bone = HumanoidBone.ThighR; return true;
            case "UpperLeg.L": bone = HumanoidBone.ThighL; return true;
            case "LowerLeg.R": bone = HumanoidBone.ShinR; return true;
            case "LowerLeg.L": bone = HumanoidBone.ShinL; return true;
            case "Foot.R": bone = HumanoidBone.FootR; return true;
            case "Foot.L": bone = HumanoidBone.FootL; return true;
            case "Wing.R":
            case "Wing.L":
            case "Train.R":
            case "Train.L":
                bone = HumanoidBone.Chest;
                return true;
            case "Plume1":
            case "Plume2":
            case "Plume3":
                bone = HumanoidBone.Head;
                return true;
            default:
                return false;
        }
    }
}
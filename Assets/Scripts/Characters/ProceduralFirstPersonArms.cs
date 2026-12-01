using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// First-person arms for the local player. The visible mesh is the Blender-built SoldierArmsFP model
/// (one skinned mesh on six arm bones, see <see cref="SoldierModelBinder"/>); when it is missing or fails
/// validation the arms fall back to the procedural humanoid part recipes. Two analytic two-bone IK arms reach from shoulder anchors (just behind the
/// camera) to grip points on the weapon holder, so the hands stay on the weapon through recoil and
/// weapon-holder animation. Works with any weapon placed under <c>WeaponHolder</c>; the camera and
/// weapon attachment points are never modified.
/// </summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(100)]
public sealed class ProceduralFirstPersonArms : MonoBehaviour
{
    public const string RootName = "FirstPersonArms";
    public const string WeaponHolderName = "WeaponHolder";

    [SerializeField] private HumanoidPalette palette = new HumanoidPalette
    {
        suit = new Color(0.22f, 0.32f, 0.42f),
        suitDark = new Color(0.09f, 0.13f, 0.18f),
        skin = new Color(0.78f, 0.62f, 0.52f),
        accent = new Color(0.55f, 0.45f, 0.22f),
        visor = new Color(0.25f, 0.75f, 0.95f)
    };

    [Tooltip("Arm size relative to the third-person body; first-person arms read better slightly larger.")]
    [SerializeField, Min(0.1f)] private float armScale = 1.3f;
    [SerializeField] private bool buildOnAwake = true;
    [Tooltip("Always use the primitive procedural arms, even when the imported model is available.")]
    [SerializeField] private bool forceProcedural;

    [Header("Anchors (camera space)")]
    [SerializeField] private Vector3 rightShoulder = new Vector3(0.24f, -0.52f, -0.10f);
    [SerializeField] private Vector3 leftShoulder = new Vector3(-0.12f, -0.55f, 0.02f);

    [Header("Grip points (weapon holder space)")]
    [SerializeField] private Vector3 rightGrip = new Vector3(0f, -0.09f, -0.05f);
    [SerializeField] private Vector3 leftGrip = new Vector3(-0.03f, -0.08f, 0.03f);

    [Tooltip("Weapon holder the hands follow. Found by name under the camera when empty.")]
    [SerializeField] private Transform weaponHolder;

    [Tooltip("Use the per-weapon grip points of GunHoldCatalog (right hand on the grip, left hand on the handguard, magazine follow on reload) instead of the fixed grip points above.")]
    [SerializeField] private bool usePerWeaponGrips = true;

    private sealed class Arm
    {
        public Transform upper;
        public Transform lower;
        public Transform hand;
        public float side;
    }

    private readonly Arm rightArm = new Arm { side = 1f };
    private readonly Arm leftArm = new Arm { side = -1f };
    private readonly List<Object> ownedObjects = new List<Object>();
    private SoldierBuildResult soldierBuild;
    private string importFallbackReason;
    private Transform armsRoot;
    private float upperLength;
    private float lowerLength;
    private float idleTime;
    private WeaponController heldWeapon;
    private GunHoldProfile heldProfile;
    private Transform heldMagazine;
    private Transform heldMeleeModel;
    private float meleeBlend;
    private float fistWeight;
    private readonly List<SkinnedMeshRenderer> fistRenderers = new List<SkinnedMeshRenderer>();
    private float nextWeaponScan;
    private readonly List<Renderer> magazineParts = new List<Renderer>();
    private float nextMagazineScan;
    private float supportElbowSwing;
    private bool magazineBoxValid;
    private Bounds magazineBox;

    /// <summary>Rest point (camera space) the free hand drops to while a one-handed melee weapon is held; below the view frame.</summary>
    public static readonly Vector3 MeleeFreeHandRest = new Vector3(-0.30f, -0.80f, 0.10f);

    /// <summary>True while a melee weapon is held: only the right hand grips it and the left arm hangs out of view.</summary>
    public bool HoldsMelee => ResolveHeldWeapon() && heldProfile != null && heldProfile.category == HoldCategory.Melee;

    /// <summary>0 = left hand follows the gun, 1 = left arm fully dropped to its rest (melee held).</summary>
    public float MeleeBlend => meleeBlend;

    public bool IsBuilt => armsRoot != null;
    /// <summary>True when the imported Blender arm model (one skinned mesh) is displayed.</summary>
    public bool UsesImportedModel => soldierBuild != null;
    public string ImportFallbackReason => importFallbackReason;
    public bool ForceProcedural { get => forceProcedural; set => forceProcedural = value; }
    public HumanoidPalette Palette => palette;

    /// <summary>Re-colours the sleeves and gloves (used to match the arms to the worn character look).</summary>
    public void SetPalette(HumanoidPalette newPalette)
    {
        palette = newPalette;
        if (soldierBuild != null && soldierBuild.soldierMaterials != null)
            SoldierMaterials.ApplyPalette(soldierBuild.soldierMaterials, newPalette);
        else if (IsBuilt)
            Build();
    }
    public IReadOnlyList<SkinnedMeshRenderer> SoldierRenderers
        => soldierBuild != null ? (IReadOnlyList<SkinnedMeshRenderer>)soldierBuild.renderers : System.Array.Empty<SkinnedMeshRenderer>();
    public Transform ArmsRoot => armsRoot;
    public Transform RightHand => rightArm.hand;
    public Transform LeftHand => leftArm.hand;
    public Transform RightUpperArm => rightArm.upper;
    public Transform LeftUpperArm => leftArm.upper;
    public Transform RightForearm => rightArm.lower;
    public Transform LeftForearm => leftArm.lower;
    public float UpperLength => upperLength;
    public float LowerLength => lowerLength;
    public Vector3 RightShoulderAnchor => rightShoulder;
    public Vector3 LeftShoulderAnchor => leftShoulder;

    private void Awake()
    {
        if (buildOnAwake)
            Build();
    }

    private void OnDestroy()
    {
        DestroyOwnedObjects();
    }

    private void LateUpdate()
    {
        if (armsRoot == null)
            return;

        idleTime += Time.deltaTime;
        meleeBlend = Mathf.MoveTowards(meleeBlend, HoldsMelee ? 1f : 0f, Time.deltaTime * 6f);
        Solve();
    }

    /// <summary>Hand position the solver aims for (camera space) for the given side.</summary>
    public Vector3 GetGripTargetLocal(bool right)
    {
        if (HoldsMelee)
        {
            if (right)
                return GetMeleeRightTarget();
            return Vector3.Lerp(GetFixedGripTarget(false), MeleeFreeHandRest, meleeBlend);
        }

        Vector3 baseTarget = TryGetWeaponGrip(right, out Vector3 weaponTarget) ? weaponTarget : GetFixedGripTarget(right);
        if (!right && meleeBlend > 0f)
            baseTarget = Vector3.Lerp(baseTarget, MeleeFreeHandRest, meleeBlend);
        return baseTarget;
    }

    private Vector3 GetFixedGripTarget(bool right)
    {
        Vector3 grip = right ? rightGrip : leftGrip;
        Transform holder = ResolveWeaponHolder();
        if (holder == null)
            return grip + new Vector3(0.3f, -0.2f, 0.5f);
        return transform.InverseTransformPoint(holder.TransformPoint(grip));
    }

    /// <summary>Longest straight reach of an arm (shoulder to wrist) the solver treats as comfortable.</summary>
    public float MaxReach => (upperLength + lowerLength) * 0.97f;

    /// <summary>Picks the point on the handguard segment that the left hand can reach from <paramref name="shoulder"/>; sliding rearwards shortens the reach.</summary>
    public static Vector3 ClampSupportGrip(Vector3 shoulder, Vector3 front, Vector3 rear, float maxReach)
    {
        const int Steps = 10;
        Vector3 best = front;
        for (int i = 0; i <= Steps; i++)
        {
            Vector3 p = Vector3.Lerp(front, rear, i / (float)Steps);
            best = p;
            if ((p - shoulder).magnitude <= maxReach)
                break;
        }

        return best;
    }

    private Vector3 GetMeleeRightTarget()
    {
        GetMeleeHandPose(out Vector3 wrist, out _);
        return wrist;
    }

    /// <summary>Wrist position and hand rotation (camera space) that keep the held knife rigidly in the closed right hand.</summary>
    private void GetMeleeHandPose(out Vector3 wristLocal, out Quaternion handLocal)
    {
        Transform model = heldMeleeModel != null ? heldMeleeModel : heldWeapon.transform;
        KarambitGrip.GetHandPose(model.position, model.rotation, armScale, out Vector3 wristWorld, out Quaternion handWorld);
        wristLocal = transform.InverseTransformPoint(wristWorld);
        handLocal = Quaternion.Inverse(transform.rotation) * handWorld;
    }

    private bool TryGetWeaponGrip(bool right, out Vector3 target)
    {
        target = Vector3.zero;
        if (!usePerWeaponGrips || !ResolveHeldWeapon() || heldProfile == null || heldProfile.category == HoldCategory.Melee)
            return false;

        Transform weapon = heldWeapon.transform;
        Vector3 shoulder = right ? rightShoulder : leftShoulder;
        float backOff = HumanoidAnimator.PalmOffset * armScale;
        Vector3 point;
        if (right)
        {
            point = transform.InverseTransformPoint(weapon.TransformPoint(heldProfile.rightGrip));
        }
        else
        {
            Vector3 front = transform.InverseTransformPoint(weapon.TransformPoint(heldProfile.leftGrip));
            Vector3 rear = transform.InverseTransformPoint(weapon.TransformPoint(heldProfile.leftGripRear));
            point = ClampSupportGrip(shoulder, front, rear, MaxReach + backOff);
            point = ApplyMagazineFollow(point);
        }

        Vector3 toShoulder = shoulder - point;
        target = toShoulder.sqrMagnitude > 1e-6f ? point + toShoulder.normalized * backOff : point;
        if (!right)
            target = ClearSupportWristOfMagazine(weapon, target, shoulder);
        return true;
    }

    private Vector3 ClearSupportWristOfMagazine(Transform weapon, Vector3 wristCamera, Vector3 shoulderCamera)
    {
        if (!UpdateMagazineBox(weapon))
            return wristCamera;

        Vector3 local = weapon.InverseTransformPoint(transform.TransformPoint(wristCamera));
        Vector3 shoulderLocal = weapon.InverseTransformPoint(transform.TransformPoint(shoulderCamera));

        // Same clearance depth always (glove must clear large mags). Resting / ADS prefer a forward handguard
        // slide so the hand stays on the gun; inspect may slide out to the left when the gun rolls.
        bool inspecting = heldWeapon != null && heldWeapon.IsInspecting;
        Vector3 pushed = SupportArmClearance.PushWristClear(
            magazineBox, local, SupportArmClearance.WristMargin, SupportArmClearance.OutwardMargin,
            shoulderLocal, MaxReach, preferForward: !inspecting);
        return pushed == local ? wristCamera : transform.InverseTransformPoint(weapon.TransformPoint(pushed));
    }

    /// <summary>Weapon-local box around the magazine and every magazine-shaped attachment, as it is posed this frame (the inspect pulls it down). False while reloading, when the hand is meant to be on the magazine.</summary>
    private bool UpdateMagazineBox(Transform weapon)
    {
        magazineBoxValid = false;
        if (heldWeapon == null || heldWeapon.IsReloading)
            return false;

        if (Time.unscaledTime >= nextMagazineScan || magazineParts.Count == 0)
        {
            nextMagazineScan = Time.unscaledTime + 0.5f;
            CollectMagazineParts(weapon);
        }

        bool any = false;
        Matrix4x4 toWeapon = weapon.worldToLocalMatrix;
        for (int i = 0; i < magazineParts.Count; i++)
        {
            Renderer part = magazineParts[i];
            if (part == null || !part.enabled || !part.gameObject.activeInHierarchy)
                continue;

            Bounds local;
            if (part is MeshRenderer meshRenderer)
                local = meshRenderer.localBounds;
            else if (part is SkinnedMeshRenderer skinned)
                local = skinned.localBounds;
            else
                continue;

            Matrix4x4 m = toWeapon * part.transform.localToWorldMatrix;
            Vector3 c = local.center;
            Vector3 e = local.extents;
            for (int corner = 0; corner < 8; corner++)
            {
                Vector3 p = m.MultiplyPoint3x4(c + new Vector3((corner & 1) == 0 ? -e.x : e.x, (corner & 2) == 0 ? -e.y : e.y, (corner & 4) == 0 ? -e.z : e.z));
                if (!any)
                {
                    magazineBox = new Bounds(p, Vector3.zero);
                    any = true;
                }
                else
                {
                    magazineBox.Encapsulate(p);
                }
            }
        }

        magazineBoxValid = any;
        return any;
    }

    private void CollectMagazineParts(Transform weapon)
    {
        magazineParts.Clear();
        Transform magazine = heldMagazine != null ? heldMagazine : FindDescendant(weapon, "Magazine");
        if (magazine != null)
            magazine.GetComponentsInChildren(false, magazineParts);

        var all = new List<Renderer>();
        weapon.GetComponentsInChildren(false, all);
        for (int i = 0; i < all.Count; i++)
        {
            string n = all[i].name;
            if (!magazineParts.Contains(all[i]) && (n.StartsWith(AttachmentVisuals.DrumMagName) || n.StartsWith(AttachmentVisuals.MagExtensionName)
                || n.StartsWith(AttachmentVisuals.FastMagName) || n.StartsWith(AttachmentVisuals.ArmorPiercingName)))
                magazineParts.Add(all[i]);
        }
    }

    private Vector3 ApplyMagazineFollow(Vector3 gripPoint)
    {
        if (heldMagazine == null || heldWeapon == null || !heldWeapon.IsReloading)
            return gripPoint;

        float p = heldWeapon.ReloadProgress;
        float w = Mathf.SmoothStep(0f, 1f, p / 0.15f) * (1f - Mathf.SmoothStep(0f, 1f, (p - 0.85f) / 0.15f));
        Vector3 magPoint = transform.InverseTransformPoint(heldMagazine.position);
        return Vector3.Lerp(gripPoint, magPoint, w);
    }

    private bool ResolveHeldWeapon()
    {
        if (heldWeapon != null && heldWeapon.gameObject.activeInHierarchy)
            return true;

        heldWeapon = null;
        heldProfile = null;
        heldMagazine = null;
        heldMeleeModel = null;
        if (Time.unscaledTime < nextWeaponScan)
            return false;
        nextWeaponScan = Time.unscaledTime + 0.2f;

        Transform holder = ResolveWeaponHolder();
        if (holder == null)
            return false;
        WeaponController found = holder.GetComponentInChildren<WeaponController>(false);
        if (found == null || found.Config == null)
            return false;

        heldWeapon = found;
        heldProfile = GunHoldCatalog.Get(found.Config, found.gameObject);
        heldMagazine = FindDescendant(found.transform, "Magazine");
        nextMagazineScan = 0f;
        magazineParts.Clear();
        MeleeSlashAnimator slash = found.GetComponentInChildren<MeleeSlashAnimator>(true);
        heldMeleeModel = slash != null ? slash.Model : null;
        return true;
    }

    private static Transform FindDescendant(Transform parent, string childName)
    {
        for (int i = 0; i < parent.childCount; i++)
        {
            Transform child = parent.GetChild(i);
            if (child.name == childName)
                return child;
            Transform nested = FindDescendant(child, childName);
            if (nested != null)
                return nested;
        }

        return null;
    }

    [ContextMenu("Rebuild First Person Arms")]
    public void Build()
    {
        Clear();

        var rootObject = new GameObject(RootName);
        rootObject.layer = gameObject.layer;
        rootObject.hideFlags = HideFlags.DontSaveInEditor;
        armsRoot = rootObject.transform;
        armsRoot.SetParent(transform, false);
        armsRoot.localPosition = Vector3.zero;
        armsRoot.localRotation = Quaternion.identity;

        upperLength = HumanoidProportions.UpperArmLength * armScale;
        lowerLength = HumanoidProportions.ForearmLength * armScale;

        BuildArm(rightArm);
        BuildArm(leftArm);

        if (!TryAttachImportedModel())
            AttachProceduralParts();

        Solve();
    }

    public void Clear()
    {
        if (armsRoot != null)
        {
            armsRoot.gameObject.name = RootName + "_Old";
            armsRoot.gameObject.SetActive(false);
            if (Application.isPlaying)
                Destroy(armsRoot.gameObject);
            else
                DestroyImmediate(armsRoot.gameObject);
        }

        armsRoot = null;
        fistRenderers.Clear();
        rightArm.upper = rightArm.lower = rightArm.hand = null;
        leftArm.upper = leftArm.lower = leftArm.hand = null;
        if (soldierBuild != null)
        {
            soldierBuild.Destroy();
            soldierBuild = null;
        }

        DestroyOwnedObjects();
    }

    /// <summary>Runs the IK solve now (also called every LateUpdate).</summary>
    public void Solve()
    {
        if (armsRoot == null)
            return;

        float breathe = Mathf.Sin(idleTime * Mathf.PI * 2f * 0.22f) * 0.004f;
        Quaternion? rightHandRotation = null;
        Vector3 rightTarget;
        if (HoldsMelee)
        {
            GetMeleeHandPose(out rightTarget, out Quaternion meleeHand);
            rightHandRotation = meleeHand;

            // A swing that would take the wrist beyond the arm's reach drags the knife back with it, so the blade never leaves the fist.
            Vector3 toWrist = rightTarget - (rightShoulder + new Vector3(0f, breathe, 0f));
            float reach = MaxReach;
            if (toWrist.sqrMagnitude > reach * reach)
            {
                Vector3 pull = toWrist.normalized * reach - toWrist;
                Transform model = heldMeleeModel != null ? heldMeleeModel : heldWeapon.transform;
                model.position += transform.TransformVector(pull);
                rightTarget += pull;
            }
        }
        else
        {
            rightTarget = GetGripTargetLocal(true);
        }

        SolveArm(rightArm, rightShoulder + new Vector3(0f, breathe, 0f), rightTarget, rightHandRotation);
        SolveArm(leftArm, leftShoulder + new Vector3(0f, breathe, 0f), GetGripTargetLocal(false), null, ShouldSwingSupportElbowClear());
        ApplyFist(HoldsMelee ? 1f : 0f);
    }

    /// <summary>Current weight (0-1) of the closed-fist blend shape on the right hand.</summary>
    public float FistWeight => fistWeight;

    /// <summary>Re-bakes the fist blend shape from <see cref="HandFistPose"/> (after its joint or curl values changed).</summary>
    public void RebuildFistShape()
    {
        fistRenderers.Clear();
        if (soldierBuild == null)
            return;

        Vector3 handRest = SoldierModelBinder.RestWorldPosition(HumanoidBone.HandR) * armScale;
        for (int i = 0; i < soldierBuild.renderers.Count; i++)
        {
            SkinnedMeshRenderer renderer = soldierBuild.renderers[i];
            if (renderer != null && HandFistPose.AddBlendShape(renderer.sharedMesh, SoldierModelBinder.ArmsHandRightIndex, handRest, armScale))
                fistRenderers.Add(renderer);
        }
    }

    private void ApplyFist(float target)
    {
        fistWeight = Mathf.MoveTowards(fistWeight, target, Application.isPlaying ? Time.deltaTime * 7f : 1f);
        for (int i = 0; i < fistRenderers.Count; i++)
        {
            SkinnedMeshRenderer renderer = fistRenderers[i];
            if (renderer == null)
                continue;
            int index = renderer.sharedMesh.GetBlendShapeIndex(HandFistPose.ShapeName);
            if (index >= 0)
                renderer.SetBlendShapeWeight(index, fistWeight * 100f);
        }
    }

    private void BuildArm(Arm arm)
    {
        string side = arm.side > 0f ? "Right" : "Left";
        arm.upper = CreateBoneObject("FP_" + side + "UpperArm");
        arm.lower = CreateBoneObject("FP_" + side + "Forearm");
        arm.hand = CreateBoneObject("FP_" + side + "Hand");
    }

    private Transform CreateBoneObject(string partName)
    {
        var go = new GameObject(partName);
        go.layer = gameObject.layer;
        go.transform.SetParent(armsRoot, false);
        return go.transform;
    }

    private bool TryAttachImportedModel()
    {
        importFallbackReason = null;
        if (forceProcedural)
        {
            importFallbackReason = "procedural arms requested";
            return false;
        }

        try
        {
            var bones = new Transform[HumanoidParts.BoneCount];
            bones[(int)HumanoidBone.UpperArmR] = rightArm.upper;
            bones[(int)HumanoidBone.ForearmR] = rightArm.lower;
            bones[(int)HumanoidBone.HandR] = rightArm.hand;
            bones[(int)HumanoidBone.UpperArmL] = leftArm.upper;
            bones[(int)HumanoidBone.ForearmL] = leftArm.lower;
            bones[(int)HumanoidBone.HandL] = leftArm.hand;

            SoldierModelSet set = HumanoidBody.ModelSetOverride != null ? HumanoidBody.ModelSetOverride : SoldierModelSet.Load();
            if (!SoldierModelBinder.TryBuildArms(set, bones, armsRoot, armScale, palette, gameObject.layer,
                    out SoldierBuildResult build, out string error))
            {
                importFallbackReason = error ?? "unknown error";
                Debug.LogWarning("[ProceduralFirstPersonArms] Imported arm model unavailable, using procedural arms: " + importFallbackReason, this);
                return false;
            }

            soldierBuild = build;
            RebuildFistShape();
            return true;
        }
        catch (System.Exception exception)
        {
            importFallbackReason = exception.GetType().Name + ": " + exception.Message;
            Debug.LogWarning("[ProceduralFirstPersonArms] Imported arm model failed, using procedural arms: " + importFallbackReason, this);
            if (soldierBuild != null)
            {
                soldierBuild.Destroy();
                soldierBuild = null;
            }

            return false;
        }
    }

    private void AttachProceduralParts()
    {
        Material[] materials = HumanoidMaterials.Create(palette);
        for (int i = 0; i < materials.Length; i++)
            ownedObjects.Add(materials[i]);

        AttachProceduralMesh(rightArm.upper, HumanoidBone.UpperArmR, materials);
        AttachProceduralMesh(rightArm.lower, HumanoidBone.ForearmR, materials);
        AttachProceduralMesh(rightArm.hand, HumanoidBone.HandR, materials);
        AttachProceduralMesh(leftArm.upper, HumanoidBone.UpperArmL, materials);
        AttachProceduralMesh(leftArm.lower, HumanoidBone.ForearmL, materials);
        AttachProceduralMesh(leftArm.hand, HumanoidBone.HandL, materials);
    }

    private void AttachProceduralMesh(Transform part, HumanoidBone bone, Material[] materials)
    {
        HumanoidMeshBuilder geometry = HumanoidParts.Build(bone, armScale);
        Mesh mesh = geometry.ToMesh(part.name, out HumanoidSlot[] usedSlots);
        ownedObjects.Add(mesh);

        part.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = part.gameObject.AddComponent<MeshRenderer>();
        var slotMaterials = new Material[usedSlots.Length];
        for (int i = 0; i < usedSlots.Length; i++)
            slotMaterials[i] = materials[(int)usedSlots[i]];
        renderer.sharedMaterials = slotMaterials;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    private void SolveArm(Arm arm, Vector3 shoulderLocal, Vector3 targetLocal, Quaternion? handRotation, bool avoidMagazine = false)
    {
        if (arm.upper == null || arm.lower == null || arm.hand == null)
            return;

        Vector3 pole = new Vector3(arm.side * 0.35f, -1f, -0.2f);
        HumanoidIK.SolveTwoBone(shoulderLocal, targetLocal, upperLength, lowerLength, pole, out Vector3 elbow, out Vector3 wrist);
        if (avoidMagazine)
            elbow = SwingElbowClearOfMagazine(shoulderLocal, elbow, wrist);

        Vector3 upperDir = Direction(elbow - shoulderLocal, Vector3.forward);
        Vector3 lowerDir = Direction(wrist - elbow, Vector3.forward);
        Quaternion upperRotation = AimDown(upperDir, Vector3.forward);
        Quaternion lowerRotation = AimDown(lowerDir, Vector3.forward);

        arm.upper.localPosition = shoulderLocal;
        arm.upper.localRotation = upperRotation;
        arm.lower.localPosition = elbow;
        arm.lower.localRotation = lowerRotation;
        arm.hand.localPosition = wrist;

        Vector3 handForward = (targetLocal - wrist).sqrMagnitude > 1e-6f ? lowerDir : Vector3.forward;
        arm.hand.localRotation = handRotation ?? AimDown(handForward, new Vector3(-arm.side, 0f, 0f));
    }

    /// <summary>True when the left elbow should run magazine clearance. SwingElbowClear itself no-ops when the arm is already clear.</summary>
    private bool ShouldSwingSupportElbowClear()
    {
        return !HoldsMelee && heldWeapon != null;
    }

    private Vector3 SwingElbowClearOfMagazine(Vector3 shoulderLocal, Vector3 elbowLocal, Vector3 wristLocal)
    {
        float wanted = 0f;
        Transform weapon = heldWeapon != null ? heldWeapon.transform : null;
        Vector3 swung = elbowLocal;
        if (weapon != null && magazineBoxValid && !HoldsMelee)
        {
            Vector3 s = weapon.InverseTransformPoint(transform.TransformPoint(shoulderLocal));
            Vector3 e = weapon.InverseTransformPoint(transform.TransformPoint(elbowLocal));
            Vector3 w = weapon.InverseTransformPoint(transform.TransformPoint(wristLocal));
            SupportArmClearance.SwingElbowClear(magazineBox, s, e, w, out wanted);
        }

        float speed = Application.isPlaying ? 1440f * Time.deltaTime : 360f;
        supportElbowSwing = Mathf.MoveTowards(supportElbowSwing, wanted, speed);
        if (Mathf.Abs(supportElbowSwing) > 0.01f)
        {
            Vector3 axis = wristLocal - shoulderLocal;
            if (axis.sqrMagnitude > 1e-8f)
                swung = shoulderLocal + Quaternion.AngleAxis(supportElbowSwing, axis.normalized) * (elbowLocal - shoulderLocal);
        }

        return swung;
    }

    private Transform ResolveWeaponHolder()
    {
        if (weaponHolder == null)
            weaponHolder = transform.Find(WeaponHolderName);
        return weaponHolder;
    }

    private static Vector3 Direction(Vector3 v, Vector3 fallback)
    {
        float lengthSq = v.sqrMagnitude;
        return lengthSq < 1e-10f ? fallback : v / Mathf.Sqrt(lengthSq);
    }

    /// <summary>Rotation whose local -Y follows <paramref name="direction"/>, with local +Z as close to <paramref name="rollReference"/> as possible.</summary>
    public static Quaternion AimDown(Vector3 direction, Vector3 rollReference)
    {
        Vector3 forward = rollReference - direction * Vector3.Dot(rollReference, direction);
        if (forward.sqrMagnitude < 1e-4f)
            forward = Vector3.up - direction * Vector3.Dot(Vector3.up, direction);
        if (forward.sqrMagnitude < 1e-6f)
            forward = Vector3.Cross(direction, Vector3.right);
        forward = forward / Mathf.Sqrt(forward.sqrMagnitude);
        return Quaternion.LookRotation(forward, -direction);
    }

    private void DestroyOwnedObjects()
    {
        for (int i = 0; i < ownedObjects.Count; i++)
        {
            if (ownedObjects[i] == null)
                continue;
            if (Application.isPlaying)
                Destroy(ownedObjects[i]);
            else
                DestroyImmediate(ownedObjects[i]);
        }

        ownedObjects.Clear();
    }
}

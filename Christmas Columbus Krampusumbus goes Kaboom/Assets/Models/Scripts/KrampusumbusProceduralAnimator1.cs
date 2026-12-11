
using UnityEngine;

public class KrampusumbusProceduralAnimator : MonoBehaviour
{
    public enum Motion
    {
        Idle, Search, Walk, Run, Attack, Roar, Hit, Death
    }

    [Header("Current Animation")]
    public Motion motion = Motion.Idle;

    [Header("Animation Bones")]
    public Transform hips;
    public Transform spine;
    public Transform chest;
    public Transform neck;
    public Transform head;
    public Transform jaw;

    public Transform leftUpperArm;
    public Transform rightUpperArm;
    public Transform leftForearm;
    public Transform rightForearm;

    public Transform leftThigh;
    public Transform rightThigh;
    public Transform leftShin;
    public Transform rightShin;
    public Transform leftFoot;
    public Transform rightFoot;

    public Transform tail;

    [Header("Movement Animation")]
    public float walkSpeed = 2.5f;
    public float runSpeed = 5f;
    public float walkAmount = 1f;
    public float runAmount = 1.5f;

    [Header("Animation Strength")]
    [Range(0f, 2f)] public float bodySway = 1f;
    [Range(0f, 2f)] public float headSway = 1f;
    [Range(0f, 2f)] public float armStrength = 1f;
    [Range(0f, 2f)] public float legStrength = 1f;

    [Header("Limb Direction")]
    public float leftArmDirection = 1f;
    public float rightArmDirection = 1f;
    public float leftLegDirection = 1f;
    public float rightLegDirection = 1f;

    [Header("Attack Settings")]
    public float attackDuration = 1.05f;
    public float attackLean = 38f;
    public float attackArmSwing = 65f;
    public float attackJawOpen = 45f;

    [Header("Other Settings")]
    public bool autoFindBones = true;
    public bool loopAction = false;

    private Quaternion qHips, qSpine, qChest;
    private Quaternion qNeck, qHead, qJaw;

    private Quaternion qLArm, qRArm;
    private Quaternion qLForearm, qRForearm;

    private Quaternion qLThigh, qRThigh;
    private Quaternion qLShin, qRShin;
    private Quaternion qLFoot, qRFoot;
    private Quaternion qTail;

    private float actionTime;
    private bool isDead;

    void Awake()
    {
        if (autoFindBones)
            FindBones();

        StoreRestPose();
    }

    void OnEnable()
    {
        actionTime = 0f;
    }

    void LateUpdate()
    {
        if (isDead && motion != Motion.Death)
            return;

        actionTime += Time.deltaTime;

        ResetPose();

        float t = Time.time;

        switch (motion)
        {
            case Motion.Idle:
                AnimateIdle(t);
                break;

            case Motion.Search:
                AnimateSearch(t);
                break;

            case Motion.Walk:
                AnimateLocomotion(t, walkSpeed, walkAmount);
                break;

            case Motion.Run:
                AnimateLocomotion(t, runSpeed, runAmount);
                break;

            case Motion.Attack:
                AnimateAttack(actionTime);
                break;

            case Motion.Roar:
                AnimateRoar(actionTime);
                break;

            case Motion.Hit:
                AnimateHit(actionTime);
                break;

            case Motion.Death:
                AnimateDeath(actionTime);
                break;
        }
    }

    // PUBLIC METHODS FOR ENEMY AI

    public void SetMotion(Motion next)
    {
        if (isDead && next != Motion.Death)
            return;

        if (motion == next)
            return;

        motion = next;
        actionTime = 0f;
    }

    public void Idle() => SetMotion(Motion.Idle);
    public void Search() => SetMotion(Motion.Search);
    public void Walk() => SetMotion(Motion.Walk);
    public void Run() => SetMotion(Motion.Run);
    public void Attack() => SetMotion(Motion.Attack);
    public void Roar() => SetMotion(Motion.Roar);
    public void Hit() => SetMotion(Motion.Hit);

    public void Die()
    {
        isDead = true;
        SetMotion(Motion.Death);
    }

    // IDLE

    void AnimateIdle(float t)
    {
        float breathing = Mathf.Sin(t * 1.5f);

        Rotate(spine, qSpine,
            breathing * 2.5f * bodySway, 0, 0);

        Rotate(chest, qChest,
            breathing * 1.5f, 0, 0);

        Rotate(neck, qNeck,
            Mathf.Sin(t * 0.9f) * 2f, 0, 0);

        Rotate(head, qHead,
            Mathf.Sin(t * 0.8f) * 3f * headSway,
            Mathf.Sin(t * 0.55f) * 5f * headSway, 0);

        Rotate(jaw, qJaw,
            Mathf.Abs(Mathf.Sin(t * 0.7f)) * 2f, 0, 0);

        Rotate(leftUpperArm, qLArm,
            0, 0, -2f);

        Rotate(rightUpperArm, qRArm,
            0, 0, 2f);

        Rotate(tail, qTail,
            Mathf.Sin(t) * 4f,
            Mathf.Sin(t * 1.4f) * 8f, 0);
    }

    // SEARCH

    void AnimateSearch(float t)
    {
        AnimateIdle(t);

        float scan = Mathf.Sin(t * 1.2f);

        Rotate(head, qHead,
            -5f, scan * 28f, 0);

        Rotate(neck, qNeck,
            -4f, scan * 12f, 0);

        Rotate(chest, qChest,
            3f + Mathf.Sin(t * 1.4f) * 2f, 0, 0);
    }

    // WALK AND RUN

    void AnimateLocomotion(float t, float speed, float amount)
    {
        float phase = t * speed;

        float leftCycle = Mathf.Sin(phase);
        float rightCycle = Mathf.Sin(phase + Mathf.PI);

        float leftLeg = leftCycle * 35f *
            amount * legStrength * leftLegDirection;

        float rightLeg = rightCycle * 35f *
            amount * legStrength * rightLegDirection;

        float leftArm = rightCycle * 28f *
            amount * armStrength * leftArmDirection;

        float rightArm = leftCycle * 28f *
            amount * armStrength * rightArmDirection;

        // LEGS

        Rotate(leftThigh, qLThigh,
            leftLeg, 0, 0);

        Rotate(rightThigh, qRThigh,
            rightLeg, 0, 0);

        Rotate(leftShin, qLShin,
            Mathf.Max(0, -leftLeg) * 0.9f, 0, 0);

        Rotate(rightShin, qRShin,
            Mathf.Max(0, -rightLeg) * 0.9f, 0, 0);

        Rotate(leftFoot, qLFoot,
            -leftLeg * 0.35f, 0, 0);

        Rotate(rightFoot, qRFoot,
            -rightLeg * 0.35f, 0, 0);

        // ARMS

        Rotate(leftUpperArm, qLArm,
            leftArm, 0, -7f * amount);

        Rotate(rightUpperArm, qRArm,
            rightArm, 0, 7f * amount);

        Rotate(leftForearm, qLForearm,
            -20f * amount, 0, 0);

        Rotate(rightForearm, qRForearm,
            -20f * amount, 0, 0);

        // BODY

        Rotate(hips, qHips,
            Mathf.Sin(phase * 2f) * 4f * amount,
            Mathf.Sin(phase) * 3f * amount,
            Mathf.Sin(phase) * 2f * amount);

        Rotate(spine, qSpine,
            -7f + Mathf.Sin(phase * 2f) * 3f,
            0, 0);

        Rotate(chest, qChest,
            Mathf.Sin(phase * 2f) * 3f, 0, 0);

        Rotate(neck, qNeck,
            3f, 0, 0);

        Rotate(head, qHead,
            -8f + Mathf.Sin(phase) * 2f,
            Mathf.Sin(phase * 0.5f) * 4f * headSway, 0);

        Rotate(tail, qTail,
            Mathf.Sin(phase) * 12f * amount,
            Mathf.Sin(phase * 1.5f) * 15f * amount, 0);
    }

    // ATTACK

    void AnimateAttack(float t)
    {
        float windup = Mathf.Clamp01(t / 0.32f);
        float strike = Mathf.Clamp01((t - 0.32f) / 0.18f);
        float recover = Mathf.Clamp01((t - 0.50f) / 0.55f);

        windup = Smooth(windup);
        strike = Smooth(strike);
        recover = Smooth(recover);

        float lean;

        if (t < 0.32f)
            lean = Mathf.Lerp(0f, -24f, windup);
        else if (t < 0.50f)
            lean = Mathf.Lerp(-24f, attackLean, strike);
        else
            lean = Mathf.Lerp(attackLean, 0f, recover);

        float action = 1f - recover;

        Rotate(hips, qHips,
            lean * 0.25f, 0, 0);

        Rotate(spine, qSpine,
            lean, 0, 0);

        Rotate(chest, qChest,
            lean * 0.7f, 0, 0);

        Rotate(neck, qNeck,
            -lean * 0.45f, 0, 0);

        Rotate(head, qHead,
            -15f + lean * 0.4f, 0, 0);

        // Open jaw during the strike.
        float jawOpen = strike * attackJawOpen;

        if (t >= 0.50f)
            jawOpen = attackJawOpen * action;

        Rotate(jaw, qJaw,
            -jawOpen, 0, 0);

        // Both arms swing forward.
        float armSwing = Mathf.Lerp(
            -35f, attackArmSwing, strike
        ) * action;

        Rotate(leftUpperArm, qLArm,
            armSwing, 0, -25f * action);

        Rotate(rightUpperArm, qRArm,
            armSwing, 0, 25f * action);

        Rotate(leftForearm, qLForearm,
            -50f * action, 0, 0);

        Rotate(rightForearm, qRForearm,
            -50f * action, 0, 0);

        // Crouch before the attack.
        Rotate(leftThigh, qLThigh,
            -20f * windup * (1f - recover), 0, 0);

        Rotate(rightThigh, qRThigh,
            -20f * windup * (1f - recover), 0, 0);

        if (t >= attackDuration && !loopAction)
            SetMotion(Motion.Idle);
    }

    // ROAR

    void AnimateRoar(float t)
    {
        float rise = Smooth(Mathf.Clamp01(t / 0.35f));
        float shake = Mathf.Sin(t * 20f);

        float hold = 1f - Smooth(
            Mathf.Clamp01((t - 0.9f) / 0.45f)
        );

        Rotate(spine, qSpine,
            -15f * rise * hold, 0, 0);

        Rotate(chest, qChest,
            -22f * rise * hold, 0, 0);

        Rotate(neck, qNeck,
            22f * rise * hold, 0, 0);

        Rotate(head, qHead,
            28f * rise * hold + shake * 2f, 0, 0);

        Rotate(jaw, qJaw,
            -50f * rise * hold, 0, 0);

        Rotate(leftUpperArm, qLArm,
            -25f * rise * hold, 0, -18f);

        Rotate(rightUpperArm, qRArm,
            -25f * rise * hold, 0, 18f);

        if (t > 1.4f && !loopAction)
            SetMotion(Motion.Idle);
    }

    // HIT REACTION

    void AnimateHit(float t)
    {
        float reaction = Mathf.Exp(-t * 5f);

        Rotate(spine, qSpine,
            25f * reaction, 0, 0);

        Rotate(chest, qChest,
            12f * reaction, 0, 0);

        Rotate(head, qHead,
            -25f * reaction, 0, 0);

        Rotate(leftUpperArm, qLArm,
            30f * reaction, 0, -15f);

        Rotate(rightUpperArm, qRArm,
            30f * reaction, 0, 15f);

        if (t > 0.65f && !loopAction)
            SetMotion(Motion.Idle);
    }

    // DEATH

    void AnimateDeath(float t)
    {
        float fall = Smooth(Mathf.Clamp01(t / 1.4f));

        Rotate(hips, qHips,
            0, 0, -75f * fall);

        Rotate(spine, qSpine,
            35f * fall, 0, -12f * fall);

        Rotate(chest, qChest,
            25f * fall, 0, 0);

        Rotate(neck, qNeck,
            -20f * fall, 0, 0);

        Rotate(head, qHead,
            -40f * fall, 0, 15f * fall);

        Rotate(jaw, qJaw,
            -25f * fall, 0, 0);

        Rotate(leftUpperArm, qLArm,
            -55f * fall, 0, -30f * fall);

        Rotate(rightUpperArm, qRArm,
            -55f * fall, 0, 30f * fall);

        Rotate(leftThigh, qLThigh,
            25f * fall, 0, 0);

        Rotate(rightThigh, qRThigh,
            -20f * fall, 0, 0);
    }

    // HELPERS

    float Smooth(float value)
    {
        return value * value * (3f - 2f * value);
    }

    void Rotate(
        Transform bone,
        Quaternion rest,
        float x,
        float y,
        float z)
    {
        if (bone != null)
        {
            bone.localRotation =
                rest * Quaternion.Euler(x, y, z);
        }
    }

    void StoreRestPose()
    {
        qHips = GetRotation(hips);
        qSpine = GetRotation(spine);
        qChest = GetRotation(chest);
        qNeck = GetRotation(neck);
        qHead = GetRotation(head);
        qJaw = GetRotation(jaw);

        qLArm = GetRotation(leftUpperArm);
        qRArm = GetRotation(rightUpperArm);

        qLForearm = GetRotation(leftForearm);
        qRForearm = GetRotation(rightForearm);

        qLThigh = GetRotation(leftThigh);
        qRThigh = GetRotation(rightThigh);

        qLShin = GetRotation(leftShin);
        qRShin = GetRotation(rightShin);

        qLFoot = GetRotation(leftFoot);
        qRFoot = GetRotation(rightFoot);

        qTail = GetRotation(tail);
    }

    Quaternion GetRotation(Transform bone)
    {
        return bone != null
            ? bone.localRotation
            : Quaternion.identity;
    }

    void ResetPose()
    {
        Restore(hips, qHips);
        Restore(spine, qSpine);
        Restore(chest, qChest);
        Restore(neck, qNeck);
        Restore(head, qHead);
        Restore(jaw, qJaw);

        Restore(leftUpperArm, qLArm);
        Restore(rightUpperArm, qRArm);

        Restore(leftForearm, qLForearm);
        Restore(rightForearm, qRForearm);

        Restore(leftThigh, qLThigh);
        Restore(rightThigh, qRThigh);

        Restore(leftShin, qLShin);
        Restore(rightShin, qRShin);

        Restore(leftFoot, qLFoot);
        Restore(rightFoot, qRFoot);

        Restore(tail, qTail);
    }

    void Restore(Transform bone, Quaternion rest)
    {
        if (bone != null)
            bone.localRotation = rest;
    }

    // AUTOMATIC BONE FINDING

    void FindBones()
    {
        Transform[] all =
            GetComponentsInChildren<Transform>(true);

        hips = hips ?? FindBone(all, "hips", "pelvis");
        spine = spine ?? FindBone(all, "spine", "spine1");
        chest = chest ?? FindBone(all, "chest", "spine2");
        neck = neck ?? FindBone(all, "neck");
        head = head ?? FindBone(all, "head");
        jaw = jaw ?? FindBone(all, "jaw");

        leftUpperArm = leftUpperArm ??
            FindBone(all, "leftarm", "upperarm_l", "arm_l");

        rightUpperArm = rightUpperArm ??
            FindBone(all, "rightarm", "upperarm_r", "arm_r");

        leftForearm = leftForearm ??
            FindBone(all, "leftforearm", "lowerarm_l");

        rightForearm = rightForearm ??
            FindBone(all, "rightforearm", "lowerarm_r");

        leftThigh = leftThigh ??
            FindBone(all, "leftupleg", "thigh_l", "upperleg_l");

        rightThigh = rightThigh ??
            FindBone(all, "rightupleg", "thigh_r", "upperleg_r");

        leftShin = leftShin ??
            FindBone(all, "leftleg", "calf_l", "shin_l");

        rightShin = rightShin ??
            FindBone(all, "rightleg", "calf_r", "shin_r");

        leftFoot = leftFoot ??
            FindBone(all, "leftfoot", "foot_l");

        rightFoot = rightFoot ??
            FindBone(all, "rightfoot", "foot_r");

        tail = tail ?? FindBone(all, "tail");
    }

    Transform FindBone(
        Transform[] all,
        params string[] names)
    {
        foreach (Transform bone in all)
        {
            string boneName = bone.name
                .ToLowerInvariant()
                .Replace(" ", "")
                .Replace(":", "")
                .Replace(".", "");

            foreach (string name in names)
            {
                if (boneName == name)
                    return bone;
            }
        }

        return null;
    }
}

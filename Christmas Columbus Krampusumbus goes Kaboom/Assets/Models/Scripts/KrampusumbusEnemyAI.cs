using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// 3D enemy AI for Krampusumbus with patrol waypoints, player detection,
/// chasing, attacking, procedural animation hooks, and mesh-axis rotation.
/// Attach this script and a CharacterController to the same active root GameObject.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class KrampusumbusEnemyAI : MonoBehaviour
{
    private enum State
    {
        Patrol,
        Chase,
        Attack,
        Dead
    }

    [Header("References")]
    public Transform player;
    public string playerTag = "Player";
    public KrampusumbusProceduralAnimator creatureAnimation;
    [Tooltip("Assign the child mesh Transform whose own pivot/axis should rotate to face targets. Defaults to this Transform if left empty.")]
    public Transform modelMesh;
    public Transform[] patrolPoints;

    [Header("Detection & Movement")]
    [Min(0.5f)] public float detectionRange = 14f;
    [Min(0.1f)] public float losePlayerMultiplier = 1.4f;
    [Min(0f)] public float patrolSpeed = .0f;
    [Min(0f)] public float chaseSpeed = 10.2f;
    [Min(0f)] public float turnSpeed = 10f;
    [Min(0.1f)] public float waypointReachDistance = 0.8f;
    [Min(0.1f)] public float stopDistance = 1.6f;
    [Tooltip("Enable if the visible 3D model's front faces local -Z instead of local +Z.")]
    public bool modelFacesBackward = true;
    [Tooltip("Extra local Y rotation offset in degrees if the imported mesh forward axis is angled.")]
    public float meshYawOffset = 0f;

    [Header("Attack")]
    [Min(0.1f)] public float attackRange = 2.0f;
    [Min(0.05f)] public float attackCooldown = 1.5f;
    [Min(0f)] public float attackWindup = 0.25f;
    public UnityEvent onAttack;

    [Header("Grounding")]
    public float gravity = -20f;
    public float groundedStickForce = -2f;

    [Header("Debug")]
    public bool showDetectionGizmos = true;

    private CharacterController controller;
    private State state = State.Patrol;
    private int patrolIndex;
    private float verticalVelocity;
    private float nextAttackTime;
    private bool isWindingUp;
    private float windupTimer;
    private bool isDead;

    private Transform RotationTarget => modelMesh != null ? modelMesh : transform;

    private bool ControllerIsUsable =>
        controller != null &&
        controller.enabled &&
        controller.gameObject.activeInHierarchy &&
        isActiveAndEnabled;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();

        if (creatureAnimation == null)
            creatureAnimation = GetComponentInChildren<KrampusumbusProceduralAnimator>();

        if (modelMesh == null)
        {
            Renderer childRenderer = GetComponentInChildren<Renderer>();
            if (childRenderer != null)
                modelMesh = childRenderer.transform;
        }

        TryFindPlayer();
    }

    private void Start()
    {
        SetMotion(KrampusumbusProceduralAnimator.Motion.Idle);
        state = State.Patrol;
    }

    private void Update()
    {
        if (isDead || !isActiveAndEnabled)
            return;

        if (player == null)
            TryFindPlayer();

        float playerDistance = GetHorizontalDistance(player);
        float loseRange = Mathf.Max(detectionRange * losePlayerMultiplier, attackRange);

        if (state != State.Attack && !isWindingUp)
        {
            if (player != null && playerDistance <= detectionRange)
            {
                state = State.Chase;
            }
            else if (state == State.Chase && (player == null || playerDistance > loseRange))
            {
                state = State.Patrol;
            }
        }

        Vector3 horizontalMove = Vector3.zero;
        KrampusumbusProceduralAnimator.Motion desiredMotion = KrampusumbusProceduralAnimator.Motion.Idle;

        switch (state)
        {
            case State.Patrol:
                horizontalMove = UpdatePatrol(out desiredMotion);
                break;

            case State.Chase:
                horizontalMove = UpdateChaseAndAttack(playerDistance, out desiredMotion);
                break;

            case State.Attack:
                horizontalMove = UpdateAttackState(playerDistance, out desiredMotion);
                break;
        }

        SetMotion(desiredMotion);
        ApplyMovementAndGravity(horizontalMove);
    }

    private Vector3 UpdatePatrol(out KrampusumbusProceduralAnimator.Motion motion)
    {
        motion = KrampusumbusProceduralAnimator.Motion.Idle;

        if (patrolPoints == null || patrolPoints.Length == 0 || patrolSpeed <= 0f)
            return Vector3.zero;

        if (patrolIndex < 0 || patrolIndex >= patrolPoints.Length)
            patrolIndex = 0;

        Transform point = patrolPoints[patrolIndex];
        if (point == null)
        {
            AdvancePatrolIndex();
            return Vector3.zero;
        }

        Vector3 origin = RotationTarget.position;
        Vector3 toPoint = point.position - origin;
        toPoint.y = 0f;
        float distance = toPoint.magnitude;

        if (distance <= waypointReachDistance)
        {
            AdvancePatrolIndex();
            return Vector3.zero;
        }

        if (distance <= 0.0001f)
            return Vector3.zero;

        Vector3 dir = toPoint / distance;
        FaceDirectionOnMeshAxis(dir);

        float step = Mathf.Min(patrolSpeed * Time.deltaTime, distance);
        motion = KrampusumbusProceduralAnimator.Motion.Run;
        return dir * step;
    }

    private Vector3 UpdateChaseAndAttack(float playerDistance, out KrampusumbusProceduralAnimator.Motion motion)
    {
        motion = KrampusumbusProceduralAnimator.Motion.Idle;

        if (player == null)
        {
            state = State.Patrol;
            return Vector3.zero;
        }

        Vector3 origin = RotationTarget.position;
        Vector3 toPlayer = player.position - origin;
        toPlayer.y = 0f;
        float distance = toPlayer.magnitude;

        if (distance <= 0.0001f)
            return Vector3.zero;

        Vector3 dir = toPlayer / distance;
        FaceDirectionOnMeshAxis(dir);

        if (playerDistance <= attackRange && Time.time >= nextAttackTime)
        {
            StartAttack();
            motion = KrampusumbusProceduralAnimator.Motion.Attack;
            return Vector3.zero;
        }

        if (distance > stopDistance && chaseSpeed > 0f)
        {
            float maxStep = Mathf.Max(0f, distance - stopDistance);
            float step = Mathf.Min(chaseSpeed * Time.deltaTime, maxStep);
            motion = KrampusumbusProceduralAnimator.Motion.Run;
            return dir * step;
        }

        return Vector3.zero;
    }

    private Vector3 UpdateAttackState(float playerDistance, out KrampusumbusProceduralAnimator.Motion motion)
    {
        motion = KrampusumbusProceduralAnimator.Motion.Attack;

        if (player != null)
        {
            Vector3 toPlayer = player.position - RotationTarget.position;
            toPlayer.y = 0f;
            if (toPlayer.sqrMagnitude > 0.0001f)
                FaceDirectionOnMeshAxis(toPlayer.normalized);
        }

        if (isWindingUp)
        {
            windupTimer -= Time.deltaTime;
            if (windupTimer <= 0f)
            {
                isWindingUp = false;
                nextAttackTime = Time.time + attackCooldown;
                onAttack?.Invoke();
                state = player != null && playerDistance <= detectionRange
                    ? State.Chase
                    : State.Patrol;
                motion = KrampusumbusProceduralAnimator.Motion.Idle;
            }
            return Vector3.zero;
        }

        isWindingUp = false;
        state = State.Chase;
        motion = KrampusumbusProceduralAnimator.Motion.Idle;
        return Vector3.zero;
    }

    private void StartAttack()
    {
        state = State.Attack;

        if (attackWindup > 0f)
        {
            isWindingUp = true;
            windupTimer = attackWindup;
        }
        else
        {
            isWindingUp = false;
            nextAttackTime = Time.time + attackCooldown;
            onAttack?.Invoke();
            state = State.Chase;
        }
    }

    private void AdvancePatrolIndex()
    {
        if (patrolPoints != null && patrolPoints.Length > 0)
            patrolIndex = (patrolIndex + 1) % patrolPoints.Length;
    }

    private float GetHorizontalDistance(Transform target)
    {
        if (target == null)
            return Mathf.Infinity;

        Vector3 delta = target.position - RotationTarget.position;
        delta.y = 0f;
        return delta.magnitude;
    }

    private void TryFindPlayer()
    {
        if (player != null || string.IsNullOrEmpty(playerTag))
            return;

        GameObject found = GameObject.FindGameObjectWithTag(playerTag);
        if (found != null)
            player = found.transform;
    }

    private void FaceDirectionOnMeshAxis(Vector3 flatDirection)
    {
        flatDirection.y = 0f;
        if (flatDirection.sqrMagnitude < 0.0001f)
            return;

        Transform meshTransform = RotationTarget;
        Vector3 meshUp = meshTransform.up;
        Vector3 projectedForward = Vector3.ProjectOnPlane(
            modelFacesBackward ? -flatDirection : flatDirection,
            meshUp);

        if (projectedForward.sqrMagnitude < 0.0001f)
            return;

        Quaternion desiredWorldRotation = Quaternion.LookRotation(projectedForward.normalized, meshUp) *
                                          Quaternion.AngleAxis(meshYawOffset, Vector3.up);

        meshTransform.rotation = Quaternion.Slerp(
            meshTransform.rotation,
            desiredWorldRotation,
            turnSpeed * Time.deltaTime);
    }

    private void ApplyMovementAndGravity(Vector3 horizontalMove)
    {
        if (!ControllerIsUsable)
        {
            transform.position += horizontalMove;
            return;
        }

        if (controller.isGrounded && verticalVelocity < 0f)
            verticalVelocity = groundedStickForce;
        else
            verticalVelocity += gravity * Time.deltaTime;

        Vector3 totalMove = horizontalMove + Vector3.up * (verticalVelocity * Time.deltaTime);
        controller.Move(totalMove);
    }

    private void SetMotion(KrampusumbusProceduralAnimator.Motion nextMotion)
    {
        if (creatureAnimation == null)
            return;

        if (creatureAnimation.motion != nextMotion)
            creatureAnimation.SetMotion(nextMotion);
    }

    public void PlayHitReaction()
    {
        if (isDead || creatureAnimation == null)
            return;

        creatureAnimation.Hit();
    }

    public void Die()
    {
        if (isDead)
            return;

        isDead = true;
        isWindingUp = false;

        if (creatureAnimation != null)
            creatureAnimation.Die();

        if (controller != null)
            controller.enabled = false;
    }

    private void OnDrawGizmosSelected()
    {
        if (!showDetectionGizmos)
            return;

        Vector3 center = RotationTarget.position;

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(center, detectionRange);

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(center, attackRange);

        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(center, stopDistance);
    }
}

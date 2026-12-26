using System;
using UnityEngine;
using UnityEngine.AI;

public class DriverController : MonoBehaviour
{
    public Transform spawnPoint;
    public Transform oppositeSpawnPoint;
    public Transform windowPoint;
    public Transform lookTarget;
    public float moveSpeed = 2.2f;
    public float runAnimSpeedMultiplier = 1.9f;
    public float stopDistance = 0.25f;
    public float turnSpeed = 8f;
    public float facingYawOffset = 0f;

    public Action onArrivedAtWindow;
    public Action onReturnedToCar;

    public Animator animator;
    public NavMeshAgent agent;

    [System.Serializable]
    public class DriverVariant
    {
        public string label;
        public GameObject[] visualRoots;
        public Animator animator;
    }

    public DriverVariant[] driverVariants;

    private enum State
    {
        Hidden,
        Approaching,
        AtWindow,
        Returning
    }

    private State state = State.Hidden;
    private Transform activeSpawnPoint;

    void Awake()
    {
        if (agent == null)
            agent = GetComponent<NavMeshAgent>();
    }

    void Start()
    {
        if (agent != null)
        {
            agent.speed = moveSpeed;
            agent.stoppingDistance = stopDistance;
        }

        gameObject.SetActive(false);
    }

    public void SetModel(int index)
    {
        if (driverVariants == null || driverVariants.Length == 0)
            return;

        int targetIndex = Mathf.Clamp(index, 0, driverVariants.Length - 1);

        for (int i = 0; i < driverVariants.Length; i++)
        {
            DriverVariant variant = driverVariants[i];
            if (variant == null) continue;

            bool isActive = (i == targetIndex);

            if (variant.visualRoots != null)
            {
                for (int r = 0; r < variant.visualRoots.Length; r++)
                {
                    if (variant.visualRoots[r] != null)
                        variant.visualRoots[r].SetActive(isActive);
                }
            }

            if (variant.animator != null)
            {
                variant.animator.enabled = isActive;
                if (isActive)
                {
                    animator = variant.animator;
                    animator.applyRootMotion = false;
                    animator.speed = 1f;
                }
            }
        }
    }

    public void StartApproach()
    {
        StartApproach(false, 0f, false);
    }

    public void StartApproach(bool fromOppositeSide)
    {
        StartApproach(fromOppositeSide, 0f, false);
    }

    public void StartApproach(bool fromOppositeSide, float speedOverride, bool run)
    {
        activeSpawnPoint = (fromOppositeSide && oppositeSpawnPoint != null) ? oppositeSpawnPoint : spawnPoint;
        if (activeSpawnPoint == null || windowPoint == null) return;

        gameObject.SetActive(true);

        float targetSpeed = speedOverride > 0f ? speedOverride : moveSpeed;

        if (agent != null)
        {
            agent.speed = targetSpeed;
            agent.stoppingDistance = stopDistance;
            agent.updateRotation = true;
            agent.Warp(activeSpawnPoint.position);
            agent.isStopped = false;
            agent.SetDestination(windowPoint.position);
        }
        else
        {
            transform.position = activeSpawnPoint.position;
        }

        if (animator != null)
        {
            bool hasRunParam = HasBoolParameter(animator, "isRunning");
            if (run && hasRunParam)
            {
                animator.speed = 1f;
                animator.SetBool("isWalking", true);
                animator.SetBool("isRunning", true);
            }
            else
            {
                animator.speed = run ? runAnimSpeedMultiplier : 1f;
                animator.SetBool("isWalking", true);
                if (hasRunParam)
                    animator.SetBool("isRunning", false);
            }
        }

        state = State.Approaching;
    }

    public void StartReturn()
    {
        Transform target = activeSpawnPoint != null ? activeSpawnPoint : spawnPoint;
        if (target == null) return;

        if (agent != null)
        {
            agent.speed = moveSpeed;
            agent.updateRotation = true;
            agent.isStopped = false;
            agent.SetDestination(target.position);
        }

        if (animator != null)
        {
            animator.speed = 1f;
            animator.SetBool("isWalking", true);
            if (HasBoolParameter(animator, "isRunning"))
                animator.SetBool("isRunning", false);
        }

        state = State.Returning;
    }

    void Update()
    {
        if (state == State.AtWindow)
        {
            SmoothLookAtBooth();
            return;
        }

        if (agent == null || state == State.Hidden)
            return;

        if (agent.pathPending)
            return;

        if (agent.remainingDistance <= agent.stoppingDistance)
        {
            agent.isStopped = true;
            agent.updateRotation = false;
            agent.ResetPath();

            if (animator != null)
            {
                animator.speed = 1f;
                animator.SetBool("isWalking", false);
                if (HasBoolParameter(animator, "isRunning"))
                    animator.SetBool("isRunning", false);
            }

            if (state == State.Approaching)
            {
                state = State.AtWindow;
                onArrivedAtWindow?.Invoke();
            }
            else if (state == State.Returning)
            {
                state = State.Hidden;
                gameObject.SetActive(false);
                onReturnedToCar?.Invoke();
            }
        }
    }

    private bool HasBoolParameter(Animator targetAnimator, string paramName)
    {
        if (targetAnimator == null || targetAnimator.runtimeAnimatorController == null)
            return false;

        AnimatorControllerParameter[] parameters = targetAnimator.parameters;
        for (int i = 0; i < parameters.Length; i++)
        {
            if (parameters[i].type == AnimatorControllerParameterType.Bool && parameters[i].name == paramName)
                return true;
        }

        return false;
    }

    private void SmoothLookAtBooth()
    {
        Transform target = lookTarget != null ? lookTarget : (Camera.main != null ? Camera.main.transform : null);
        if (target == null) return;

        Vector3 dir = target.position - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude <= 0.0001f) return;

        Quaternion targetRot = Quaternion.LookRotation(dir) * Quaternion.Euler(0f, facingYawOffset, 0f);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * turnSpeed);
    }
}
using System;
using UnityEngine;
using UnityEngine.AI;

public class DriverController : MonoBehaviour
{
    public Transform spawnPoint;
    public Transform windowPoint;
    public float moveSpeed = 2.2f;
    public float stopDistance = 0.25f;

    public Action onArrivedAtWindow;
    public Action onReturnedToCar;

    public Animator animator;
    public NavMeshAgent agent;

    private enum State
    {
        Hidden,
        Approaching,
        AtWindow,
        Returning
    }

    private State state = State.Hidden;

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

    public void StartApproach()
    {
        if (spawnPoint == null || windowPoint == null) return;

        gameObject.SetActive(true);

        if (agent != null)
        {
            agent.speed = moveSpeed;
            agent.stoppingDistance = stopDistance;
            agent.Warp(spawnPoint.position);
            agent.isStopped = false;
            agent.SetDestination(windowPoint.position);
        }
        else
        {
            transform.position = spawnPoint.position;
        }

        if (animator != null)
            animator.SetBool("isWalking", true);

        state = State.Approaching;
    }

    public void StartReturn()
    {
        if (spawnPoint == null) return;

        if (agent != null)
        {
            agent.isStopped = false;
            agent.SetDestination(spawnPoint.position);
        }

        if (animator != null)
            animator.SetBool("isWalking", true);

        state = State.Returning;
    }

    void Update()
    {
        if (agent == null || state == State.Hidden || state == State.AtWindow)
            return;

        if (agent.pathPending)
            return;

        if (agent.remainingDistance <= agent.stoppingDistance)
        {
            agent.isStopped = true;
            agent.ResetPath();

            if (animator != null)
                animator.SetBool("isWalking", false);

            if (state == State.Approaching)
            {
                state = State.AtWindow;
                LookAtTarget(windowPoint.position);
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

    private void LookAtTarget(Vector3 target)
    {
        Vector3 dir = target - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.LookRotation(dir);
    }
}
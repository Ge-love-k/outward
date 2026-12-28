using System;
using UnityEngine;

public class CarController : MonoBehaviour
{
    public Transform spawnPoint;
    public Transform stopPoint;
    public Transform exitPoint;
    public Transform returnPoint;
    public Transform oppositeSpawnPoint;
    public Transform oppositeStopPoint;
    public Transform oppositeExitPoint;
    public float speed = 6f;

    public AudioSource engineAudio;
    public AudioClip engineStartClip;
    public float startDelay = 1.5f;
    public bool turnOffOnStop = true;
    public GameObject headlightsObject;

    public Action onArrived;
    public Action onExited;

    private enum State { Idle, MovingToStop, Waiting, Starting, Exiting, Reversing }
    private State state = State.Idle;
    private State nextStateAfterStart;
    private float startTimer;
    private Quaternion baseRotation;
    private bool hasBaseRotation;
    private Vector3 activeStopPosition;
    private Vector3 activeExitPosition;
    private Vector3 activeReturnPosition;

    void Awake()
    {
        baseRotation = transform.rotation;
        hasBaseRotation = true;
    }

    public void SetHeadlights(bool on)
    {
        if (headlightsObject != null)
            headlightsObject.SetActive(on);
    }

    public void StartArrival()
    {
        StartArrival(false);
    }

    public void StartArrival(bool fromOppositeSide)
    {
        if (!hasBaseRotation)
        {
            baseRotation = transform.rotation;
            hasBaseRotation = true;
        }

        Vector3 startPos;
        if (fromOppositeSide)
        {
            startPos = oppositeSpawnPoint != null ? oppositeSpawnPoint.position : exitPoint.position;
            activeStopPosition = oppositeStopPoint != null ? oppositeStopPoint.position : stopPoint.position;
            activeExitPosition = oppositeExitPoint != null ? oppositeExitPoint.position : spawnPoint.position;
            activeReturnPosition = startPos;
            transform.rotation = baseRotation * Quaternion.Euler(0f, 180f, 0f);
        }
        else
        {
            startPos = spawnPoint.position;
            activeStopPosition = stopPoint.position;
            activeExitPosition = exitPoint.position;
            activeReturnPosition = returnPoint != null ? returnPoint.position : spawnPoint.position;
            transform.rotation = baseRotation;
        }

        transform.position = startPos;
        gameObject.SetActive(true);
        state = State.MovingToStop;
        if (engineAudio) engineAudio.Play();
    }

    public void StartExit()
    {
        BeginDeparture(State.Exiting);
    }

    public void StartReverse()
    {
        BeginDeparture(State.Reversing);
    }

    public void ResetToIdle()
    {
        state = State.Idle;
        startTimer = 0f;
        if (engineAudio) engineAudio.Stop();
        gameObject.SetActive(false);
    }

    void BeginDeparture(State targetState)
    {
        nextStateAfterStart = targetState;

        if (engineAudio && engineStartClip != null)
        {
            engineAudio.Stop();
            engineAudio.PlayOneShot(engineStartClip);
            startTimer = startDelay;
            state = State.Starting;
        }
        else
        {
            state = targetState;
            if (engineAudio && !engineAudio.isPlaying) engineAudio.Play();
        }
    }

    void Update()
    {
        if (state == State.MovingToStop)
        {
            MoveTowards(activeStopPosition, () =>
            {
                state = State.Waiting;
                if (turnOffOnStop && engineAudio) engineAudio.Stop();
                onArrived?.Invoke();
            });
        }
        else if (state == State.Starting)
        {
            startTimer -= Time.deltaTime;
            if (startTimer <= 0f)
            {
                state = nextStateAfterStart;
                if (engineAudio) engineAudio.Play();
            }
        }
        else if (state == State.Exiting)
        {
            MoveTowards(activeExitPosition, () =>
            {
                state = State.Idle;
                if (engineAudio) engineAudio.Stop();
                gameObject.SetActive(false);
                onExited?.Invoke();
            });
        }
        else if (state == State.Reversing)
        {
            MoveTowards(activeReturnPosition, () =>
            {
                state = State.Idle;
                if (engineAudio) engineAudio.Stop();
                gameObject.SetActive(false);
                onExited?.Invoke();
            });
        }
    }

    void MoveTowards(Vector3 target, Action onDone)
    {
        transform.position = Vector3.MoveTowards(transform.position, target, speed * Time.deltaTime);
        if (Vector3.Distance(transform.position, target) < 0.05f)
            onDone?.Invoke();
    }
}
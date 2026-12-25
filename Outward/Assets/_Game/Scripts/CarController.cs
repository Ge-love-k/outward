using System;
using UnityEngine;

public class CarController : MonoBehaviour
{
    public Transform spawnPoint;
    public Transform stopPoint;
    public Transform exitPoint;
    public Transform returnPoint;
    public float speed = 6f;

    public AudioSource engineAudio;
    public AudioClip engineStartClip;
    public float startDelay = 1.5f;
    public bool turnOffOnStop = true;

    public Action onArrived;
    public Action onExited;

    private enum State { Idle, MovingToStop, Waiting, Starting, Exiting, Reversing }
    private State state = State.Idle;
    private State nextStateAfterStart;
    private float startTimer;

    public void StartArrival()
    {
        transform.position = spawnPoint.position;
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
            MoveTowards(stopPoint.position, () =>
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
            MoveTowards(exitPoint.position, () =>
            {
                state = State.Idle;
                if (engineAudio) engineAudio.Stop();
                gameObject.SetActive(false);
                onExited?.Invoke();
            });
        }
        else if (state == State.Reversing)
        {
            Vector3 backTarget = returnPoint != null ? returnPoint.position : spawnPoint.position;
            MoveTowards(backTarget, () =>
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
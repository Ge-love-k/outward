using System;
using UnityEngine;

public class CarController : MonoBehaviour
{
    public Transform spawnPoint;
    public Transform stopPoint;
    public Transform exitPoint;
    public float speed = 6f;

    public AudioSource engineAudio;

    public Action onArrived;
    public Action onExited;

    private enum State { Idle, MovingToStop, Waiting, Exiting }
    private State state = State.Idle;

    public void StartArrival()
    {
        transform.position = spawnPoint.position;
        transform.rotation = spawnPoint.rotation;
        gameObject.SetActive(true);
        state = State.MovingToStop;
        if (engineAudio) engineAudio.Play();
    }

    public void StartExit()
    {
        state = State.Exiting;
    }

    void Update()
    {
        if (state == State.MovingToStop)
        {
            MoveTowards(stopPoint.position, () =>
            {
                state = State.Waiting;
                onArrived?.Invoke();
            });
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
    }

    void MoveTowards(Vector3 target, Action onDone)
    {
        transform.position = Vector3.MoveTowards(transform.position, target, speed * Time.deltaTime);
        if (Vector3.Distance(transform.position, target) < 0.05f)
            onDone?.Invoke();
    }
}
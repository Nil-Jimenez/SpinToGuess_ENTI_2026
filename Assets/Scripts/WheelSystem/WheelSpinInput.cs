using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

public class WheelSpinInput : MonoBehaviour
{
    private enum Phase
    {
        Idle, Aiming, Returning
    }

    [Header("Referencias")]
    [SerializeField] private WheelController wheel;
    [SerializeField] private RoundManager roundManager;

    [Header("Tirar hacia atrás")]
    [SerializeField] private float pixelsForFullPull = 250f;
    [Range(0.05f, 0.5f)]
    [SerializeField] private float minPullToArm = 0.15f;
    [SerializeField] private float returnSpeed = 2.5f;

    [Header("Fuerza del golpe")]
    [SerializeField] private float minSwingSpeed = 500f;
    [SerializeField] private float maxSwingSpeed = 5000f;
    [SerializeField] private float speedWindow = 0.1f;
    [SerializeField] private bool invertSwing = false;
    [SerializeField] private float gamepadPixelsPerSecond = 4000f;

    [Header("Eventos")]
    public UnityEvent OnGrabStart;
    public UnityEvent OnGrabEnd;
    public UnityEvent<float> OnPullChanged;
    public UnityEvent<float> OnLaunch;

    private Phase phase = Phase.Idle;
    private float pull;
    private bool armed;
    private readonly Queue<Vector2> samples = new Queue<Vector2>();

    public void BeginGrab()
    {
        if (phase != Phase.Idle || wheel.IsSpinning)
        {
            return;
        }

        if (roundManager != null && !roundManager.CanSpin)
        {
            return;
        }

        phase = Phase.Aiming;
        pull = 0f;
        armed = false;
        samples.Clear();

        wheel.BeginAim();
        OnGrabStart?.Invoke();
        OnPullChanged?.Invoke(0f);
    }

    private void Update()
    {
        float dt = Time.deltaTime;

        if (dt <= 0f)
        {
            return;
        }

        if (phase == Phase.Aiming)
        {
            UpdateAiming(dt);
        }
        else if (phase == Phase.Returning)
        {
            UpdateReturning(dt);
        }
    }

    private void UpdateAiming(float dt)
    {
        if (CancelPressed())
        {
            phase = Phase.Returning;
            OnGrabEnd?.Invoke();
            return;
        }

        float swing = ReadSwing(dt);

        samples.Enqueue(new Vector2(Time.time, swing));

        while (samples.Count > 0 && Time.time - samples.Peek().x > speedWindow)
        {
            samples.Dequeue();
        }

        float newPull = pull - swing / pixelsForFullPull;

        if (armed && newPull <= 0f)
        {
            Launch(SwingSpeed());
            return;
        }

        pull = Mathf.Clamp01(newPull);

        if (pull >= minPullToArm)
        {
            armed = true;
        }

        wheel.SetPull(pull);
        OnPullChanged?.Invoke(pull);
    }

    private void UpdateReturning(float dt)
    {
        pull = Mathf.MoveTowards(pull, 0f, returnSpeed * dt);
        wheel.SetPull(pull);
        OnPullChanged?.Invoke(pull);

        if (pull <= 0f)
        {
            phase = Phase.Idle;
        }
    }

    private void Launch(float speed)
    {
        float power = Mathf.Clamp01(Mathf.InverseLerp(minSwingSpeed, maxSwingSpeed, speed));

        phase = Phase.Idle;
        pull = 0f;
        armed = false;

        wheel.SetPull(0f);
        OnPullChanged?.Invoke(0f);
        OnGrabEnd?.Invoke();
        OnLaunch?.Invoke(power);

        if (roundManager != null)
        {
            roundManager.RequestSpin(power);
        }
        else
        {
            wheel.SpinWheelWithPower(power);
        }
    }

    private float SwingSpeed()
    {
        float sum = 0f;

        foreach (Vector2 s in samples)
        {
            if (s.y > 0f)
            {
                sum += s.y;
            }
        }

        return sum / speedWindow;
    }

    private float ReadSwing(float dt)
    {
        float swing = 0f;

        if (Mouse.current != null)
        {
            swing += Mouse.current.delta.ReadValue().x;
        }

        if (Gamepad.current != null)
        {
            swing += Gamepad.current.rightStick.ReadValue().x * gamepadPixelsPerSecond * dt;
        }

        swing += Input.GetAxisRaw("Mouse Y") * 10f;

        return invertSwing ? -swing : swing;
    }

    private bool CancelPressed()
    {
        return (Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame) || (Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame);
    }

    private void OnDisable()
    {
        if (phase == Phase.Idle)
        {
            return;
        }

        phase = Phase.Idle;
        pull = 0f;

        if (wheel != null)
        {
            wheel.SetPull(0f);
        }
    }
}
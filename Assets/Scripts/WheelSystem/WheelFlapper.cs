using UnityEngine;

public class WheelFlapper : MonoBehaviour
{
    [Header("Muelle")]
    [SerializeField] private float restAngle = 0f;
    [SerializeField] private float maxBendAngle = -45f;
    [SerializeField] private float fuerzaMuelle = 22f;
    [SerializeField] private float rebote = 12f;

    [SerializeField] private float contactHalfAngle = 5f;
    [SerializeField] private float pinDetectionOffset = 0f;

    [Header("Audio")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip tickClip;

    private float angle;
    private float velocity;
    private float anglePerPin;
    private bool touchingPin;

    private void Awake()
    {
        angle = restAngle;
    }

    public void ConfigurePins(int pinCount)
    {
        anglePerPin = pinCount > 0 ? 360f / pinCount : 0f;
    }

    private void Update()
    {
        float dt = Time.deltaTime;

        if (dt <= 0f)
        {
            return;
        }

        float accel = -fuerzaMuelle * (angle - restAngle) * 20f;
        velocity += accel * dt;
        velocity *= Mathf.Exp(-rebote * dt);
        angle += velocity * dt;

        ApplyAngle();
    }

    public void SimulateStep(float wheelAngle, float spinProgress01)
    {
        if (anglePerPin <= 0f)
        {
            return;
        }

        float wrapped = (wheelAngle + anglePerPin * 0.5f + pinDetectionOffset) % anglePerPin;

        if (wrapped < 0f)
        {
            wrapped += anglePerPin;
        }

        float distToPointer = wrapped - anglePerPin * 0.5f;
        bool touchingNow = Mathf.Abs(distToPointer) <= contactHalfAngle;

        if (touchingNow)
        {
            if (!touchingPin)
            {
                PlayTick();
            }

            float brake = Mathf.SmoothStep(0.25f, 1f, spinProgress01);
            float t = Mathf.InverseLerp(-contactHalfAngle, contactHalfAngle, distToPointer);
            float pushed = Mathf.Lerp(restAngle, maxBendAngle * brake, t);

            if (pushed < angle)
            {
                angle = pushed;

                if (velocity > 0f)
                {
                    velocity = 0f;
                }
            }
        }
        else if (touchingPin)
        {
            velocity = Mathf.Min(velocity, -140f);
        }

        touchingPin = touchingNow;
        ApplyAngle();
    }

    private void ApplyAngle()
    {
        float maxBackSwing = Mathf.Abs(maxBendAngle) * 0.35f;

        angle = Mathf.Clamp(
            angle,
            maxBendAngle * 1.15f,
            restAngle + maxBackSwing);

        transform.localEulerAngles = new Vector3(0f, angle, 0f);
    }

    private void PlayTick()
    {
        if (audioSource == null || tickClip == null)
        {
            return;
        }

        audioSource.pitch = Random.Range(0.92f, 1.08f);
        audioSource.PlayOneShot(tickClip);
    }
}
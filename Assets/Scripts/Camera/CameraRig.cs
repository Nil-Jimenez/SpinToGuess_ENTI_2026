using System.Collections;
using UnityEngine;

public enum CameraShot
{
    Default,
    Wheel,
    Board
}

public class CameraRig : MonoBehaviour
{
    [SerializeField] private Transform cameraTransform;
    [SerializeField] private CameraMovement cameraMovement;
    [SerializeField] private Transform wheelAnchor;
    [SerializeField] private Transform boardAnchor;
    [SerializeField] private float transitionTime = 0.6f;

    private Vector3 defaultLocalPosition;
    private Quaternion defaultLocalRotation;
    private CameraShot targetShot = CameraShot.Default;
    private Coroutine routine;

    public CameraShot CurrentShot => targetShot;

    private void Awake()
    {
        defaultLocalPosition = cameraTransform.localPosition;
        defaultLocalRotation = cameraTransform.localRotation;
    }

    public void GoTo(CameraShot shot)
    {
        if (cameraMovement != null && cameraMovement.firstPersonMode) return;
        if (shot == targetShot) return;

        targetShot = shot;

        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(Transition(shot));
    }

    private IEnumerator Transition(CameraShot shot)
    {
        if (cameraMovement != null) cameraMovement.canMove = false;
        Cursor.visible = shot != CameraShot.Wheel;

        Vector3 startPosition = cameraTransform.position;
        Quaternion startRotation = cameraTransform.rotation;
        float t = 0f;

        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / Mathf.Max(0.01f, transitionTime);
            float k = Mathf.SmoothStep(0f, 1f, t);

            GetPose(shot, out Vector3 position, out Quaternion rotation);
            cameraTransform.SetPositionAndRotation(
                Vector3.Lerp(startPosition, position, k),
                Quaternion.Slerp(startRotation, rotation, k));

            yield return null;
        }

        if (shot == CameraShot.Default)
        {
            cameraTransform.localPosition = defaultLocalPosition;
            cameraTransform.localRotation = defaultLocalRotation;

            if (cameraMovement != null)
            {
                cameraMovement.ResetXrotation();
                cameraMovement.canMove = true;
            }
        }
        else
        {
            GetPose(shot, out Vector3 position, out Quaternion rotation);
            cameraTransform.SetPositionAndRotation(position, rotation);
        }

        routine = null;
    }

    private void GetPose(CameraShot shot, out Vector3 position, out Quaternion rotation)
    {
        switch (shot)
        {
            case CameraShot.Wheel when wheelAnchor != null:
                position = wheelAnchor.position;
                rotation = wheelAnchor.rotation;
                return;

            case CameraShot.Board when boardAnchor != null:
                position = boardAnchor.position;
                rotation = boardAnchor.rotation;
                return;
        }

        Transform parent = cameraTransform.parent;
        position = parent != null ? parent.TransformPoint(defaultLocalPosition) : defaultLocalPosition;
        rotation = parent != null ? parent.rotation * defaultLocalRotation : defaultLocalRotation;
    }
}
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

    [Header("Intro de la tienda")]
    [Tooltip("Posición y rotación de la cámara mientras enfoca la tienda")]
    [SerializeField] private Transform shopAnchor;
    [Tooltip("Punto al que mirará el jugador al pasar a primera persona")]
    [SerializeField] private Transform shopLookTarget;
    [Tooltip("Metros que avanza el jugador hacia Shop Look Target al entrar en primera persona")]
    [SerializeField, Min(0f)] private float shopTeleportDistance = 1f;
    [SerializeField] private float shopFocusTime = 1f;
    [SerializeField] private float shopHoldTime = 0.8f;
    [SerializeField] private float shopReturnTime = 0.8f;

    private Vector3 defaultLocalPosition;
    private Quaternion defaultLocalRotation;
    private CameraShot targetShot = CameraShot.Default;
    private Coroutine routine;

    public CameraShot CurrentShot => targetShot;
    public bool IsPlayingShopIntro { get; private set; }

    private void Awake()
    {
        defaultLocalPosition = cameraTransform.localPosition;
        defaultLocalRotation = cameraTransform.localRotation;
    }

    public void GoTo(CameraShot shot)
    {
        if (IsPlayingShopIntro) return;
        if (cameraMovement != null && cameraMovement.firstPersonMode) return;
        if (shot == targetShot) return;

        targetShot = shot;

        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(Transition(shot));
    }

    public void PlayShopIntro(System.Action onFinished)
    {
        if (routine != null) StopCoroutine(routine);
        routine = null;
        targetShot = CameraShot.Default;
        IsPlayingShopIntro = true;
        routine = StartCoroutine(ShopIntro(onFinished));
    }

    public void CancelShopIntro()
    {
        if (!IsPlayingShopIntro) return;

        if (routine != null) StopCoroutine(routine);
        routine = null;
        IsPlayingShopIntro = false;

        cameraTransform.localPosition = defaultLocalPosition;
        cameraMovement.ResetXrotation();
        cameraMovement.canMove = true;
        Cursor.visible = true;
    }

    private IEnumerator ShopIntro(System.Action onFinished)
    {
        cameraMovement.canMove = false;
        Cursor.visible = false;

        Vector3 lookPoint;
        if (shopLookTarget != null) lookPoint = shopLookTarget.position;
        else if (shopAnchor != null) lookPoint = shopAnchor.position + shopAnchor.forward * 2f;
        else lookPoint = cameraTransform.position + cameraTransform.forward * 2f;

        // 1. La cámara enfoca la tienda y se queda un momento
        if (shopAnchor != null)
        {
            IEnumerator focus = MoveCamera(shopAnchor.position, shopAnchor.rotation, shopFocusTime);
            while (focus.MoveNext()) yield return focus.Current;

            yield return new WaitForSecondsRealtime(shopHoldTime);
        }

        // 2. Va hasta donde estarán los ojos del jugador, mirando a la tienda
        if (cameraMovement.TryGetFirstPersonPose(defaultLocalPosition, lookPoint,
                shopTeleportDistance, out _, out Vector3 eye, out float yaw, out float pitch))
        {
            IEnumerator back = MoveCamera(eye, Quaternion.Euler(pitch, yaw, 0f), shopReturnTime);
            while (back.MoveNext()) yield return back.Current;
        }

        // Si se ha pausado durante la animación, esperamos para no bloquear el cursor en el menú
        while (Time.timeScale <= 0f) yield return null;

        // 3. Primera persona
        cameraTransform.localPosition = defaultLocalPosition;
        cameraMovement.EnterFirstPersonLookingAt(lookPoint, shopTeleportDistance);

        IsPlayingShopIntro = false;
        routine = null;
        onFinished?.Invoke();
    }

    private IEnumerator MoveCamera(Vector3 position, Quaternion rotation, float duration)
    {
        Vector3 startPosition = cameraTransform.position;
        Quaternion startRotation = cameraTransform.rotation;
        float t = 0f;

        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / Mathf.Max(0.01f, duration);
            float k = Mathf.SmoothStep(0f, 1f, t);

            cameraTransform.SetPositionAndRotation(
                Vector3.Lerp(startPosition, position, k),
                Quaternion.Slerp(startRotation, rotation, k));

            yield return null;
        }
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
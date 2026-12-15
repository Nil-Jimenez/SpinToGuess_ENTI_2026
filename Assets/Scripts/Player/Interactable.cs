using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(AudioSource))]
public class Interactable : MonoBehaviour
{
    Outline outline;
    private AudioSource audioSource;
    private bool isHovered;
    public bool isComodin = false;
    public string message;

    [SerializeField] private UnityEvent onInteraction;
    [SerializeField] private AudioClip hoverClip;
    [SerializeField] private GameObject Description;

    private void Awake()
    {
        outline = GetComponent<Outline>();
        audioSource = GetComponent<AudioSource>();
    }

    private void Start()
    {
        DisableOutline();
    }

    public void Interact()
    {
        onInteraction?.Invoke();
    }

    public void DisableOutline()
    {
        isHovered = false;

        if (outline != null)
        {
            outline.enabled = false;
        }
    }

    public void EnableOutLine()
    {
        if (isHovered)
        {
            return;
        }

        isHovered = true;

        if (outline != null)
        {
            outline.enabled = true;
        }

        PlayHoverSound();
    }

    public void AddListener(UnityAction action)
    {
        onInteraction ??= new UnityEvent();
        onInteraction.AddListener(action);
    }

    private void PlayHoverSound()
    {
        if (hoverClip != null && audioSource != null)
        {
            audioSource.PlayOneShot(hoverClip);
        }
    }
}
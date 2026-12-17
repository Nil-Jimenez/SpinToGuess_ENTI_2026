using System;
using UnityEngine;
using UnityEngine.Events;

public class Interactable : MonoBehaviour
{
    Outline outline;
    private AudioSource audioSource;
    private bool isHovered;

    public string message;

    public event Action Hovered;
    public event Action Unhovered;

    [SerializeField] private UnityEvent onInteraction;
    [SerializeField] private UnityEvent onHovered;
    [SerializeField] private AudioClip hoverClip;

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

    public void Hover()
    {
        onHovered?.Invoke();
    }


    public void DisableOutline()
    {
        bool wasHovered = isHovered;
        isHovered = false;

        if (outline != null)
        {
            outline.enabled = false;
        }

        if (wasHovered) Unhovered?.Invoke();
    }

    public void EnableOutLine()
    {
        if (isHovered)
        {
            Hover();
            return;
        }

        isHovered = true;

        if (outline != null)
        {
            outline.enabled = true;
        }

        PlayHoverSound();
        Hovered?.Invoke();
    }

    public void AddListener(UnityAction action)
    {
        onInteraction ??= new UnityEvent();
        onInteraction.AddListener(action);

        onHovered ??= new UnityEvent();
        onHovered.AddListener(action);
    }

   

    private void PlayHoverSound()
    {
        if (hoverClip != null && audioSource != null)
        {
            audioSource.PlayOneShot(hoverClip);
        }
    }
}
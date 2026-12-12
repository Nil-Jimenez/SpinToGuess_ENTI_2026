using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;

public class Interactable : MonoBehaviour
{

    Outline outline;
    public string message;


    [SerializeField] private UnityEvent onInteraction;

    void Start()
    {
        outline = GetComponent<Outline>();
        DisableOutline();
    }

 
    public void Interact()
    {
        onInteraction.Invoke();
    }

    public void DisableOutline()
    {
        if(outline != null)
        outline.enabled = false;
    }

    public void EnableOutLine()
    {
        if (outline != null)
        outline.enabled = true;
    }
    public void AddListener(UnityAction action)
    {
        if (onInteraction == null) onInteraction = new UnityEvent();
        onInteraction.AddListener(action);
    }
}
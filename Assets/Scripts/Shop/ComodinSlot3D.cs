using TMPro;
using UnityEngine;
using UnityEngine.Events;

public class ComodinSlot3D : MonoBehaviour
{
    [SerializeField] private PlayerInventory inventory;
    [SerializeField] private RoundManager roundManager;
    [SerializeField, Range(0, 2)] private int slotIndex;

    [Header("Visual")]
    [SerializeField] private GameObject visual;
    [SerializeField] private Renderer cubeRenderer;
    [SerializeField] private TMP_Text label;
    [SerializeField] private Interactable interactable;

    public UnityEvent OnUsed;

    private bool HasComodin => slotIndex < inventory.Comodines.Count;

    private void OnEnable()
    {
        inventory.Changed += Refresh;
        roundManager.RoundStarted += HandleRound;

        if (interactable != null)
        {
            interactable.Hovered += HandleHovered;
            interactable.Unhovered += HandleUnhovered;
        }
    }

    private void OnDisable()
    {
        inventory.Changed -= Refresh;
        roundManager.RoundStarted -= HandleRound;

        if (interactable != null)
        {
            interactable.Hovered -= HandleHovered;
            interactable.Unhovered -= HandleUnhovered;
        }
    }

    private void HandleHovered()
    {
        if (HasComodin && HUDController.instance != null)
            HUDController.instance.ShowComodinHover(inventory.Comodines[slotIndex].InfoText);
    }

    private void HandleUnhovered()
    {
        if (HUDController.instance != null) HUDController.instance.HideComodinHover();
    }

    private void Start() => Refresh();

    private void HandleRound(RoundContext context) => Refresh();

    private void Refresh()
    {
        visual.SetActive(HasComodin);
        if (interactable != null) interactable.DisableOutline();
        if (!HasComodin) return;

        Comodin comodin = inventory.Comodines[slotIndex];
        if (cubeRenderer != null) cubeRenderer.material.color = comodin.color;
        if (label != null) label.text = comodin.comodinName;
        if (interactable != null) interactable.message = $"Usar {comodin.comodinName}";
    }

    public void Use()
    {
        if (!HasComodin) return;

        int before = inventory.Comodines.Count;
        inventory.Use(slotIndex);
        if (inventory.Comodines.Count < before) OnUsed?.Invoke();
    }
}
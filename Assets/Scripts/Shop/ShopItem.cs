using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(Interactable))]
public class ShopItem : MonoBehaviour
{
    [SerializeField] private Renderer cubeRenderer;
    [SerializeField] private TMP_Text label;

    public UnityEvent OnBought;
    public UnityEvent OnDenied;

    public Comodin Comodin { get; private set; }
    public event Action<ShopItem> Clicked;

    private void OnEnable()
    {
        var interactable = GetComponent<Interactable>();
        interactable.Hovered += HandleHovered;
        interactable.Unhovered += HandleUnhovered;
    }

    private void OnDisable()
    {
        var interactable = GetComponent<Interactable>();
        interactable.Hovered -= HandleHovered;
        interactable.Unhovered -= HandleUnhovered;
    }

    private void HandleHovered()
    {
        if (Comodin != null && HUDController.instance != null)
            HUDController.instance.ShowComodinHover(Comodin.InfoText);
    }

    private void HandleUnhovered()
    {
        if (HUDController.instance != null) HUDController.instance.HideComodinHover();
    }

    public void Buy() => Clicked?.Invoke(this);

    public void SetComodin(Comodin comodin)
    {
        Comodin = comodin;
        var interactable = GetComponent<Interactable>();
        interactable.DisableOutline();
        gameObject.SetActive(comodin != null);
        if (comodin == null) return;

        interactable.message = $"Comprar {comodin.comodinName} ({comodin.price} €)";
        if (cubeRenderer != null) cubeRenderer.material.color = comodin.color;
        if (label != null) label.text = $"{comodin.comodinName}\n{comodin.price} €";
    }
}
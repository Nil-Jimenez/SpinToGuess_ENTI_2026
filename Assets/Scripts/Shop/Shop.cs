using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class Shop : MonoBehaviour
{
    [SerializeField] private PlayerInventory inventory;
    [SerializeField] private CameraMovement cameraMovement;
    [SerializeField] private CameraRig cameraRig;
    [SerializeField] private Interactable restockInteractable;
    [SerializeField] private HUDController hud;
    [SerializeField] private GameObject shopRoot;
    [SerializeField] private ShopItem[] items;
    [SerializeField] private List<Comodin> pool;

    [Header("Reglas")]
    [SerializeField, Min(1)] private int openEveryRounds = 1;
    [SerializeField] private int restockCost = 50;
    [SerializeField] private int restockCostIncrease = 25;

    [Header("Textos")]
    [SerializeField] private TMP_Text moneyText;
    [SerializeField] private TMP_Text restockText;
    [SerializeField] private TMP_Text messageText;
    [SerializeField] private GameObject messagePanel;

    private Coroutine messageRoutine;
    public event Action Closed;
    public event Action Opened;
    public event Action Restocked;

    public bool IsOpen { get; private set; }

    private bool isReady;   
    private int wins;
    private int restocks;
    private int CurrentRestockCost => restockCost + restocks * restockCostIncrease;

    private void Awake()
    {
        shopRoot.SetActive(false);
        HideMessage();
    }

    private void OnEnable()
    {
        foreach (var item in items) item.Clicked += Buy;
        inventory.Changed += RefreshTexts;
    }

    private void OnDisable()
    {
        foreach (var item in items) item.Clicked -= Buy;
        inventory.Changed -= RefreshTexts;
    }

    private void Update()
    {
        if (IsOpen && Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame) Restock();
    }

    public bool TryOpenAfterWin()
    {
        wins++;
        if (wins % openEveryRounds != 0) return false;
        Open();
        return true;
    }

    public void ResetRun() => wins = 0;

    public void Open()
    {
        IsOpen = true;
        isReady = false;
        restocks = 0;
        shopRoot.SetActive(true);
        Fill();
        Say("");
        RefreshTexts();
        hud.HideShopDescription();
        Debug.Log("Shop: Open ejecutado");
        Opened?.Invoke();

        if (cameraRig != null)
        {
            cameraRig.PlayShopIntro(() => isReady = true);
        }
        else
        {
            cameraMovement.onGame();
            cameraMovement.SetFirstPerson(true);
            isReady = true;
        }
    }

    public void Close()
    {
        if (!IsOpen) return;

        IsOpen = false;
        HideMessage();
        shopRoot.SetActive(false);

        if (HUDController.instance != null)
        {
            HUDController.instance.DisableInteractionText();
            HUDController.instance.HideComodinHover();
        }

        if (cameraRig != null) cameraRig.CancelShopIntro();
        cameraMovement.SetFirstPerson(false);
        Closed?.Invoke();
    }

    public void Restock()
    {
        if (!IsOpen || !isReady) return;
        if (!inventory.TrySpend(CurrentRestockCost))
        {
            Say("No tienes dinero para el restock");
            return;
        }
        restocks++;
        Fill();
        RefreshTexts();
    }

    private void Fill()
    {
        var bag = new List<Comodin>();
        foreach (var item in items)
        {
            if (bag.Count == 0) bag.AddRange(pool);
            if (bag.Count == 0) { item.SetComodin(null); continue; }

            int r = UnityEngine.Random.Range(0, bag.Count);
            item.SetComodin(bag[r]);
            bag.RemoveAt(r);
        }
    }

    private void Buy(ShopItem item)
    {
        Comodin comodin = item.Comodin;
        if (!IsOpen || !isReady || comodin == null) return;

        if (!inventory.TryBuy(comodin))
        {
            Say(inventory.IsFull ? "Inventario lleno" : "No tienes dinero");
            item.OnDenied?.Invoke();
            return;
        }

        Say($"Comprado: {comodin.comodinName}");
        item.OnBought?.Invoke();
        if (HUDController.instance != null) HUDController.instance.DisableInteractionText();
        item.SetComodin(null);
    }

    private void RefreshTexts()
    {
        if (moneyText != null) moneyText.text = $"{inventory.Money} €";
        if (restockInteractable != null) restockInteractable.message = $"Restock ({CurrentRestockCost} €)";
        if (restockText != null) restockText.text = $"Restock \n{CurrentRestockCost} €";
    }

    private void Say(string text)
    {
        if (messageRoutine != null)
        {
            StopCoroutine(messageRoutine);
        }

        if (messageText != null)
        {
            messageText.text = text;
        }

        bool hasMessage = !string.IsNullOrEmpty(text);

        if (messagePanel != null)
        {
            messagePanel.SetActive(hasMessage);
        }

        if (hasMessage)
        {
            messageRoutine = StartCoroutine(ClearMessage());
        }
    }

    private IEnumerator ClearMessage()
    {
        yield return new WaitForSeconds(3f);

        HideMessage();
        messageRoutine = null;
    }

    private void HideMessage()
    {
        if (messageText != null)
        {
            messageText.text = "";
        }

        if (messagePanel != null)
        {
            messagePanel.SetActive(false);
        }
    }

    public void PayDebt(int amount)
    {
        if (!IsOpen || !isReady) return;

        if (inventory.Debt <= 0)
        {
            Say("Ya no tienes deuda");
            return;
        }

        if (!inventory.PayDebt(amount))
        {
            Say("No tienes dinero suficiente");
            return;
        }

        if (inventory.Debt == 0)
        {
            Say("¡Deuda saldada!");
        }
        else
        {
            Say($"Deuda restante: {inventory.Debt} €");
        }
    }

    public void PayMaxDebt() => PayDebt(Mathf.Min(inventory.Money, inventory.Debt));
}
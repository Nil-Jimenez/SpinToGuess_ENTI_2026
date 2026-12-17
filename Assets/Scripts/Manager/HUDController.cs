using System.Collections;
using System.Security.Cryptography;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;

public class HUDController : MonoBehaviour
{
    public static HUDController instance;

    [Header("Referencias")]
    [SerializeField] private RoundManager roundManager;
    [SerializeField] private PlayerInventory inventory;

    [Header("Interaccion")]
    [SerializeField] private GameObject interactionPanel;
    [SerializeField] private TMP_Text interactionText;

    [Header("Descripcion de gajo")]
    [SerializeField] private GameObject shopDescriptionPanel;
    [SerializeField] private TMP_Text shopDescriptionText;

    [Header("Descripcion de comodin")]
    [SerializeField] private GameObject comodinDescriptionPanel;
    [SerializeField] private TMP_Text comodinDescriptionText;

    [Header("Comodin activo")]
    [SerializeField] private GameObject activeComodinPanel;
    [SerializeField] private TMP_Text activeComodinText;

    [Header("Mensajes de ronda")]
    [SerializeField] private GameObject messagePanel;
    [SerializeField] private TMP_Text messageText;
    [SerializeField] private float messageDuration = 5f;

    [Header("Marcadores")]
    [SerializeField] private TMP_Text moneyText;
    [SerializeField] private TMP_Text spinsText;
    [SerializeField] private TMP_Text debtText;

    private Color normalMoneyColor = Color.white;
    private Color negativeMoneyColor = Color.red;


    private string pinnedComodinText = "";
    private string hoverComodinText = "";

    private Coroutine messageRoutine;
    private RoundContext ctx;

    private GameObject InteractionRoot => interactionPanel != null ? interactionPanel : interactionText.gameObject;

    private void Awake()
    {
        instance = this;
    }

    private void Start()
    {
        DisableInteractionText();
        HideShopDescription();
        HideComodinDescription();
        ShowActiveComodin("");
        HideMessageText();
        UpdateDebt();
    }


    private void OnEnable()
    {
        if (roundManager != null)
        {
            roundManager.RoundStarted += OnRoundStarted;
            roundManager.Message += ShowMessage;
            roundManager.TileDescription += ShowShopDescription;
            roundManager.ComodinDescription += ShowComodinDescription;
            roundManager.ActiveComodinName += ShowActiveComodin;
            inventory.Changed += UpdateDebt;

        }
        
    }

    private void OnDisable()
    {
        if (roundManager != null)
        {
            roundManager.RoundStarted -= OnRoundStarted;
            roundManager.Message -= ShowMessage;
            roundManager.TileDescription -= ShowShopDescription;
            roundManager.ComodinDescription -= ShowComodinDescription;
            roundManager.ActiveComodinName -= ShowActiveComodin;
        }

        if (inventory != null) inventory.Changed -= UpdateDebt;
        UnsubscribeContext();
    }

    //Ronda
    private void OnRoundStarted(RoundContext newCtx)
    {
        UnsubscribeContext();

        ctx = newCtx;
        ctx.MoneyChanged += UpdateMoney;
        ctx.SpinsChanged += UpdateSpins;

        UpdateMoney(ctx.RoundMoney);
        UpdateSpins(ctx.SpinsLeft);
        HideMessageText();
        ShowComodinDescription("");
        ShowActiveComodin("");   
    }

    private void UnsubscribeContext()
    {
        if (ctx == null) return;
        ctx.MoneyChanged -= UpdateMoney;
        ctx.SpinsChanged -= UpdateSpins;
        ctx = null;
    }

    private void UpdateMoney(int money)
    {
        moneyText.text = $"{money} €";
        moneyText.color = money < 0 ? negativeMoneyColor : normalMoneyColor;
    }

    private void UpdateSpins(int spins) 
    {
        if(spinsText  != null)
        spinsText.text = spins.ToString();


    }




    private void UpdateDebt()
    {
        if(debtText != null)
        debtText.text = $"{inventory.Debt} €";
    } 


    //interaccion
    public void EnableInteractionText(string text)
    {
        interactionText.text = text;
        interactionText.gameObject.SetActive(true);
        InteractionRoot.SetActive(true);
    }

    public void DisableInteractionText()
    {
        InteractionRoot.SetActive(false);
    }

    //descripcion de gajo
    public void ShowShopDescription(string text)
    {
        if (shopDescriptionText != null) shopDescriptionText.text = text;
        if (shopDescriptionPanel != null) shopDescriptionPanel.SetActive(!string.IsNullOrEmpty(text));
    }

    public void HideShopDescription() => ShowShopDescription("");

    //descripcion de comodin
    public void ShowComodinDescription(string text)
    {
        pinnedComodinText = text ?? "";
        RefreshComodinDescription();
    }

    public void HideComodinDescription()
    {
        pinnedComodinText = "";
        hoverComodinText = "";
        RefreshComodinDescription();
    }

    public void ShowComodinHover(string text)
    {
        hoverComodinText = text ?? "";
        RefreshComodinDescription();
    }

    public void HideComodinHover()
    {
        hoverComodinText = "";
        RefreshComodinDescription();
    }

    private void RefreshComodinDescription()
    {
        string text = hoverComodinText != "" ? hoverComodinText : pinnedComodinText;
        if (comodinDescriptionText != null) comodinDescriptionText.text = text;
        if (comodinDescriptionPanel != null) comodinDescriptionPanel.SetActive(text != "");
    }

    //comodin activo 
    public void ShowActiveComodin(string comodinName)
    {
        if (activeComodinText != null) activeComodinText.text = comodinName;
        if (activeComodinPanel != null) activeComodinPanel.SetActive(!string.IsNullOrEmpty(comodinName));
    }

    //mensajes de ronda
    public void ShowMessage(string msg)
    {
        if (messageRoutine != null) StopCoroutine(messageRoutine);

        SetMessage(msg);
        messageRoutine = StartCoroutine(ClearMessage());
    }

    public void ShowMessageDescription(string text) => SetMessage(text);

    public void HideMessageText()
    {
        if (messageRoutine != null)
        {
            StopCoroutine(messageRoutine);
            messageRoutine = null;
        }

        SetMessage("");
    }


    private void SetMessage(string text)
    {
        if (messageText != null) messageText.text = text;
        if (messagePanel != null) messagePanel.SetActive(!string.IsNullOrEmpty(text));
    }

    private IEnumerator ClearMessage()
    {
        yield return new WaitForSeconds(messageDuration);
        messageRoutine = null;
        SetMessage("");
    }
}
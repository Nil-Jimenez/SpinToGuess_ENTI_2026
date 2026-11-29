using TMPro;
using UnityEngine;

public class HUDController : MonoBehaviour
{
    public static HUDController instance;

    [SerializeField] private RoundManager roundManager;
    [SerializeField] private TMP_Text interactionText;
    [SerializeField] private TMP_Text moneyText;
    [SerializeField] private TMP_Text spinsText;
    [SerializeField] private TMP_Text messageText;

    private RoundContext ctx;

    private void Awake()
    {
        instance = this;
    }

    private void OnEnable()
    {
        roundManager.RoundStarted += OnRoundStarted;
        roundManager.Message += ShowMessage;
    }

    private void OnDisable()
    {
        if (roundManager != null)
        {
            roundManager.RoundStarted -= OnRoundStarted;
            roundManager.Message -= ShowMessage;
        }
        UnsubscribeContext();
    }

    private void OnRoundStarted(RoundContext newCtx)
    {
        UnsubscribeContext();  

        ctx = newCtx;
        ctx.MoneyChanged += UpdateMoney;
        ctx.SpinsChanged += UpdateSpins;

        UpdateMoney(ctx.RoundMoney);  
        UpdateSpins(ctx.SpinsLeft);
        messageText.text = "";
    }

    private void UnsubscribeContext()
    {
        if (ctx == null) return;
        ctx.MoneyChanged -= UpdateMoney;
        ctx.SpinsChanged -= UpdateSpins;
        ctx = null;
    }

    private void UpdateMoney(int money) => moneyText.text = money + " €";
    private void UpdateSpins(int spins) => spinsText.text = spins.ToString();
    private void ShowMessage(string msg) => messageText.text = msg;

    public void EnableInteractionText(string text)
    {
        interactionText.text = text;
        interactionText.gameObject.SetActive(true);
    }

    public void DisableInteractionText()
    {
        interactionText.gameObject.SetActive(false);
    }
}
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Huecos de comodines durante la ronda: clic o teclas 1, 2, 3
public class ComodinBar : MonoBehaviour
{
    [SerializeField] private PlayerInventory inventory;
    [SerializeField] private RoundManager roundManager;
    [SerializeField] private Button[] buttons;

    private void Awake()
    {
        for (int i = 0; i < buttons.Length; i++)
        {
            int index = i;
            buttons[i].onClick.AddListener(() => inventory.Use(index));
        }
    }

    private void OnEnable()
    {
        inventory.Changed += Refresh;
        roundManager.StateChanged += HandleState;
        roundManager.RoundStarted += HandleRound;
    }

    private void OnDisable()
    {
        inventory.Changed -= Refresh;
        roundManager.StateChanged -= HandleState;
        roundManager.RoundStarted -= HandleRound;
    }

    private void Start() => Refresh();

    private void Update()
    {
        var k = Keyboard.current;
        if (k == null || Time.timeScale <= 0f) return;

        if (k.digit1Key.wasPressedThisFrame) inventory.Use(0);
        if (k.digit2Key.wasPressedThisFrame) inventory.Use(1);
        if (k.digit3Key.wasPressedThisFrame) inventory.Use(2);
    }

    private void HandleState(RoundManager.State state) => Refresh();
    private void HandleRound(RoundContext context) => Refresh();

    private void Refresh()
    {
        for (int i = 0; i < buttons.Length; i++)
        {
            bool has = i < inventory.Comodines.Count;
            buttons[i].interactable = has && roundManager.CurrentState == RoundManager.State.WaitingAction;

            var text = buttons[i].GetComponentInChildren<TMP_Text>();
            if (text != null) text.text = has ? inventory.Comodines[i].comodinName : "-";
        }
    }
}

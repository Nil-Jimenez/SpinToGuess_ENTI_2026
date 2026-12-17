using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;
using UnityEngine.UI;

public class RoundController : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private RoundManager roundManager;
    [SerializeField] private PhraseBoardView boardView;
    [SerializeField] private WheelSpinInput wheelInput;
    [SerializeField] private CameraRig cameraRig;
    [SerializeField] private CameraMovement cameraMovement;
    [SerializeField] private HUDController hud;
    [SerializeField] private GameObject panel;

    [SerializeField] private Shop shop;
    [SerializeField] private PlayerInventory inventory;
    [SerializeField] private TMP_Text remainingRoundsText;

    [Header("Paneles de letras")]
    [SerializeField] private GameObject consonantPanel;
    [SerializeField] private GameObject vowelPanel;

    [Header("Panel de consonantes")]
    [SerializeField] private bool autoOpenConsonantPanel = false;

    [Header("Fin de ronda")]
    [SerializeField, FormerlySerializedAs("resultPanel")] private GameObject winPanel;
    [SerializeField] private GameObject losePanel;
    [Header("Fin de partida")]
    [SerializeField] private GameObject finalWinPanel;
    [SerializeField] private GameObject finalLosePanel;
    [SerializeField] private float resultDelay = 1f;
    [SerializeField] private bool startNextRoundAutomatically = true;

    [Header("Camara")]
    [SerializeField] private float wheelCameraDelay = 0.8f;

    [Header("Resolver frase")]
    [SerializeField] private GameObject solvePanel;
    [SerializeField] private TMP_InputField solutionInput;

    [SerializeField, FormerlySerializedAs("resultText")] private TMP_Text winText;
    [SerializeField] private TMP_Text loseText;

    private bool solveOpen;

    public UnityEvent OnConsonantChoiceReady;
    public UnityEvent OnContinueAfterWin;
    public UnityEvent OnContinueAfterLoss;

    private bool consonantOpen;
    private bool vowelOpen;
    private bool resultOpen;
    private bool uiMode;
    private bool lastResultWon;

    private void OnEnable()
    {
        roundManager.StateChanged += HandleStateChanged;
        roundManager.RoundStarted += HandleRoundStarted;
        roundManager.RoundWon += HandleRoundWon;
        roundManager.RoundLost += HandleRoundLost;
        roundManager.GameFinished += HandleGameFinished;
        roundManager.VowelPurchased += HandleVowelPurchased;

        wheelInput.OnGrabStart.AddListener(HandleGrabStart);
        wheelInput.OnGrabEnd.AddListener(HandleGrabEnd);

        boardView.OnRevealFinished.AddListener(HandleRevealFinished);
        shop.Closed += HandleShopClosed;
    }

    private void OnDisable()
    {
        roundManager.StateChanged -= HandleStateChanged;
        roundManager.RoundStarted -= HandleRoundStarted;
        roundManager.RoundWon -= HandleRoundWon;
        roundManager.RoundLost -= HandleRoundLost;
        roundManager.GameFinished -= HandleGameFinished;
        roundManager.VowelPurchased -= HandleVowelPurchased;

        wheelInput.OnGrabStart.RemoveListener(HandleGrabStart);
        wheelInput.OnGrabEnd.RemoveListener(HandleGrabEnd);

        boardView.OnRevealFinished.RemoveListener(HandleRevealFinished);

        shop.Closed -= HandleShopClosed;
    }

    public void OpenVowelPanel()
    {
        if (vowelPanel == null || vowelOpen) return;
        if (!roundManager.BeginVowelPurchase()) return;

        vowelOpen = true;
        consonantPanel.SetActive(false);
        vowelPanel.SetActive(true);
        RefreshUiMode();

    }

    public void CloseVowelPanel()
    {
        if (!vowelOpen) return;

        roundManager.CancelVowelPurchase();

        vowelOpen = false;
        if (vowelPanel != null) vowelPanel.SetActive(false);

        if (consonantOpen && roundManager.CurrentState == RoundManager.State.ChoosingConsonant)
        {
            consonantPanel.SetActive(true);
        }

        RefreshUiMode();

    }

    private void HandleRoundStarted(RoundContext context)
    {
        StopAllCoroutines();
        resultOpen = false;
        HideResultPanels();
        ClosePanels();

        cameraRig.GoTo(CameraShot.Default);
        UpdateRemainingRounds();
    }

    private void UpdateRemainingRounds()
    {
        if (remainingRoundsText != null)
            remainingRoundsText.text = $"{roundManager.RemainingRounds}";
    }

    private void HandleStateChanged(RoundManager.State state)
    {
        switch (state)
        {
            case RoundManager.State.Spinning:
                CloseSolvePanel();
                StartCoroutine(GoToWheelAfterDelay());
                break;

            case RoundManager.State.ChoosingConsonant:
                cameraRig.GoTo(CameraShot.Default);

                if (autoOpenConsonantPanel) OpenConsonantPanel();
                else OnConsonantChoiceReady?.Invoke();
                break;

            case RoundManager.State.WaitingAction:
            case RoundManager.State.RoundOver:
                ClosePanels();
                RefreshCamera();
                break;
        }
    }

    private void HandleVowelPurchased()
    {
        CloseVowelPanel();
        RefreshCamera();
    }

    private void ClosePanels()
    {
        consonantOpen = false;
        vowelOpen = false;

        consonantPanel.SetActive(false);
        if (vowelPanel != null) vowelPanel.SetActive(false);
        solveOpen = false;
        if (solvePanel != null) solvePanel.SetActive(false);
        RefreshUiMode();
    }

    private IEnumerator GoToWheelAfterDelay()
    {
        yield return new WaitForSeconds(wheelCameraDelay);

        if (roundManager.CurrentState == RoundManager.State.Spinning)
        {
            cameraRig.GoTo(CameraShot.Wheel);
        }
    }

    private void HandleGrabStart()
    {
        hud.HideShopDescription();
        cameraMovement.onGrabWheel();

    }

    private void HandleGrabEnd()
    {
        StartCoroutine(CheckCameraAfterGrab());
    }

    private IEnumerator CheckCameraAfterGrab()
    {
        yield return null;

        if (roundManager.CurrentState != RoundManager.State.Spinning)
        {
            cameraMovement.onGrabWheelEnd();
            cameraRig.GoTo(CameraShot.Default);
        }
    }

    private void RefreshCamera()
    {
        cameraRig.GoTo(boardView.IsAnimating ? CameraShot.Board : CameraShot.Default);
    }

    private void HandleRevealFinished()
    {
        RoundManager.State state = roundManager.CurrentState;

        if (state == RoundManager.State.WaitingAction || state == RoundManager.State.RoundOver)
        {
            cameraRig.GoTo(CameraShot.Default);
        }
    }

    private void HandleRoundWon(int money)
    {
        int leftoverSpins = roundManager.LastLeftoverSpins;
        int extraMoney = roundManager.LastLeftoverBonus;

        string message =
            "¡Panel completado!\n" +
            $"Te han sobrado {leftoverSpins} giros\n" +
            $"Te llevas {extraMoney} € de dinero extra";

        StartCoroutine(ShowResult(message, true));
    }

    private void HandleRoundLost()
    {
        StartCoroutine(ShowResult("No has completado el panel\nTe has quedado sin giros", false));
    }

    private IEnumerator ShowResult(string text, bool won)
    {
        yield return new WaitUntil(() => !boardView.IsAnimating);
        yield return new WaitForSeconds(resultDelay);

        lastResultWon = won;

        TMP_Text label = won ? winText : loseText;
        if (label != null) label.text = text;

        HideResultPanels();
        GameObject resultPanel = won ? winPanel : losePanel;
        if (resultPanel != null) resultPanel.SetActive(true);
        resultOpen = true;
        RefreshUiMode();
    }



    private void HandleGameFinished()
    {
        UpdateRemainingRounds();
        StopAllCoroutines();
        HideResultPanels();
        ClosePanels();

        GameObject finalPanel = inventory.Debt <= 0 ? finalWinPanel : finalLosePanel;
        if (finalPanel != null) finalPanel.SetActive(true);

        resultOpen = true;
        RefreshUiMode();
    }

    public void RestartGame() => SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);

    private void HideResultPanels()
    {
        if (winPanel != null) winPanel.SetActive(false);
        if (losePanel != null) losePanel.SetActive(false);
    }

    private void HandleShopClosed() => roundManager.StartRound();

    public void OpenSolvePanel()
    {
        if (solveOpen || solvePanel == null) return;

        if (roundManager.CurrentState != RoundManager.State.WaitingAction) return;
        if (roundManager.SolveLocked)
        {
            hud.ShowMessage("Has fallado: gira la ruleta antes de volver a intentarlo");
            return;
        }

        solveOpen = true;
        solvePanel.SetActive(true);
        solutionInput.text = "";
        solutionInput.ActivateInputField();
        RefreshUiMode();
    }

    public void CloseSolvePanel()
    {
        if (!solveOpen) return;

        solveOpen = false;
        solvePanel.SetActive(false);
        RefreshUiMode();
    }

    public void SubmitSolution()
    {
        if (!solveOpen) return;

        roundManager.SubmitSolution(solutionInput.text);
        solutionInput.text = "";

        if (roundManager.SolveLocked) CloseSolvePanel();
        else if (solveOpen) solutionInput.ActivateInputField();
    }

    private void RefreshUiMode()
    {
        bool value = consonantOpen || vowelOpen || resultOpen || solveOpen;
        if (uiMode == value) return;

        uiMode = value;
        panel.SetActive(value);

        if (cameraMovement != null && cameraMovement.firstPersonMode)
        {
            if (value) cameraMovement.onUI();
            else cameraMovement.onGame();
        }
    }

    public void OpenConsonantPanel()
    {
        if (consonantOpen || roundManager.CurrentState != RoundManager.State.ChoosingConsonant) return;

        consonantOpen = true;
        consonantPanel.SetActive(true);
        RefreshUiMode();
    }

    public void CloseConsonantPanel()
    {
        if (!consonantOpen) return;

        consonantOpen = false;
        consonantPanel.SetActive(false);
        RefreshUiMode();
    }
}
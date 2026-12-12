using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public partial class RoundManager : MonoBehaviour
{
    public enum State { WaitingAction, Spinning, ChoosingConsonant, RoundOver }

    [Header("Referencias")]
    [SerializeField] private WheelController wheel;
    [SerializeField] private PhraseBoardView boardView;
    [SerializeField] private PhraseSet phraseSet;
    [Tooltip("Asset de Quiebra, lo usa el gajo Equilibrio")]
    [SerializeField] private WheelTile bankruptTile;

    [Header("Reglas de la ronda")]
    [SerializeField] private int spinsPerRound = 6;
    [SerializeField] private int difficulty = 1;
    [SerializeField] private int vowelCost = 100;
    [SerializeField] private int vowelCostIncrease = 50;
    [SerializeField] private int moneyPerLeftoverSpin = 100;

    [Header("Gajos especiales")]
    [SerializeField] private int[] streakValues = { 25, 50, 100 };
    [SerializeField] private int streakFailPenalty = 50;
    [SerializeField] private int insuranceSpins = 3;
    [SerializeField] private float extraSpinDelay = 1.2f;


    
    public RoundContext Context { get; private set; }
    public PhraseBoard Board { get; private set; }
    private State state;
    public State CurrentState
    {
        get => state;
        private set
        {
            if (state == value) return;
            state = value;
            StateChanged?.Invoke(value);
        }
    }

    public bool InStreak => inStreak;
    public int CurrentVowelCost => vowelCost + vowelsBought * vowelCostIncrease;

    public event Action<State> StateChanged;
    public event Action VowelPurchased;
    public event Action<RoundContext> RoundStarted;
    public event Action<int> RoundWon;
    public event Action RoundLost;
    public event Action<string> Message;

    private WheelTile currentTile;
    private int currentValue;
    private int insuranceSpinsLeft;
    private bool inStreak;
    private int vowelsBought;
    private bool vowelPaid;
    private int streakStep;
    private int streakPending;

    private readonly HashSet<string> usedPhrases = new HashSet<string>();

    private void OnEnable() { wheel.OnSpinFinished.AddListener(HandleSpinFinished); }
    private void OnDisable() { wheel.OnSpinFinished.RemoveListener(HandleSpinFinished); }

    private void Start()
    {
        StartRound();
    }


    public void StartRound()
    {
        wheel.RestoreLayout();

        Context = new RoundContext(spinsPerRound);
        insuranceSpinsLeft = 0;
        vowelsBought = 0;
        vowelPaid = false;
        inStreak = false;
        streakPending = 0;
        doubleValues = false;
        activeComodin = null;

        var entry = phraseSet.GetRandom(difficulty, usedPhrases);
        if (entry == null) 
        {
            usedPhrases.Clear();
            entry = phraseSet.GetRandom(difficulty, usedPhrases);
        }
        Board = new PhraseBoard(entry.text, entry.category);
        boardView.Show(Board);

        CurrentState = State.WaitingAction;
        RoundStarted?.Invoke(Context);
    }


    public bool CanSpin => Context != null && CurrentState == State.WaitingAction && Context.HasSpins;

    public void RequestSpin() => RequestSpin(1f);

    public void RequestSpin(float power)
    {
        if (CurrentState != State.WaitingAction || !Context.HasSpins) return;

        if (activeComodin == null) 
        {
            Context.UseSpin();
            if (doubleValues) wheel.ReplaceRandomTile(loseTurnTile);
        }
        CurrentState = State.Spinning;
        wheel.SpinWheelWithPower(power);
    }

    public void ChooseConsonant(char letter)
    {
        if (CurrentState != State.ChoosingConsonant) return;

        if (vowelPaid)
        {
            Message?.Invoke("Elige una vocal o cancela la compra");
            return;
        }

        if (!char.IsLetter(letter) || PhraseBoard.IsVowel(letter))
        {
            Message?.Invoke("Elige una consonante");
            return;
        }

        int found = Board.Guess(letter);
        if (found == -1)
        {
            Message?.Invoke("Letra repetida");
            return;
        }

        if (inStreak)
        {
            ResolveStreak(found);
            return;
        }

        ApplyTileResult(found);
        FinishAction();
    }

    public void ChooseConsonant(string letter)
    {
        if (!string.IsNullOrEmpty(letter)) ChooseConsonant(letter[0]);
    }

    public bool BeginVowelPurchase()
    {
        if (CurrentState != State.ChoosingConsonant || inStreak || vowelPaid) return false;

        if (currentTile == null || currentTile.type != TileType.Value)
        {
            Message?.Invoke("Solo puedes comprar vocales en un gajo de Valor");
            return false;
        }

        if (Context.RoundMoney < CurrentVowelCost)
        {
            Message?.Invoke("No tienes dinero");
            return false;
        }

        vowelPaid = true;   
        return true;
    }

    public void CancelVowelPurchase()
    {
        if (!vowelPaid) return;

        vowelPaid = false;

        if (!Board.HasHiddenConsonants)
        {
            Message?.Invoke("No quedan consonantes: pierdes la tirada");
            FinishAction();
        }
    }
    public void BuyVowel(char letter)
    {
        if (!vowelPaid || CurrentState != State.ChoosingConsonant) return;

        if (Context.RoundMoney < CurrentVowelCost)
        {
            Message?.Invoke("No tienes dinero");
            return;
        }

        int found = Board.Guess(letter);
        if (found == -1)
        {
            Message?.Invoke("Letra repetida");
            return;
        }

        Context.AddMoney(-CurrentVowelCost);  
        vowelPaid = false;
        vowelsBought++;
    }

    public void SubmitSolution(string text)
    {
        if (CurrentState != State.WaitingAction) return;

        if (Board.TrySolve(text))
            FinishAction();
        else
            Message?.Invoke("Incorrecto");
    }

    public void StandStreak()
    {
        if (CurrentState != State.ChoosingConsonant || !inStreak) return;

        CashStreak();
        FinishAction();
    }

    private void EnterChoosing()
    {
        if (Board.HasHiddenConsonants)
        {
            CurrentState = State.ChoosingConsonant;
            return;
        }

        bool canBuyVowel = !inStreak
            && currentTile != null && currentTile.type == TileType.Value
            && Board.HasHiddenVowels
            && Context.RoundMoney >= CurrentVowelCost;

        if (canBuyVowel)
        {
            Message?.Invoke("Solo quedan vocales: compra una");
            CurrentState = State.ChoosingConsonant;
            return;
        }

        Message?.Invoke("No puedes elegir letra: pierdes la tirada");
        if (inStreak) CashStreak();
        FinishAction();
    }
    private void HandleSpinFinished(WheelTile tile)
    {
        if (activeComodin != null)
        {
            StartCoroutine(ResolveComodinSpin(tile));
            return;
        }

        bool insured = insuranceSpinsLeft > 0;
        if (insured) insuranceSpinsLeft--;

        if (insured && tile != null && tile.type == TileType.Bankrupt)
        {
            tile = wheel.GetNextTileNot(wheel.LastWinningSlot, TileType.Bankrupt);
            Message?.Invoke("El seguro te salva de la Quiebra");
        }

        currentTile = tile;

        if (tile == null)
        {
            Message?.Invoke("Hueco vacío");
            FinishAction();
            return;
        }

        currentValue = tile.points * tile.multiplier;
        if (doubleValues && tile.type == TileType.Value) currentValue *= 2;

        switch (tile.type)
        {
            case TileType.Value:
            case TileType.X2:
            case TileType.DoubleOrHalf:
            case TileType.Balance:
                EnterChoosing();
                break;

            case TileType.Block:
                currentValue = wheel.SumTopValues(3) / 2;
                if (doubleValues) currentValue *= 2;
                Message?.Invoke($"Bloque: {currentValue} € por letra");
                EnterChoosing();
                break;

            case TileType.Streak:
                inStreak = true;
                streakStep = 0;
                streakPending = 0;
                Message?.Invoke("Racha: acierta para seguir o plántate");
                EnterChoosing();
                break;

            case TileType.Bankrupt:
                Context.SetRoundMoney(0);
                Message?.Invoke("¡Quiebra!");
                FinishAction();
                break;

            case TileType.LoseTurn:
                Message?.Invoke("Pierdes el turno");
                FinishAction();
                break;

            case TileType.Insurance:
                UseInsurance(tile);
                FinishAction();
                break;

            case TileType.LuckyVowel:
                PlayLuckyVowel(tile.points);
                FinishAction();
                break;

            case TileType.ExtraSpin:
                StartCoroutine(ExtraSpinRoutine());
                break;
        }
    }


    private void ApplyTileResult(int found)
    {
        bool hit = found > 0;

        switch (currentTile.type)
        {
            case TileType.Value:
            case TileType.Block:
                if (hit) Context.AddMoney(currentValue * found);
                else Message?.Invoke("Esa letra no está");
                break;

            case TileType.X2:
                if (hit) Context.SetRoundMoney(Context.RoundMoney * 2);
                else Message?.Invoke("Esa letra no está");
                break;

            case TileType.DoubleOrHalf:
                if (hit) Context.SetRoundMoney(Context.RoundMoney * 2);
                else
                {
                    Context.SetRoundMoney(Context.RoundMoney / 2);
                    Message?.Invoke("Fallas: pierdes la mitad");
                }
                break;

            case TileType.Balance:
                if (hit) Context.AddMoney(currentTile.points);

                if (wheel.ReplaceRandomTile(bankruptTile))
                    Message?.Invoke("Un gajo se ha convertido en Quiebra");
                break;
        }
    }


    private void ResolveStreak(int found)
    {
        if (found > 0)
        {
            int value = streakValues[Mathf.Min(streakStep, streakValues.Length - 1)];
            streakStep++;
            streakPending += value * found;

            if (Board.IsSolved || !Board.HasHiddenConsonants)
            {
                CashStreak();
                FinishAction();
                return;
            }

            Message?.Invoke($"Racha: {streakPending} € acumulados. ¿Sigues o te plantas?");
            return;
        }

        inStreak = false;
        streakPending = 0;
        LoseMoney(streakFailPenalty);
        Message?.Invoke($"Racha rota: pierdes lo acumulado y {streakFailPenalty} €");
        FinishAction();
    }

    private void CashStreak()
    {
        Context.AddMoney(streakPending);
        streakPending = 0;
        inStreak = false;
    }


    private void UseInsurance(WheelTile tile)
    {
        if (wheel.HasTileOfType(TileType.Bankrupt))
        {
            insuranceSpinsLeft = insuranceSpins;
            Message?.Invoke($"Seguro activo durante {insuranceSpins} tiradas");
        }
        else
        {
            LoseMoney(tile.points);
            Message?.Invoke($"No hay Quiebra: el seguro te cobra {tile.points} €");
        }
    }

    private void PlayLuckyVowel(int penaltyPerVowel)
    {
        var vowels = new List<char> { 'A', 'E', 'I', 'O', 'U' };
        int penalty = 0;

        for (int n = 0; n < 2; n++)
        {
            int r = UnityEngine.Random.Range(0, vowels.Count);
            char v = vowels[r];
            vowels.RemoveAt(r);

            if (Board.IsLetterShown(v)) penalty += penaltyPerVowel;
            else Board.Guess(v);
        }

        if (penalty > 0) LoseMoney(penalty);
        Message?.Invoke(penalty > 0 ? $"Vocal afortunada: -{penalty} € por vocales repetidas" : "Vocal afortunada");
    }

    private IEnumerator ExtraSpinRoutine()
    {
        Message?.Invoke("¡Tiro extra!");
        yield return new WaitForSeconds(extraSpinDelay);
        wheel.SpinWheelWithPower(UnityEngine.Random.Range(0.3f, 1f));
    }


    private void LoseMoney(int amount)
    {
        Context.SetRoundMoney(Mathf.Max(0, Context.RoundMoney - amount));
    }


    private void FinishAction()
    {
        if (Board.IsSolved)
        {
            CurrentState = State.RoundOver;
            Context.AddMoney(Context.SpinsLeft * moneyPerLeftoverSpin);
            RoundWon?.Invoke(Context.RoundMoney);
            return;
        }

        if (!Context.HasSpins)
        {
            CurrentState = State.RoundOver;
            RoundLost?.Invoke();
            return;
        }

        CurrentState = State.WaitingAction;
    }
}
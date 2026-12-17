using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;


public partial class RoundManager : MonoBehaviour
{
    public enum State { WaitingAction, Spinning, ChoosingConsonant, RoundOver }

    [SerializeField] private Light spotLight;
    [SerializeField] private AudioClip wrong;
    [SerializeField] private AudioClip correct;
    [SerializeField] private AudioSource audioSource;

    [SerializeField] private float duracion = 5f;

    private Color colorOriginal;
    private Coroutine flashActual;

    [Header("Referencias")]
    [SerializeField] private WheelController wheel;
    [SerializeField] private PhraseBoardView boardView;
    [SerializeField] private PhraseSet phraseSet;
    [SerializeField] private WheelTile bankruptTile;

    [Header("Reglas de la ronda")]
    [SerializeField, Min(1)] private int totalRounds = 5;
    [SerializeField] private int spinsPerRound = 6;
    [SerializeField] private int difficulty = 1;
    [SerializeField] private int vowelCost = 100;
    [SerializeField] private int vowelCostIncrease = 50;
    [SerializeField] private int moneyPerLeftoverSpin = 100;
    [SerializeField] private int bankruptPenalty = 200;
    [SerializeField] private int emptySlotPenalty = 50;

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
    public bool IsBuyingVowel => vowelPaid;
    public bool CanBuyVowel => CurrentState == State.ChoosingConsonant && !inStreak && !vowelPaid
        && currentTile != null && currentTile.type == TileType.Value
        && Board.HasHiddenVowels && Context.RoundMoney >= CurrentVowelCost;

    public event Action<State> StateChanged;
    public event Action VowelPurchased;
    public event Action<RoundContext> RoundStarted;
    public event Action<int> RoundWon;
    public event Action RoundLost;
    public event Action GameFinished;
    public event Action<string> Message;
    public event Action<string> TileDescription;

    private WheelTile currentTile;
    private int currentValue;
    private int insuranceSpinsLeft;
    private bool inStreak;
    private int vowelsBought;
    private bool vowelPaid;
    private int streakStep;
    private int streakPending;

    private int roundIndex;

    public int RoundNumber => roundIndex + 1;
    public int RemainingRounds => Mathf.Max(0, totalRounds - roundIndex);   
    private bool solveLocked;
    public bool SolveLocked => solveLocked;

    public int LastLeftoverSpins { get; private set; }
    public int LastLeftoverBonus { get; private set; }

    private string tileInfo = "";

    private readonly HashSet<string> usedPhrases = new HashSet<string>();

    private void OnEnable() { wheel.OnSpinFinished.AddListener(HandleSpinFinished); }
    private void OnDisable() { wheel.OnSpinFinished.RemoveListener(HandleSpinFinished); }

    private void Start()
    {
        if (spotLight == null)
            spotLight = GetComponent<Light>();
        colorOriginal = spotLight.color;

        StartRound();
    }


    public void StartRound()
    {
        
        if (roundIndex >= totalRounds)
        {
            GameFinished?.Invoke();
            return;
        }

        wheel.RestoreLayout();

        var settings = phraseSet.GetRound(roundIndex);
        int spins = settings != null ? settings.spins : spinsPerRound;
        int roundDifficulty = settings != null ? settings.difficulty : difficulty;

        Context = new RoundContext(spins);
        insuranceSpinsLeft = 0;
        vowelsBought = 0;
        vowelPaid = false;
        inStreak = false;
        streakPending = 0;
        doubleValues = false;
        solveLocked = false;
        comodinInsuranceLeft = 0;
        activeComodin = null;

        var entry = phraseSet.GetRandom(roundDifficulty, usedPhrases);
        if (entry == null)
        {
            usedPhrases.Clear();
            entry = phraseSet.GetRandom(roundDifficulty, usedPhrases);
        }
        Board = new PhraseBoard(entry.text, entry.category);
        boardView.Show(Board);

        CurrentState = State.WaitingAction;
        RoundStarted?.Invoke(Context);
    }

    private void IniciarFlash(Color color)
    {
        if (flashActual != null)
            StopCoroutine(flashActual);

        flashActual = StartCoroutine(FlashCoroutine(color));
    }

    private IEnumerator FlashCoroutine(Color color)
    {
        spotLight.color = color;
        if (spotLight.color == Color.red)
        {
            audioSource.PlayOneShot(wrong);
        }
        else if (spotLight.color == Color.green)
        {
            audioSource.PlayOneShot(correct);
        }
        yield return new WaitForSeconds(duracion);
        spotLight.color = colorOriginal;
        flashActual = null;
    }

    private void FlashResultado(bool acierto)
    {
        IniciarFlash(acierto ? Color.green : Color.red);
    }


    public void FlashRojo() => IniciarFlash(Color.red);
    public void FlashVerde() => IniciarFlash(Color.green);

    public bool CanSpin => Context != null && CurrentState == State.WaitingAction && Context.HasSpins;

    public void RequestSpin() => RequestSpin(1f);

    public void RequestSpin(float power)
    {
        if (CurrentState != State.WaitingAction || !Context.HasSpins) return;
        solveLocked = false;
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
            FlashRojo();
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

        if (!PhraseBoard.IsVowel(letter))
        {
            Message?.Invoke("Eso no es una vocal");
            return;
        }

        if (Context.RoundMoney < CurrentVowelCost)
        {
            Message?.Invoke("No tienes dinero");
            return;
        }

        int found = Board.Guess(letter);
        if (found == -1)
        {
            Message?.Invoke("Letra repetida");
            FlashRojo();
            return;
        }

        FlashResultado(found > 0);

        Context.AddMoney(-CurrentVowelCost);
        vowelPaid = false;
        vowelsBought++;

        if (found > 0)
        {
            Context.AddSpins(1);
            Message?.Invoke("Vocal acertada! +1 giro");
        }
        else
        {
            Message?.Invoke("Esa vocal no está");
        }

        FinishAction();
        VowelPurchased?.Invoke();
    }

    public void BuyVowel(string letter)
    {
        if (!string.IsNullOrEmpty(letter)) BuyVowel(letter[0]);
    }

    public void SubmitSolution(string text)
    {
        if (CurrentState != State.WaitingAction || solveLocked) return;

        if (string.IsNullOrWhiteSpace(text))
        {
            Message?.Invoke("Escribe la frase");
            return;
        }

        if (Board.TrySolve(text))
        {
            FlashVerde();
            FinishAction();
            return;
        }

        Message?.Invoke("Incorrecto: pierdes un giro");
        FlashRojo();
        Context.UseSpin();
        solveLocked = true;
        FinishAction();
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


    // control de resultados del gajo
    private void HandleSpinFinished(WheelTile tile)
    {
        if (activeComodin != null)
        {
            StartCoroutine(ResolveComodinSpin(tile));
            return;
        }

        
        if (tile == null)
        {
            ResolveEmptySlot();
            return;
        }

        bool insured = insuranceSpinsLeft > 0;
        if (insured) insuranceSpinsLeft--;

        bool comodinInsured = comodinInsuranceLeft > 0;
        if (comodinInsured)
        {
            comodinInsuranceLeft--;
            RefreshActiveComodins();
        }

        bool saveBankrupt = tile.type == TileType.Bankrupt && (insured || comodinInsured);
        bool saveLoseTurn = tile.type == TileType.LoseTurn && comodinInsured;

        if (saveBankrupt || saveLoseTurn)
        {
            WheelTile safe = NextSafeTile(wheel.LastWinningSlot, comodinInsured);

            if (safe != null)
            {
                tile = safe;
                Message?.Invoke(saveBankrupt
                    ? "El seguro te salva de la Bancarrota"
                    : "El seguro te salva de Perder Turno");
            }
        }

        currentTile = tile;

        currentValue = tile.points * tile.multiplier;
        if (doubleValues && tile.type == TileType.Value) currentValue *= 2;

        string desc = string.IsNullOrEmpty(tile.description)
            ? ""
            : tile.description.Replace("{value}", currentValue.ToString());
        TileDescription?.Invoke(desc == "" ? tile.tileName : $"{tile.tileName}\n{desc}");

        switch (tile.type)
        {
            case TileType.Value:
            case TileType.DoubleOrHalf:
                EnterChoosing();
                break;
            case TileType.Balance:
                EnterChoosing();
                break;

            case TileType.Streak:
                inStreak = true;
                streakStep = 0;
                streakPending = 0;
                EnterChoosing();
                break;

            case TileType.Bankrupt:
                GoBankrupt();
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

            case TileType.FreeComodin:
                GiveFreeComodin();
                FinishAction();
                break;

            case TileType.ExtraSpin:
                StartCoroutine(ExtraSpinRoutine());
                break;
            default:
                FinishAction();
                break;
        }
    }


    private void ResolveEmptySlot()
    {
        currentTile = null;

        int moneyBefore = Context.RoundMoney;
        LoseMoney(emptySlotPenalty);
        int lost = moneyBefore - Context.RoundMoney;

        Context.AddSpins(1);   

        string text = lost > 0 ? $"Hueco vacío: -{lost} €. Vuelve a tirar" : "Hueco vacío: vuelve a tirar";
        TileDescription?.Invoke($"Hueco vacío\nPierdes {emptySlotPenalty} €, pero no la tirada");
        Message?.Invoke(text);
        FlashRojo();
        FinishAction();
    }

    // aplica el resultado de un gajo de valor doble o mitad, o balance
    private void ApplyTileResult(int found)
    {
        bool hit = found > 0;
        FlashResultado(hit);

        switch (currentTile.type)
        {
            case TileType.Value:
                if (hit)
                {
                    int earned = currentValue * found;
                    Context.AddMoney(earned);

                    Message?.Invoke($"¡Correcto! +{earned} €");
                }
                else
                {
                    Message?.Invoke("Has fallado");
                }
                break;

            case TileType.DoubleOrHalf:
                if (hit)
                {
                    if (Context.RoundMoney > 0)
                        Context.SetRoundMoney(Context.RoundMoney * 2);

                    Message?.Invoke("¡Tu bote se duplica!");
                }
                else
                {
                    if (Context.RoundMoney > 0)
                        Context.SetRoundMoney(Context.RoundMoney / 2);

                    Message?.Invoke("Has fallado: tu bote se reduce a la mitad");
                }
                break;

            case TileType.Balance:
                if (hit)
                    Context.AddMoney(currentTile.points);

                if (wheel.ReplaceRandomTile(bankruptTile))
                    Message?.Invoke("Un gajo se ha convertido en Bancarrota");
                break;
        }
    }


    private void ResolveStreak(int found)
    {
        if (found > 0)
        {
            FlashVerde();
            int value = streakValues[Mathf.Min(streakStep, streakValues.Length - 1)];
            streakStep++;
            streakPending += value * found;

            if (Board.IsSolved || !Board.HasHiddenConsonants)
            {
                CashStreak();
                FinishAction();
                return;
            }

            Message?.Invoke($"Racha: {streakPending} € acumulados. ¿Sigues o te plantas? (Cancelar para plantarse)");
            return;
        }

        FlashRojo();
        inStreak = false;
        streakPending = 0;
        LoseMoney(streakFailPenalty);
        Message?.Invoke($"Racha rota: pierdes lo acumulado y {streakFailPenalty} €");
        FinishAction();
    }

    private void CashStreak()
    {
        Message?.Invoke($"Racha Terminada: {streakPending} € ganados!");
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
            Message?.Invoke($"No hay Bancarrota: el seguro te cobra {tile.points} €");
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
        if (Context.RoundMoney <= 0) return;
        Context.SetRoundMoney(Mathf.Max(0, Context.RoundMoney - amount));
    }

    private void GoBankrupt()
    {
        if (Context.RoundMoney > 0)
        {
            Context.SetRoundMoney(0);
            Message?.Invoke("¡Bancarrota!");
        }
        else if (Context.RoundMoney == 0)
        {
            Context.SetRoundMoney(-bankruptPenalty);
            Message?.Invoke($"¡Bancarrota sin dinero! Te endeudas {bankruptPenalty} €");
        }
        else
        {
            Message?.Invoke("¡Bancarrota! Ya estás endeudado");
        }
    }

    private void FinishAction()
    {
        if (Board.IsSolved)
        {
            CurrentState = State.RoundOver;

            LastLeftoverSpins = Context.SpinsLeft;
            LastLeftoverBonus = LastLeftoverSpins * moneyPerLeftoverSpin;

            Context.AddMoney(LastLeftoverBonus);

            RoundWon?.Invoke(Context.RoundMoney);
            roundIndex++;
            return;
        }

        if (!Context.HasSpins)
        {
            CurrentState = State.RoundOver;
            RoundLost?.Invoke();
            roundIndex++;   
            return;
        }

        CurrentState = State.WaitingAction;
    }

    public void AddDebugMoney(int amount)
    {
        if (Context == null || CurrentState == State.RoundOver)
        {
            return;
        }

        Context.AddMoney(amount);
        Message?.Invoke($"+{amount} € añadidos");
    }
}
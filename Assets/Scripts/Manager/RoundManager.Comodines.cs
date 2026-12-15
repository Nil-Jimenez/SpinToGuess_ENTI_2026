using System;
using System.Collections;
using UnityEngine;

public partial class RoundManager
{
    [Header("Comodines")]
    [SerializeField] private WheelTile loseTurnTile;

    [SerializeField] private float comodinResultDelay = 2f;

    public event Action<string> ComodinDescription;
    public event Action<string> ActiveComodinName;

    private bool doubleValues;
    private Comodin activeComodin;
    private WheelTile[] tilesBefore;
    private HalfSide[] sidesBefore;

    public bool UseComodin(Comodin comodin)
    {
        if (comodin == null || Context == null || activeComodin != null ||
            CurrentState != State.WaitingAction || wheel.IsSpinning) return false;

        if (comodin.type == ComodinType.LoseTurnX2)
        {
            if (doubleValues || loseTurnTile == null) return false;
            doubleValues = true;
            Message?.Invoke("Valores x2 durante este panel");
            ShowComodinInfo(comodin);
            ActiveComodinName?.Invoke(comodin.comodinName);
            StartCoroutine(HideComodinInfoAfterDelay());
            return true;
        }

        if (comodin.prizeTile == null || bankruptTile == null)
        {
            Debug.LogWarning("Falta Prize Tile en el comodín o Bankrupt Tile en RoundManager");
            return false;
        }

        activeComodin = comodin;
        TransformWheel(comodin);
        Message?.Invoke($"{comodin.comodinName}: ¡gira la ruleta!");
        ShowComodinInfo(comodin);   
        return true;
    }

    private void ShowComodinInfo(Comodin comodin)
    {
        string desc = comodin.description ?? "";
        ComodinDescription?.Invoke(desc == "" ? comodin.comodinName : $"{comodin.comodinName}\n{desc}");
    }

    private IEnumerator HideComodinInfoAfterDelay()
    {
        yield return new WaitForSeconds(comodinResultDelay);
        if (activeComodin == null) ComodinDescription?.Invoke("");
    }

    private void TransformWheel(Comodin comodin)
    {
        int count = wheel.slots.Length;
        int prizes = Mathf.Min(comodin.prizeSlots, count);
        tilesBefore = new WheelTile[count];
        sidesBefore = new HalfSide[count];

        for (int i = 0; i < count; i++)
        {
            tilesBefore[i] = wheel.slots[i].tile;
            sidesBefore[i] = wheel.slots[i].halfSide;

            bool prize = (i + 1) * prizes / count > i * prizes / count;
            SetTemporaryTile(i, prize ? comodin.prizeTile : bankruptTile, HalfSide.First);
        }
    }

    private void SetTemporaryTile(int index, WheelTile tile, HalfSide side)
    {
        wheel.slots[index].tile = tile;
        wheel.slots[index].halfSide = side;
        wheel.RefreshSlot(index);
    }

    private IEnumerator ResolveComodinSpin(WheelTile result)
    {
        Comodin comodin = activeComodin;

        if (result != comodin.prizeTile)
        {
            GoBankrupt();
        }
        else if (comodin.type == ComodinType.FiftyFifty)
        {
            if (Context.RoundMoney > 0) Context.SetRoundMoney(Context.RoundMoney * 2);
            Message?.Invoke("¡Bote x2!");
        }
        else if (comodin.type == ComodinType.TwentyFiveSeventyFive)
        {
            Board.RevealRandomVowels(3);
            Context.AddMoney(1000);
            Message?.Invoke("¡Vocales gratis y +1000 €!");
        }
        else
        {
            Board.RevealAll();
            Context.AddMoney(2000);
            Message?.Invoke("¡Panel completado y +2000 €!");
        }

        yield return new WaitForSeconds(comodinResultDelay);

        for (int i = 0; i < tilesBefore.Length; i++)
            SetTemporaryTile(i, tilesBefore[i], sidesBefore[i]);

        activeComodin = null;
        ComodinDescription?.Invoke("");
        FinishAction();
    }
}
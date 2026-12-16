using UnityEngine;

public enum ComodinType { FiftyFifty, TwentyFiveSeventyFive, AllOrNothing, LoseTurnX2, Insurance }

[CreateAssetMenu(menuName = "SpinToGuess/Comodin")]
public class Comodin : ScriptableObject
{
    public string comodinName;
    [TextArea] public string description;
    public ComodinType type;
    [Min(0)] public int price = 200;
    public Color color = Color.yellow;

    public WheelTile prizeTile;
    [Range(1, 24)] public int prizeSlots = 12;

    public string InfoText => string.IsNullOrEmpty(description) ? comodinName : $"{comodinName}\n{description}";
}
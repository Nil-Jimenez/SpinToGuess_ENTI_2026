using UnityEngine;

public enum TileType
{
    Value, Bankrupt, LoseTurn, X2, DoubleOrHalf, Balance, Block, Insurance, ExtraSpin, Streak, LuckyVowel    
}

[CreateAssetMenu(menuName = "SpinToGuess/Wheel Tile")]
public class WheelTile : ScriptableObject
{
    public string tileName;
    public TileType type = TileType.Value;
    public int points;
    public int multiplier = 1;
    [Min(0)] public int shopPrice = 100;
    [Min(0.1f)] public float slotSize = 1f;

    public GameObject tileVisualPrefab;
}

public enum HalfSide
{
    First, Second 
}

[System.Serializable]
public class WheelSlot
{
    public WheelTile tile;                    
    public HalfSide halfSide = HalfSide.First; 
}
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "SpinToGuess/Phrase Set")]
public class PhraseSet : ScriptableObject
{
    [System.Serializable]
    public class Entry
    {
        public string category;

        [TextArea]
        public string text;

        [Range(1, 5)]
        public int difficulty = 1;
    }

    public List<Entry> entries = new List<Entry>();

    public Entry GetRandom(int difficulty, HashSet<string> used = null)
    {
        var candidates = entries.FindAll(
            e => e.difficulty == difficulty &&
                 (used == null || !used.Contains(e.text)));

        if (candidates.Count == 0)
        {
            candidates = entries.FindAll(
                e => used == null || !used.Contains(e.text));
        }

        if (candidates.Count == 0)
        {
            return null;
        }

        Entry chosen = candidates[Random.Range(0, candidates.Count)];
        used?.Add(chosen.text);

        return chosen;
    }

    [System.Serializable]
    public class RoundSettings
    {
        [Range(1, 5)] public int difficulty = 1;
        [Min(1)] public int spins = 6;
    }

    public List<RoundSettings> rounds = new List<RoundSettings>();

    public RoundSettings GetRound(int index)
    {
        if (rounds.Count == 0) return null;
        return rounds[Mathf.Clamp(index, 0, rounds.Count - 1)];
    }
}

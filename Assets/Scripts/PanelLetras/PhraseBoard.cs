using System;
using System.Collections.Generic;
using UnityEngine;

public class PhraseBoard
{
    public string Category { get; private set; }
    public string Original { get; private set; }
    public int Length => keys.Length;
    public bool IsSolved { get; private set; }
    public int HiddenLetterCount { get; private set; }
    public bool HasHiddenConsonants => HasHidden(false);
    public bool HasHiddenVowels => HasHidden(true);

  
    public event Action<int> LetterRevealed;
    public event Action Solved;

    private readonly char[] keys;
    private readonly bool[] revealed;
    private readonly HashSet<char> guessed = new HashSet<char>();

    private const string Vowels = "AEIOU";

    public PhraseBoard(string phrase, string category = "")
    {
        Original = phrase;
        Category = category;
        keys = new char[phrase.Length];
        revealed = new bool[phrase.Length];

        for (int i = 0; i < phrase.Length; i++)
        {
            if (char.IsLetter(phrase[i]))
            {
                keys[i] = Normalize(phrase[i]);
                HiddenLetterCount++;
            }
            else
            {
                keys[i] = '\0';
                revealed[i] = true;
            }
        }
    }

    public char CharAt(int i) => char.ToUpperInvariant(Original[i]);

    public bool IsLetterAt(int i) => keys[i] != '\0';

    public bool IsRevealed(int i) => revealed[i];

    public bool WasGuessed(char letter) => guessed.Contains(Normalize(letter));

    private bool HasHidden(bool vowels)
    {
        for (int i = 0; i < keys.Length; i++)
        {
            if (keys[i] != '\0' && !revealed[i] && IsVowel(keys[i]) == vowels)
            {
                return true;
            }
        }

        return false;
    }
    public bool IsLetterShown(char letter)
    {
        char key = Normalize(letter);

        for (int i = 0; i < keys.Length; i++)
        {
            if (keys[i] == key && revealed[i])
            {
                return true;
            }
        }

        return false;
    }

    public static bool IsVowel(char c) => Vowels.IndexOf(Normalize(c)) >= 0;

    public int Guess(char letter)
    {
        if (!char.IsLetter(letter))
        {
            return -1;
        }

        char key = Normalize(letter);

        if (!guessed.Add(key))
        {
            return -1;
        }

        int count = 0;

        for (int i = 0; i < keys.Length; i++)
        {
            if (keys[i] == key && !revealed[i])
            {
                Reveal(i);
                count++;
            }
        }

        CheckSolved();
        return count;
    }

    public bool TrySolve(string attempt)
    {
        var a = new List<char>();

        foreach (char c in attempt)
        {
            if (char.IsLetter(c))
            {
                a.Add(Normalize(c));
            }
        }

        var b = new List<char>();

        foreach (char k in keys)
        {
            if (k != '\0')
            {
                b.Add(k);
            }
        }

        if (a.Count != b.Count)
        {
            return false;
        }

        for (int i = 0; i < a.Count; i++)
        {
            if (a[i] != b[i])
            {
                return false;
            }
        }

        RevealAll();
        return true;
    }

    public List<char> RevealRandomVowels(int count)
    {
        var available = new List<char>();

        foreach (char v in Vowels)
        {
            if (guessed.Contains(v))
            {
                continue;
            }

            if (Array.IndexOf(keys, v) >= 0)
            {
                available.Add(v);
            }
        }

        var result = new List<char>();

        while (result.Count < count && available.Count > 0)
        {
            int r = UnityEngine.Random.Range(0, available.Count);
            char v = available[r];

            available.RemoveAt(r);
            Guess(v);
            result.Add(v);
        }

        return result;
    }

    public void RevealAll()
    {
        for (int i = 0; i < keys.Length; i++)
        {
            if (!revealed[i])
            {
                Reveal(i);
            }
        }

        CheckSolved();
    }

    private void Reveal(int i)
    {
        revealed[i] = true;
        HiddenLetterCount--;
        LetterRevealed?.Invoke(i);

    }

    private void CheckSolved()
    {
        if (IsSolved || HiddenLetterCount > 0)
        {
            return;
        }

        IsSolved = true;
        Solved?.Invoke();
    }

    public static char Normalize(char c)
    {
        c = char.ToUpperInvariant(c);

        switch (c)
        {
            case 'Á':
            case 'À':
            case 'Ä':
            case 'Â':
                return 'A';
            case 'É':
            case 'È':
            case 'Ë':
            case 'Ê':
                return 'E';
            case 'Í':
            case 'Ì':
            case 'Ï':
            case 'Î':
                return 'I';
            case 'Ó':
            case 'Ò':
            case 'Ö':
            case 'Ô':
                return 'O';
            case 'Ú':
            case 'Ù':
            case 'Ü':
            case 'Û':
                return 'U';
            case 'Ç':
                return 'C';
            default:
                return c;
        }
    }
}
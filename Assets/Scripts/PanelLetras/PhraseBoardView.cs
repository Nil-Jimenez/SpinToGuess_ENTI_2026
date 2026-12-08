using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

public class PhraseBoardView : MonoBehaviour
{
    [Header("Cuadrícula")]
    [SerializeField] private Transform gridRoot;
    [SerializeField] private int rows = 4;
    [SerializeField] private int columns = 14;
    [SerializeField] private Vector2 cellSize = new Vector2(0.3f, 0.4f);

    [Header("Prefabs")]
    [SerializeField] private PhraseCell cellPrefab;
    [Tooltip("Casilla apagada para los huecos sin letra (opcional)")]
    [SerializeField] private GameObject emptyCellPrefab;

    [Header("Revelado")]
    [SerializeField] private float revealDelay = 0.35f;
    [SerializeField] private float startDelay = 0.35f;
    [SerializeField] private TMP_Text categoryLabel;

    public UnityEvent OnRevealFinished;

    private PhraseBoard board;
    private PhraseCell[] cellByIndex;
    private readonly List<GameObject> spawned = new List<GameObject>();
    private readonly Queue<int> revealQueue = new Queue<int>();
    private Coroutine revealRoutine;

    public bool IsAnimating => revealRoutine != null;

    public void Show(PhraseBoard newBoard)
    {
        Clear();
        board = newBoard;
        board.LetterRevealed += OnLetterRevealed;

        if (categoryLabel != null)
        {
            categoryLabel.text = board.Category;
        }

        cellByIndex = new PhraseCell[board.Length];
        var used = new bool[rows * 2 + 64, columns];

        List<List<Vector2Int>> lines = BuildLines(board.Original);

        if (lines.Count > rows)
        {
            Debug.LogWarning($"La frase necesita {lines.Count} filas pero el panel solo tiene {rows}.");
        }

        int firstRow = Mathf.Max(0, (rows - lines.Count) / 2);

        for (int l = 0; l < lines.Count; l++)
        {
            int row = firstRow + l;
            int totalChars = lines[l].Count - 1;

            foreach (var w in lines[l])
            {
                totalChars += w.y;
            }

            int col = Mathf.Max(0, (columns - totalChars) / 2);

            foreach (var word in lines[l])
            {
                for (int k = 0; k < word.y; k++)
                {
                    int idx = word.x + k;
                    PhraseCell cell = Instantiate(cellPrefab, gridRoot);

                    cell.transform.localPosition = CellPosition(row, col);
                    cell.Setup(board.CharAt(idx), board.IsRevealed(idx));

                    cellByIndex[idx] = cell;
                    spawned.Add(cell.gameObject);

                    if (row < used.GetLength(0))
                    {
                        used[row, col] = true;
                    }

                    col++;
                }

                col++;
            }
        }

        if (emptyCellPrefab != null)
        {
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < columns; c++)
                {
                    if (used[r, c])
                    {
                        continue;
                    }

                    GameObject empty = Instantiate(emptyCellPrefab, gridRoot);
                    empty.transform.localPosition = CellPosition(r, c);
                    spawned.Add(empty);
                }
            }
        }
    }

    private List<List<Vector2Int>> BuildLines(string text)
    {
        var lines = new List<List<Vector2Int>>();
        var current = new List<Vector2Int>();
        int currentLength = 0;
        int i = 0;

        while (i < text.Length)
        {
            while (i < text.Length && text[i] == ' ')
            {
                i++;
            }

            if (i >= text.Length)
            {
                break;
            }

            int start = i;

            while (i < text.Length && text[i] != ' ')
            {
                i++;
            }

            int length = i - start;
            int needed = current.Count == 0 ? length : currentLength + 1 + length;

            if (current.Count > 0 && needed > columns)
            {
                lines.Add(current);
                current = new List<Vector2Int>();
                currentLength = 0;
                needed = length;
            }

            current.Add(new Vector2Int(start, length));
            currentLength = needed;
        }

        if (current.Count > 0)
        {
            lines.Add(current);
        }

        return lines;
    }

    private Vector3 CellPosition(int row, int col)
    {
        float x = (col - (columns - 1) * 0.5f) * cellSize.x;
        float y = -(row - (rows - 1) * 0.5f) * cellSize.y;

        return new Vector3(x, y, 0f);
    }

    private void OnLetterRevealed(int index)
    {
        revealQueue.Enqueue(index);

        if (revealRoutine == null)
        {
            revealRoutine = StartCoroutine(RevealRoutine());
        }
    }

    private IEnumerator RevealRoutine()
    {
        yield return new WaitForSeconds(startDelay);

        while (revealQueue.Count > 0)
        {
            int idx = revealQueue.Dequeue();

            if (cellByIndex[idx] != null)
            {
                cellByIndex[idx].Reveal();
            }

            yield return new WaitForSeconds(revealDelay);
        }

        revealRoutine = null;
        OnRevealFinished?.Invoke();
    }

    private void Clear()
    {
        if (board != null)
        {
            board.LetterRevealed -= OnLetterRevealed;
        }

        if (revealRoutine != null)
        {
            StopCoroutine(revealRoutine);
        }

        revealRoutine = null;
        revealQueue.Clear();

        foreach (GameObject obj in spawned)
        {
            if (obj != null)
            {
                Destroy(obj);
            }
        }

        spawned.Clear();
    }

    private void OnDestroy()
    {
        if (board != null)
        {
            board.LetterRevealed -= OnLetterRevealed;
        }
    }
}

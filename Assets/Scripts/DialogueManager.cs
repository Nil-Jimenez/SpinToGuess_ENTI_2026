using System.Collections;
using TMPro;
using UnityEngine;

public class DialogueManager : MonoBehaviour
{
    [SerializeField] private GameObject dialoguePanel;
    [SerializeField] private TMP_Text dialogueText;

    [TextArea(2, 5)]
    [SerializeField] private string[] lines;
    [SerializeField] private float typingSpeed = 0.03f; 

    private int currentLine;
    private bool isTyping;
    private bool isActive;
    private Coroutine typingCoroutine;

    private void Start()
    {
        dialoguePanel.SetActive(false);
    }

    public void StartDialogue()
    {
        if (isActive) return;

        isActive = true;
        currentLine = 0;
        dialoguePanel.SetActive(true);
        ShowLine();
    }

    private void Update()
    {
        if (!isActive) return;

        if (Input.GetMouseButtonDown(0))
        {
            if (isTyping)
            {
                StopCoroutine(typingCoroutine);
                dialogueText.text = lines[currentLine];
                isTyping = false;
            }
            else
            {
                NextLine();
            }
        }
    }

    private void ShowLine()
    {
        typingCoroutine = StartCoroutine(TypeLine(lines[currentLine]));
    }

    private IEnumerator TypeLine(string line)
    {
        isTyping = true;
        dialogueText.text = "";

        foreach (char c in line)
        {
            dialogueText.text += c;
            yield return new WaitForSeconds(typingSpeed);
        }

        isTyping = false;
    }

    private void NextLine()
    {
        currentLine++;

        if (currentLine < lines.Length)
            ShowLine();
        else
            EndDialogue();
    }

    private void EndDialogue()
    {
        isActive = false;
        dialoguePanel.SetActive(false);
    }
}
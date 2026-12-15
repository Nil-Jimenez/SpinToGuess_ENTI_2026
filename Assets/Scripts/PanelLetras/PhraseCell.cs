using System.Collections;
using TMPro;
using UnityEngine;

public class PhraseCell : MonoBehaviour
{
    [SerializeField] private TMP_Text label;
    [SerializeField] private GameObject cover;
    [SerializeField] private float flipDuration = 0.3f;

    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip revealClip;

    private Quaternion baseRotation;
    private bool revealed;

    public void Setup(char letter, bool alreadyRevealed)
    {
        baseRotation = transform.localRotation;
        revealed = alreadyRevealed;
        label.text = letter.ToString();
        SetVisible(alreadyRevealed);
    }

    public void Reveal()
    {
        if (revealed)
        {
            return;
        }

        revealed = true;
        StartCoroutine(Flip());
    }

    private IEnumerator Flip()
    {
        if (audioSource != null && revealClip != null)
        {
            audioSource.PlayOneShot(revealClip);
        }

        float half = flipDuration * 0.5f;

        yield return Turn(0f, 90f, half);
        SetVisible(true);
        yield return Turn(-90f, 0f, half);
    }   

    private IEnumerator Turn(float from, float to, float duration)
    {
        float t = 0f;

        while (t < duration)
        {
            t += Time.deltaTime;
            float angle = Mathf.Lerp(from, to, t / duration);

            transform.localRotation =
                baseRotation * Quaternion.Euler(0f, angle, 0f);

            yield return null;
        }

        transform.localRotation =
            baseRotation * Quaternion.Euler(0f, to, 0f);
    }

    private void SetVisible(bool letterVisible)
    {
        label.gameObject.SetActive(letterVisible);

        if (cover != null)
        {
            cover.SetActive(!letterVisible);
        }
    }
}

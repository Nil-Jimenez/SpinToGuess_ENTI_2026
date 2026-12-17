using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.EventSystems;

public class MenuLight : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public Light luz;
    public Color colorHover;
    public AudioClip sound;
    public AudioSource audioSource;

    private Color colorInicial;

    void Start()
    {
        if (luz != null)
            colorInicial = luz.color;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (luz != null)
        {
            luz.enabled = true;
            luz.color = colorHover;
        }
        audioSource.PlayOneShot(sound);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (luz != null)
            luz.color = colorInicial;
    }
}
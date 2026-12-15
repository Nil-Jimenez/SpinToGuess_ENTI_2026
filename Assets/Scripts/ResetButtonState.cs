using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class ResetButtonState : MonoBehaviour
{
    private Button button;
    private Animator animator;

    void Awake()
    {
        button = GetComponent<Button>();
        animator = GetComponent<Animator>();
    }

    void OnDisable()
    {
        transform.localScale = Vector3.one;

        // Si usas Animator para las transiciones
        if (animator != null)
        {
            animator.Rebind();
        }

        // Si usas Color Tint / Sprite Swap
        // (forzamos a que el selectable vuelva a Normal)
        if (button != null)
        {
            button.OnDeselect(null);
        }

    }
}
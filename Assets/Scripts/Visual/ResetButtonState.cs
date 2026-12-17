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

        if (animator != null)
        {
            animator.Rebind();
        }

        if (button != null)
        {
            button.OnDeselect(null);
        }

    }
}
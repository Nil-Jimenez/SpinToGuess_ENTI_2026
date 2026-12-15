using Unity.VectorGraphics;
using UnityEngine;
using UnityEngine.SceneManagement;

public class Pause : MonoBehaviour
{
    private bool isPaused = false;
    [SerializeField] private GameObject pauseMenuUI;
    private InputSystem_Actions inputActions;



    private void Awake()
    {
        inputActions = new InputSystem_Actions();
    }

    private void OnEnable()
    {
        inputActions.Player.Esc.Enable();

    }

    private void OnDisable()
    {
        inputActions.Player.Esc.Disable();
    }

    void Update()
    {
       
        if (inputActions.Player.Esc.WasPressedThisFrame())
        {
            if (isPaused)
                ResumeGame();
            else
                PauseGame();
        }
    }

    public void PauseGame()
    {
        Time.timeScale = 0f; 
        isPaused = true;
        pauseMenuUI.SetActive(true);
    }

    public void ResumeGame()
    {
        Time.timeScale = 1f; 
        pauseMenuUI.SetActive(false);
        isPaused = false;
       
    }

    public void QuitGame()
    {
        SceneManager.LoadScene(0);

    }
}
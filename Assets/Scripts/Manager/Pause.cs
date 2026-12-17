using Unity.VectorGraphics;
using UnityEngine;
using UnityEngine.SceneManagement;

public class Pause : MonoBehaviour
{
    private bool isPaused = false;
    [SerializeField] private CameraMovement cameraMovement;
    [SerializeField] private GameObject pauseMenuUI;
    [SerializeField] private GameObject Options;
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
            if (!isPaused)
                PauseGame();
            else
                ResumeGame();
                
        }
    }

    public void PauseGame()
    {
        if (isPaused) return;

        isPaused = true;
        Time.timeScale = 0f;
        pauseMenuUI.SetActive(true);
        if(cameraMovement != null)
        cameraMovement.OnPause();
    }

    public void ResumeGame()
    {
        if (!isPaused) return;

        isPaused = false;
        Time.timeScale = 1f;
        pauseMenuUI.SetActive(false);
        Options.SetActive(false);
        if(cameraMovement != null)
        cameraMovement.OnResume();
    }

    public void QuitGame()
    {
        SceneManager.LoadScene(0);

    }
}
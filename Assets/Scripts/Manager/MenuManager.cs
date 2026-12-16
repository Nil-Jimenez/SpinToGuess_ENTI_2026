using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Experimental.GlobalIllumination;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MenuManager : MonoBehaviour
{
    private const string MusicVolumeKey = "Music";
    private const string SfxVolumeKey = "SFX";
    private const string FullscreenKey = "Fullscreen";
    private const string MouseSensitivityKey = "MouseSensitivity";

    [Header("Panels")]
    [SerializeField] private GameObject mainMenuPanel;
    [SerializeField] private GameObject optionsPanel;

    [Header("Audio")]
    [SerializeField] private AudioMixer audioMixer;
    [SerializeField] private Slider musicSlider;
    [SerializeField] private Slider sfxSlider;

    [Header("Pantalla")]
    [SerializeField] private Toggle fullscreenToggle;

    [Header("Controles")]
    [SerializeField] private CameraMovement cameraMovement;
    [SerializeField] private Slider sensitivitySlider;
    [SerializeField] private float defaultMouseSensitivity = 0.1f;

    [SerializeField] private SpotLight Light;

    private void Start()
    {
        LoadAudioSettings();
        LoadDisplaySettings();
        LoadMouseSensitivity();
    }

    public void StartGame()
    {
        SceneManager.LoadScene(1);
    }

    public void OpenOptions()
    {
        mainMenuPanel.SetActive(false);
        optionsPanel.SetActive(true);
    }

    public void ExitGame()
    {
        Application.Quit();
    }

    public void BackToMenu()
    {
        ShowMainMenu();
    }

    public void SetMusicVolume(float volume)
    {
        SetMixerVolume("Music", volume);
        PlayerPrefs.SetFloat(MusicVolumeKey, volume);
        PlayerPrefs.Save();
    }

    public void SetSfxVolume(float volume)
    {
        SetMixerVolume("SFX", volume);
        PlayerPrefs.SetFloat(SfxVolumeKey, volume);
        PlayerPrefs.Save();
    }

    public void SetFullscreen(bool fullscreen)
    {
        Screen.fullScreenMode = fullscreen
            ? FullScreenMode.FullScreenWindow
            : FullScreenMode.Windowed;

        Screen.fullScreen = fullscreen;

        PlayerPrefs.SetInt(FullscreenKey, fullscreen ? 1 : 0);
        PlayerPrefs.Save();
    }

    public void SetMouseSensitivity(float sensitivity)
    {
        sensitivity = Mathf.Clamp(sensitivity, 0.01f, 1f);

        if (cameraMovement != null)
        {
            cameraMovement.SetMouseSensitivity(sensitivity);
        }

        PlayerPrefs.SetFloat(MouseSensitivityKey, sensitivity);
        PlayerPrefs.Save();
    }

    private void LoadAudioSettings()
    {
        float musicVolume = PlayerPrefs.GetFloat(MusicVolumeKey, 1f);
        float sfxVolume = PlayerPrefs.GetFloat(SfxVolumeKey, 1f);

        if (musicSlider != null)
        {
            musicSlider.value = musicVolume;
        }

        if (sfxSlider != null)
        {
            sfxSlider.value = sfxVolume;
        }

        SetMixerVolume("Music", musicVolume);
        SetMixerVolume("SFX", sfxVolume);
    }

    private void LoadDisplaySettings()
    {
        bool fullscreen = PlayerPrefs.GetInt(
            FullscreenKey,
            Screen.fullScreen ? 1 : 0) == 1;

        if (fullscreenToggle != null)
        {
            fullscreenToggle.SetIsOnWithoutNotify(fullscreen);
        }

        SetFullscreen(fullscreen);
    }

    private void LoadMouseSensitivity()
    {
        float sensitivity = PlayerPrefs.GetFloat(
            MouseSensitivityKey,
            defaultMouseSensitivity);

        if (sensitivitySlider != null)
        {
            sensitivitySlider.SetValueWithoutNotify(sensitivity);
        }

        if (cameraMovement != null)
        {
            cameraMovement.SetMouseSensitivity(sensitivity);
        }
    }

    private void SetMixerVolume(string parameterName, float volume)
    {
        volume = Mathf.Clamp01(volume);

        float decibels = volume <= 0.0001f
            ? -80f
            : Mathf.Log10(volume) * 20f;

        audioMixer.SetFloat(parameterName, decibels);
    }

    private void ShowMainMenu()
    {
        mainMenuPanel.SetActive(true);
        optionsPanel.SetActive(false);
    }
}
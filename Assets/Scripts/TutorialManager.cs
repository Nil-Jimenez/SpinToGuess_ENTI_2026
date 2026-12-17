using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class TutorialManager : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    [SerializeField] private GameObject tutorialPanelComodin;


    public void StartGame()
    {

        SceneManager.LoadScene(2);

    }


    public void StartRutine()
    {

        StartCoroutine(TutorialCorutine());

    }

    private IEnumerator TutorialCorutine()
    {
        tutorialPanelComodin.SetActive(true);

        yield return new WaitForSeconds(0f);



    }
}

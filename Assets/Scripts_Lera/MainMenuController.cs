using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenuController : MonoBehaviour
{
    public string sceneToLoad = "SampleScene"; // сюда потом впишем имя игровой сцены

    public void PlayGame()
    {
        SceneManager.LoadScene(sceneToLoad);
    }
}
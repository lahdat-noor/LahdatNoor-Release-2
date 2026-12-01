using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneLoader : MonoBehaviour
{
    public void LoadWorshipperARScene()
    {
        SceneManager.LoadScene("WorshipperARScene");
    }
}
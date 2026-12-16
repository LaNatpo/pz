using UnityEngine;
using UnityEngine.SceneManagement;

namespace Zaliczenie
{
    public class MainMenu : MonoBehaviour
    {
        public void StartGame()
        {
            Time.timeScale = 1f;
            LevelProgress.ResetToFirstLevel();
            SceneManager.LoadScene("Level1");
        }
    }
}

using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneLoader : MonoBehaviour
{

    // เฟดเปลี่ยนหน้า + คืนค่า Time.timeScale (บางเกมหยุดเวลาไว้ตอนจบ/ก่อนเริ่ม) ทำใน BreezTransition
    public void LoadSceneByName(string sceneName)
    {
        BreezTransition.Load(sceneName);
    }

    public void LoadSceneByIndex(int index)
    {
        BreezTransition.Load(index);
    }

    public void ReloadCurrent()
    {
        BreezTransition.Load(SceneManager.GetActiveScene().buildIndex);
    }

    public void QuitGame()
    {
        Application.Quit();
    }
}

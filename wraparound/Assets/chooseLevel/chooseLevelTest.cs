using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class LevelSelectTest : MonoBehaviour
{
  
    public void LoadLevel1()
    {
        Debug.Log("Load Level 1");
      
        SceneManager.LoadScene("Level1");
    }

    // 第2关
    public void LoadLevel2()
    {
        Debug.Log("Load level 2");
        SceneManager.LoadScene("Level2");
    }

    // 第3关
    public void LoadLevel3()
    {
        Debug.Log("Load level 3");
        SceneManager.LoadScene("Level3");
    }

    // 返回主菜单
    public void BackToMenu()
    {
        Debug.Log("Back to main menu");
        SceneManager.LoadScene("startMenu");
    }
}


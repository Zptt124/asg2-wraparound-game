
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class chooseLevelTest: MonoBehaviour
{

    public void LoadLevel1()
    {
        Debug.Log("Load Level 1");

        SceneManager.LoadScene("Level01");
    }

    // 第2关
    public void LoadLevel2()
    {
        Debug.Log("Load level 2");
        SceneManager.LoadScene("Level02");
    }

    // 第3关
    public void LoadLevel3()
    {
        Debug.Log("Load level 3");
        SceneManager.LoadScene("Level03");
    }

    // 返回主菜单
    public void BackToMenu()
    {
        Debug.Log("Back to main menu");
        SceneManager.LoadScene("startMenu");
    }
}


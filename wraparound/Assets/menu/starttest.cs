using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class starttest : MonoBehaviour
{
    public void GoToLevelSelect()
    {
        Debug.Log("load Level Select");
        SceneManager.LoadScene("levelSelect");
    }
}

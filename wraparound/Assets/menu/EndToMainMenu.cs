using System.Collections;
using System.Collections.Generic;

using UnityEngine;
using UnityEngine.SceneManagement;

public class EndToMainMenu : MonoBehaviour
{
    public void MainMenu()
    {
       

        Debug.Log("Returning to Main Menu");

        SceneManager.LoadScene("startMenu");
    }
}

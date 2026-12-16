using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenuManager : MonoBehaviour
{
    public void PlayGame()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex + 1);
    }

    public void PlayCredits()
    {
        SceneManager.LoadScene(3);
    }

    public void BackToMainMenu()
    {
        SceneManager.LoadScene(0);
    }

    public void QuitGame()
    {
        Application.Quit();
        Debug.Log("Did you just try to quit the game in the Unity Engine? Hey, come look at this idiot!");
        Debug.Log("Genius: You really thought that would work? How many times were you dropped as a kid?");
        Debug.Log("Dummy: heh, you can't even do that dummy! heh...");

    }
}

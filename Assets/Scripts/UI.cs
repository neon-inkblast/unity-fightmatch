using UnityEngine;
using System.Collections;

public class UI : MonoBehaviour {

    public void MainMenu()
    {
        Time.timeScale = 1f;
        Application.LoadLevel("Title");
    }
}

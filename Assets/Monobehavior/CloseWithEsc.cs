using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CloseWithEsc : MonoBehaviour
{
    void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                Debug.Log("Close Application");
                Application.Quit();
            }
        }
}

using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class SplashScreen : MonoBehaviour
{
    [SerializeField] private TMP_Text screen;        // the disclaimer/credits text
    [SerializeField] private float showTime = 8f;    // auto-continue after this long
    [SerializeField] private float minTime = 1.5f;   // can't skip before this

    private float t;

    void Update()
    {
        t += Time.deltaTime;
        screen.alpha = Mathf.Clamp01(t / 0.6f); // quick fade in

        bool pressed = (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame)
                    || (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame);

        if (t >= showTime || (t > minTime && pressed))
            SceneManager.LoadScene("Menu");
    }
}
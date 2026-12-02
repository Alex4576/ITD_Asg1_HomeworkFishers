using UnityEngine;

public class Popup : MonoBehaviour
{
    public GameObject popupButtons;
    public GameObject popupAbout;

    public void OpenPopup()
    {
        popupButtons.SetActive(false);
        popupAbout.SetActive(true);
    }

    public void ClosePopup()
    {
        popupAbout.SetActive(false);
        popupButtons.SetActive(true);
    }
}

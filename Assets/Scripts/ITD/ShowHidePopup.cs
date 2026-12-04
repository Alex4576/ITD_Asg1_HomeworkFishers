using UnityEngine;

public class ShowHidePopup : MonoBehaviour
{

    public GameObject popup1;
    public GameObject popup2;

    public void ShowPopup()
    {
        popup1.SetActive(false);
        popup2.SetActive(true);
    }

    public void HidePopup()
    {
        popup2.SetActive(false);
        popup1.SetActive(true);
    }
}

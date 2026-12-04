using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

public class Bait : MonoBehaviour
{
    public AudioSource audioSource;
    public GameObject canvasUI;
    
    public void BaitAttached(SelectEnterEventArgs args)
    {
        Debug.Log("Bait attached");
        audioSource.Play();
        canvasUI.SetActive(true);
        Destroy(args.interactableObject.transform.gameObject, 0.2f);
    }
}
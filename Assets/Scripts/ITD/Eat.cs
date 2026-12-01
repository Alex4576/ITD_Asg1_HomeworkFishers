using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

public class Eat : MonoBehaviour
{
    public AudioSource AudioSource;

    public void EatKrill(SelectEnterEventArgs args)
    {
        Debug.Log("Krill eaten");
        AudioSource.Play();
        Destroy(args.interactableObject.transform.gameObject, 0.2f);
    }
}

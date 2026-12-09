
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

public class WhaleInteraction : MonoBehaviour
{
    [Header("AR Tracking")]
    [SerializeField] private ARTrackedImageManager trackedImageManager;

    [Header("Image Names")]
    [SerializeField] private string whaleImageName = "whale";
    [SerializeField] private string skinImageName = "skin";

    [Header("Audio")]
    [SerializeField] private AudioSource whaleAudio;

    private Transform whale;
    private Transform skin;

    private Quaternion whaleOriginalRotation;
    private Quaternion skinOriginalRotation;

    private bool whaleRotationSaved = false;
    private bool skinRotationSaved = false;

    private bool interactionPlayed = false;

    void Update()
    {
        if (trackedImageManager == null)
            return;

        bool whaleTracked = false;
        bool skinTracked = false;

        // Check all tracked images
        foreach (ARTrackedImage image in trackedImageManager.trackables)
        {
            if (image.trackingState != TrackingState.Tracking)
                continue;

            // Find whale image and spawned model
            if (image.referenceImage.name == whaleImageName)
            {
                whaleTracked = true;

                if (whale == null)
                    whale = image.transform.Find(whaleImageName + "/model");

                if (whale != null && !whaleRotationSaved)
                {
                    whaleOriginalRotation = whale.localRotation;
                    whaleRotationSaved = true;
                }
            }

            // Find shark image and spawned model
            if (image.referenceImage.name == skinImageName)
            {
                skinTracked = true;

                if (skin == null)
                    skin = image.transform.Find(skinImageName + "/model");

                if (skin != null && !skinRotationSaved)
                {
                    skinOriginalRotation = skin.localRotation;
                    skinRotationSaved = true;
                }
            }
        }

        bool bothTracked =
            whaleTracked &&
            skinTracked &&
            whale != null &&
            skin != null;

        // Start interaction
        if (bothTracked && !interactionPlayed)
        {
            interactionPlayed = true;

            if (whaleAudio != null)
                whaleAudio.Play();

            whale.localRotation =
                whaleOriginalRotation * Quaternion.Euler(0f, 0f, 90f);

            skin.localRotation =
                skinOriginalRotation * Quaternion.Euler(0f, 0f, -90f);

            Debug.Log("Shark Whales Interacting");
        }

        // Stop interaction when either image is lost
        if (!bothTracked && interactionPlayed)
        {
            interactionPlayed = false;

            if (whaleAudio != null)
                whaleAudio.Stop();

            if (whale != null)
                whale.localRotation = whaleOriginalRotation;

            if (skin != null)
                skin.localRotation = skinOriginalRotation;

            Debug.Log("Shark Whales Stopped Interacting");
        }
    }
}

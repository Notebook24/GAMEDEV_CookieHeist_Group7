using UnityEngine;

public class Billboard : MonoBehaviour
{
    private Transform cameraTransform;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        if (Camera.main == null)
        {
            Debug.LogError("BILLBOARD NEEDS A MAIN CAMERA");
            return;
        }
        cameraTransform = Camera.main.transform;
    }

    //copies the camera rotation instead of looking at it so it doesnt skew near the edge of the screen
    void LateUpdate()
    {
        if (cameraTransform == null) return;
        transform.rotation = cameraTransform.rotation;
    }
}

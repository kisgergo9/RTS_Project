using UnityEngine;

public class BaseTestWorld : MonoBehaviour
{
    private void Start()
    {
        foreach (BaseController baseController in FindObjectsByType<BaseController>(FindObjectsSortMode.None))
        {
            if (baseController.GetComponent<BaseOwnerView>().IsOwnedByLocalPlayer)
            {
                baseController.GetComponent<BaseTestInput>().enabled = true;

                Transform cameraTransform = Camera.main.transform;
                Vector3 basePosition = baseController.transform.position;
                cameraTransform.position = new Vector3(basePosition.x, basePosition.y, cameraTransform.position.z);
            }
        }
    }
}

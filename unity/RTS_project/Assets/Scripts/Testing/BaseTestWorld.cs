using UnityEngine;

// Csak a Test_Base jelenethez: a generált világban a helyi játékos bázisához viszi a kamerát,
// és visszakapcsolja rajta a teszt kijelzőt (készlet, kezdő beton, billentyűk).
public class BaseTestWorld : MonoBehaviour
{
    // A GameBootstrapper Awake-je ekkorra már legenerálta a világot.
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

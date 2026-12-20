using UnityEngine;

[DefaultExecutionOrder(500)]
public class ForestParallax : MonoBehaviour
{
    [SerializeField] private Camera followCamera;
    [SerializeField] private Transform skyline;
    [SerializeField] private Transform distantGrove;
    [SerializeField] private float startingX;

    private Vector3 skyOrigin;
    private Vector3 groveOrigin;

    private void Awake()
    {
        skyOrigin = skyline.position;
        groveOrigin = distantGrove.position;
    }

    private void LateUpdate()
    {
        Vector3 cameraPosition = followCamera.transform.position;
        float travel = cameraPosition.x - startingX;
        skyline.position = skyOrigin + new Vector3(travel * .92f, cameraPosition.y * .8f, 0);
        distantGrove.position = groveOrigin + new Vector3(travel * .45f, cameraPosition.y * .25f, 0);
    }
}

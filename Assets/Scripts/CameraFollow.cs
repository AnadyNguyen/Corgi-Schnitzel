using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public Transform target;

    private Vector3 velocity;

    void LateUpdate()
    {
        if (target == null) return;

        Vector3 destination = new Vector3(
            target.position.x,
            target.position.y,
            transform.position.z
        );

        transform.position = Vector3.SmoothDamp(
            transform.position,
            destination,
            ref velocity,
            GameParameters.cameraSmoothTime
        );
    }
}
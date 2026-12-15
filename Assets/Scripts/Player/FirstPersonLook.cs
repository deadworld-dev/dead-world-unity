using UnityEngine;

public class FirstPersonLook : MonoBehaviour
{
    public Transform playerBody;
    public float sensitivity = 0.12f;

    public float minPitch = -85f;
    public float maxPitch = 85f;

    private float pitch = 0f;

    public void AddLookDelta(Vector2 delta)
    {
        float yaw = delta.x * sensitivity;

        pitch -= delta.y * sensitivity;
        pitch = Mathf.Clamp(pitch, minPitch, maxPitch);

        transform.localRotation =
            Quaternion.Euler(pitch, 0f, 0f);

        if (playerBody != null)
        {
            playerBody.Rotate(Vector3.up * yaw);
        }
    }
}

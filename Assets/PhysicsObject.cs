
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class PhysicsObject : MonoBehaviour
{
    [Header("Настройки физики")]
    [SerializeField] private float mass = 1f;
    [SerializeField] private float drag = 0.1f;
    [SerializeField] private float angularDrag = 0.05f;

    [Header("Столкновения")]
    [SerializeField] private bool useGravity = true;
    [SerializeField] private bool freezeRotation = false;

    private Rigidbody rb;

    public Rigidbody Body => rb;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        SetupPhysics();
    }

    private void SetupPhysics()
    {
        rb.mass = Mathf.Max(0.01f, mass);
        rb.drag = Mathf.Max(0f, drag);
        rb.angularDrag = Mathf.Max(0f, angularDrag);

        rb.useGravity = useGravity;
        rb.isKinematic = false;

        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode =
            CollisionDetectionMode.ContinuousDynamic;

        if (freezeRotation)
            rb.constraints = RigidbodyConstraints.FreezeRotation;
    }

    public void AddImpulse(Vector3 direction, float force)
    {
        if (rb == null) return;

        rb.AddForce(
            direction.normalized * force,
            ForceMode.Impulse
        );
    }

    public void SetGravity(bool enabled)
    {
        if (rb != null)
            rb.useGravity = enabled;
    }

    public void SetMass(float value)
    {
        if (rb != null)
            rb.mass = Mathf.Max(0.01f, value);
    }
}

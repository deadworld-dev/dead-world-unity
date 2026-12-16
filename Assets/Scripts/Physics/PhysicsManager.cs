
using UnityEngine;

public class PhysicsManager : MonoBehaviour
{
    public static PhysicsManager Instance { get; private set; }

    [Header("Global Physics Settings")]
    [SerializeField] private Vector3 gravity = new Vector3(0f, -9.81f, 0f);

    [SerializeField] private int solverIterations = 12;
    [SerializeField] private int solverVelocityIterations = 4;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        Physics.gravity = gravity;
        Physics.defaultSolverIterations = solverIterations;
        Physics.defaultSolverVelocityIterations = solverVelocityIterations;
    }

    public void ConfigureRigidbody(
        Rigidbody body,
        float mass = 1f,
        float drag = 0.1f,
        float angularDrag = 0.05f)
    {
        if (body == null) return;

        body.mass = Mathf.Max(0.01f, mass);
        body.linearDamping = Mathf.Max(0f, drag);
        body.angularDamping = Mathf.Max(0f, angularDrag);

        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
    }

    public void AddImpulse(Rigidbody body, Vector3 direction, float force)
    {
        if (body == null || body.isKinematic) return;

        body.AddForce(
            direction.normalized * force,
            ForceMode.Impulse
        );
    }

    public void AddExplosion(
        Vector3 position,
        float force,
        float radius,
        float upwardsModifier = 0.5f)
    {
        Collider[] colliders = Physics.OverlapSphere(position, radius);

        foreach (Collider hit in colliders)
        {
            Rigidbody body = hit.attachedRigidbody;

            if (body == null || body.isKinematic) continue;

            body.AddExplosionForce(
                force,
                position,
                radius,
                upwardsModifier,
                ForceMode.Impulse
            );
        }
    }

    public void SetKinematic(Rigidbody body, bool state)
    {
        if (body == null) return;

        body.isKinematic = state;
    }
}

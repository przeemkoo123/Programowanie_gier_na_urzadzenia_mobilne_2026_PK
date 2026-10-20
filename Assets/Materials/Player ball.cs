using UnityEngine;

public class Playerball : MonoBehaviour
{
    private Rigidbody body;
    private ArcadeGameManager gameManager;
    private Material targetMaterial;
    private bool canBeHit;
    private int scoreValue = 1;

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        if (body == null)
        {
            Debug.LogError("Playerball requires a Rigidbody.", this);
            enabled = false;
            return;
        }

        body.isKinematic = true;
        body.useGravity = false;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
    }

    public void Initialize(ArcadeGameManager manager, PhysicsMaterial physicsMaterial, Color color, int points)
    {
        gameManager = manager;
        scoreValue = points;

        SphereCollider sphereCollider = GetComponent<SphereCollider>();
        if (sphereCollider != null && physicsMaterial != null)
        {
            sphereCollider.sharedMaterial = physicsMaterial;
        }

        Renderer targetRenderer = GetComponent<Renderer>();
        if (targetRenderer != null)
        {
            targetMaterial = new Material(targetRenderer.sharedMaterial);
            targetMaterial.color = color;
            targetRenderer.sharedMaterial = targetMaterial;
        }
    }

    public void BeginFalling(Vector3 initialVelocity)
    {
        if (body == null)
        {
            return;
        }

        canBeHit = true;
        body.isKinematic = false;
        body.useGravity = true;
        body.linearVelocity = initialVelocity;
    }

    public bool TryHit()
    {
        if (!canBeHit)
        {
            return false;
        }

        canBeHit = false;
        gameManager?.RegisterHit(this, scoreValue);
        Destroy(gameObject);
        return true;
    }

    public void Freeze()
    {
        canBeHit = false;
        if (body != null)
        {
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.isKinematic = true;
        }
    }

    private void OnDestroy()
    {
        if (targetMaterial != null)
        {
            Destroy(targetMaterial);
        }
    }
}

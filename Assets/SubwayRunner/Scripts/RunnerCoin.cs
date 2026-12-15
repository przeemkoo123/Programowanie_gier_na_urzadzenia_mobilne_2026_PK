using UnityEngine;

namespace SubwayRunner
{
    [RequireComponent(typeof(Collider))]
    public class RunnerCoin : MonoBehaviour
    {
        [SerializeField] private float rotationSpeed = 180f;

        private void Awake()
        {
            Collider coinCollider = GetComponent<Collider>();
            if (coinCollider != null)
            {
                coinCollider.isTrigger = true;
            }
        }

        private void Reset()
        {
            Collider coinCollider = GetComponent<Collider>();
            if (coinCollider != null)
            {
                coinCollider.isTrigger = true;
            }
        }

        private void Update()
        {
            transform.Rotate(0f, rotationSpeed * Time.deltaTime, 0f, Space.Self);
        }
    }
}

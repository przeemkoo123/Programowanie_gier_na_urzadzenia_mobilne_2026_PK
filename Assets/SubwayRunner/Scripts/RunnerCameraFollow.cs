using UnityEngine;

namespace SubwayRunner
{
    public class RunnerCameraFollow : MonoBehaviour
    {
        [Header("Target")]
        [SerializeField] private Transform target;

        [Header("Follow Settings")]
        [SerializeField] private Vector3 offset = new Vector3(0f, 5.5f, -8f);
        [SerializeField] private float xFollowSpeed = 8f;
        [SerializeField] private float pitchAngle = 18f;

        private void Start()
        {
            transform.rotation = Quaternion.Euler(pitchAngle, 0f, 0f);
        }

        private void LateUpdate()
        {
            if (target == null) return;

            float smoothX = Mathf.Lerp(
                transform.position.x,
                target.position.x + offset.x,
                xFollowSpeed * Time.deltaTime
            );

            transform.position = new Vector3(
                smoothX,
                target.position.y + offset.y,
                target.position.z + offset.z
            );

            transform.rotation = Quaternion.Euler(pitchAngle, 0f, 0f);
        }
    }
}

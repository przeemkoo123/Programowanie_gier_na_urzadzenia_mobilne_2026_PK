using UnityEngine;

namespace PostApoRobot
{
    /// <summary>
    /// Przeszkoda na mapie z fizycznym Collider2D blokującym przejazd robota.
    /// Jeśli isHazardous jest ustawione na true, kontakt z przeszkodą zadaje obrażenia robotowi.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class Obstacle : MonoBehaviour
    {
        [Header("Właściwości Przeszkody")]
        [Tooltip("Czy przeszkoda jest niebezpieczna (toksyczna / kolczasta) i zadaje obrażenia przy kontakcie.")]
        public bool isHazardous = false;

        [Tooltip("Liczba punktów wytrzymałości odbierana robotowi przy kontakcie.")]
        [SerializeField, Min(1)] private int damageAmount = 1;

        private void Awake()
        {
            Collider2D col = GetComponent<Collider2D>();
            if (col != null)
            {
                col.isTrigger = false;
            }
        }

        private void Reset()
        {
            Collider2D col = GetComponent<Collider2D>();
            if (col != null)
            {
                col.isTrigger = false;
            }
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            TryDamageRobot(collision);
        }

        private void OnCollisionStay2D(Collision2D collision)
        {
            TryDamageRobot(collision);
        }

        private void TryDamageRobot(Collision2D collision)
        {
            if (!isHazardous)
            {
                return;
            }

            RobotController robot = collision.collider.GetComponentInParent<RobotController>();
            if (robot == null)
            {
                return;
            }

            Vector2 contactPoint = collision.contactCount > 0
                ? collision.GetContact(0).point
                : (Vector2)transform.position;

            robot.TakeDamage(damageAmount, contactPoint);
        }
    }
}

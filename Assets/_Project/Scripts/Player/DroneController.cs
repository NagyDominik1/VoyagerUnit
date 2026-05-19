using UnityEngine;
using UnityEngine.InputSystem;

namespace VoyagerUnit.Player
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody2D))]
    public class DroneController : MonoBehaviour
    {
        // --- Inspector mezők ---

        [SerializeField] private float thrustForce = 10f;

        // S gomb esetén a thrust ereje ennyivel szorzódik
        [SerializeField] private float reverseThrustMultiplier = 0.5f;

        // Forgási sebesség fok/másodpercben
        [SerializeField] private float rotationSpeed = 200f;

        // Maximálisan megengedett sebesség (fölötte visszavágjuk)
        [SerializeField] private float maxVelocity = 8f;

        // --- Property getterek (külső olvasáshoz, pl. HUD) ---

        public float ThrustForce => thrustForce;
        public float RotationSpeed => rotationSpeed;
        public float MaxVelocity => maxVelocity;

        // --- Privát referenciák ---

        private Rigidbody2D rb;

        // Egy frame-en belül ezekbe gyűjtjük az inputot, FixedUpdate-ben felhasználjuk
        private float thrustInput;
        private float rotationInput;

        // -------------------------------------------------------

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();

            // Top-down drón: nincs gravitáció
            rb.gravityScale = 0f;
        }

        private void Update()
        {
            ReadInput();
        }

        private void FixedUpdate()
        {
            ApplyThrust();
            ApplyRotation();
            ClampVelocity();
        }

        // -------------------------------------------------------

        // Input lekérdezése az új Input System Keyboard.current API-val
        private void ReadInput()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            // Előre / hátra: +1 = előre, negatív = hátra (csökkentett erővel)
            if (kb.wKey.isPressed)
                thrustInput = 1f;
            else if (kb.sKey.isPressed)
                thrustInput = -reverseThrustMultiplier;
            else
                thrustInput = 0f;

            // Forgás: A = balra (+), D = jobbra (-)  –  Unity 2D-ben CCW a pozitív irány
            if (kb.aKey.isPressed)
                rotationInput = 1f;
            else if (kb.dKey.isPressed)
                rotationInput = -1f;
            else
                rotationInput = 0f;
        }

        // Thrust alkalmazása a drón aktuális "fel" irányába (sprite nose)
        private void ApplyThrust()
        {
            if (thrustInput == 0f) return;

            Vector2 thrustDirection = transform.up;
            rb.AddForce(thrustDirection * (thrustForce * thrustInput), ForceMode2D.Force);
        }

        // Forgás MoveRotation-nel (fizikával kompatibilis, nem töri az ütközéseket)
        private void ApplyRotation()
        {
            if (rotationInput == 0f) return;

            float angleDelta = rotationInput * rotationSpeed * Time.fixedDeltaTime;
            rb.MoveRotation(rb.rotation + angleDelta);
        }

        // Ha a sebesség meghaladja a maximumot, visszavágjuk a határra
        private void ClampVelocity()
        {
            if (rb.linearVelocity.magnitude > maxVelocity)
                rb.linearVelocity = rb.linearVelocity.normalized * maxVelocity;
        }
    }
}

using UnityEngine;
using UnityEngine.InputSystem;

namespace VoyagerUnit.Player
{
    /// <summary>
    /// A drón fő sprite-ja mindig az idle base sprite (Unity Inspector-ból statikus).
    /// Az engine lángot egy külön child GameObject (EngineFlame) jeleníti meg,
    /// amit ez a script aktivál/deaktivál és animál thrust állapotban.
    /// </summary>
    [DisallowMultipleComponent]
    public class DroneVisuals : MonoBehaviour
    {
        [Header("Engine Flame")]
        [SerializeField] private SpriteRenderer engineFlameRenderer; // a child EngineFlame GameObject Sprite Renderer-e
        [SerializeField] private Sprite[] thrustFrames;              // engine animation frame-ek

        [Header("Animation")]
        [SerializeField] private float framesPerSecond = 12f; // animáció sebessége

        private float currentFrame; // float, hogy folytonos legyen az animáció

        private void Awake()
        {
            // Indításkor a láng rejtve van — csak thrust alatt látszik
            if (engineFlameRenderer != null)
                engineFlameRenderer.gameObject.SetActive(false);
        }

        private void Update()
        {
            // Új Input System: ha nincs billentyűzet, nincs mit tennünk
            if (Keyboard.current == null)
                return;

            bool wPressed = Keyboard.current.wKey.isPressed;

            // A drón saját SpriteRenderer-ét nem érintjük, csak a láng kell
            if (engineFlameRenderer == null)
                return;

            if (wPressed && thrustFrames != null && thrustFrames.Length > 0)
            {
                // Láng bekapcsolva + engine animáció loopolása
                engineFlameRenderer.gameObject.SetActive(true);
                currentFrame += framesPerSecond * Time.deltaTime;
                int idx = Mathf.FloorToInt(currentFrame) % thrustFrames.Length;
                engineFlameRenderer.sprite = thrustFrames[idx];
            }
            else
            {
                // Idle: láng kikapcsolva, animáció reset
                currentFrame = 0f;
                engineFlameRenderer.gameObject.SetActive(false);
            }
        }
    }
}

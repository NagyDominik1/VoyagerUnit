using UnityEngine;
using VoyagerUnit.UI;

namespace VoyagerUnit.Systems
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider2D))]
    public class Collectible : MonoBehaviour
    {
        [SerializeField] private ResourceData resourceData;
        [SerializeField] private int amount = 1;
        [SerializeField] private float rotationSpeed = 30f;
        [SerializeField] private float bobAmplitude = 0.1f;
        [SerializeField] private float bobSpeed = 2f;

        // Vizuális feedback prefab — null esetén nincs popup
        [SerializeField] private GameObject floatingTextPrefab;

        private Collider2D col;
        private Vector3 startPosition;

        private void Awake()
        {
            col = GetComponent<Collider2D>();
            col.isTrigger = true;
            startPosition = transform.position;
        }

        private void Update()
        {
            transform.Rotate(0f, 0f, rotationSpeed * Time.deltaTime);

            float yOffset = Mathf.Sin(Time.time * bobSpeed) * bobAmplitude;
            transform.position = startPosition + new Vector3(0f, yOffset, 0f);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            Inventory inventory = other.GetComponentInParent<Inventory>();
            if (inventory == null) return;

            if (resourceData == null)
            {
                Debug.LogWarning($"[Collectible] {name}: nincs beállítva ResourceData!", this);
                return;
            }

            inventory.AddResource(resourceData, amount);

            // Vizuális feedback - +1 popup mielőtt eltűnik a kristály
            if (floatingTextPrefab != null)
            {
                GameObject txt = Instantiate(floatingTextPrefab, transform.position, Quaternion.identity);
                FloatingText ft = txt.GetComponent<FloatingText>();
                if (ft != null)
                    ft.Show($"+{amount} {resourceData.ResourceName}", resourceData.ResourceColor);
            }

            // Gyűjtés hang (a megsemmisülés előtt indítjuk)
            if (AudioManager.Instance != null)
                AudioManager.Instance.PlayCollect();

            Destroy(gameObject);
        }
    }
}

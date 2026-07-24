using UnityEngine;

namespace VoyagerUnit.Systems
{
    /// <summary>
    /// Egyszerű "marker" komponens, ami egy ellenség-spawn helyet jelöl a pályán.
    /// Nincs futásidejű logikája: a <see cref="WaveManager"/> olvassa ki a
    /// <c>transform.position</c>-t. A Scene nézetben Gizmo-val jól látható.
    /// </summary>
    [DisallowMultipleComponent]
    public class EnemySpawnPoint : MonoBehaviour
    {
        // A spawn pont vizualizálása a Scene nézetben (nem jelenik meg a játékban).
        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 0.3f, 0.3f, 0.8f);
            Gizmos.DrawWireSphere(transform.position, 0.5f);
            Gizmos.DrawIcon(transform.position, "d_Prefab Icon", true);
        }
    }
}

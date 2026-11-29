using UnityEngine;

namespace Jejak.Gameplay3
{
    [RequireComponent(typeof(BoxCollider))]
    public class PlantingZone : MonoBehaviour
    {
        public static PlantingZone Instance { get; private set; }

        private BoxCollider boxCollider;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }

            boxCollider = GetComponent<BoxCollider>();
            if (boxCollider != null)
            {
                boxCollider.isTrigger = true;
            }

            var rend = GetComponent<MeshRenderer>();
            if (rend != null)
            {
                rend.enabled = false;
            }
        }

        public bool IsInside(Vector3 worldPos)
        {
            if (boxCollider == null) boxCollider = GetComponent<BoxCollider>();
            if (boxCollider == null) return false;

            Vector3 localPos = transform.InverseTransformPoint(worldPos);
            Vector3 center = boxCollider.center;
            Vector3 size = boxCollider.size;

            bool inX = Mathf.Abs(localPos.x - center.x) <= (size.x * 0.5f);
            bool inZ = Mathf.Abs(localPos.z - center.z) <= (size.z * 0.5f);
            bool inY = Mathf.Abs(localPos.y - center.y) <= (size.y * 0.5f + 15.0f);

            return inX && inZ && inY;
        }

        private void OnDrawGizmos()
        {
            BoxCollider col = GetComponent<BoxCollider>();
            if (col == null) col = GetComponentInChildren<BoxCollider>();
            if (col != null)
            {
                Gizmos.matrix = transform.localToWorldMatrix;
                Gizmos.color = new Color(0.2f, 0.85f, 0.3f, 0.25f);
                Gizmos.DrawCube(col.center, col.size);
                Gizmos.color = new Color(0.1f, 0.9f, 0.2f, 0.9f);
                Gizmos.DrawWireCube(col.center, col.size);
            }
        }
    }
}

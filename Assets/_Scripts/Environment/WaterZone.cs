using UnityEngine;

namespace Jejak.Environment
{
    public class WaterZone : MonoBehaviour
    {
        [Header("Water Settings")]
        public float surfaceY = 4.1f;
        public float waterDepth = 6.0f;
        public bool autoConfigureCollider = true;

        private BoxCollider triggerCollider;

        private void Awake()
        {
            surfaceY = transform.position.y;

            if (autoConfigureCollider)
            {
                ConfigureWaterTrigger();
            }
        }

        public void ConfigureWaterTrigger()
        {
            var meshCol = GetComponent<MeshCollider>();
            if (meshCol != null)
            {
                meshCol.convex = true;
                meshCol.isTrigger = true;
            }

            triggerCollider = GetComponent<BoxCollider>();
            if (triggerCollider == null)
            {
                triggerCollider = gameObject.AddComponent<BoxCollider>();
            }

            triggerCollider.isTrigger = true;
            triggerCollider.center = new Vector3(0, -0.05f, 0);
            triggerCollider.size = new Vector3(10f, 0.15f, 10f);
        }

        public float GetSurfaceY()
        {
            return transform.position.y;
        }

        public bool IsPositionInWater(Vector3 worldPos)
        {
            Vector3 localPos = transform.InverseTransformPoint(worldPos);

            bool withinX = Mathf.Abs(localPos.x) <= 5.5f;
            bool withinZ = Mathf.Abs(localPos.z) <= 5.5f;
            bool belowSurface = worldPos.y <= (transform.position.y + 0.3f);

            return withinX && withinZ && belowSurface;
        }
    }
}

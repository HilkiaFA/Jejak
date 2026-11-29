using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using Jejak.Player;
using Jejak.Core;

namespace Jejak.Gameplay2
{
    public enum TreeType
    {
        Ulin,
        Merbau,
        Jati,
        Bambu,
        Beringin,
        Gaharu,
        Mahoni
    }

    public enum TreeCategory
    {
        Legal,
        Protected
    }

    public class Gameplay2Tree : MonoBehaviour
    {
        [Header("Tree Type Configuration")]
        public TreeType treeType = TreeType.Ulin;
        public string treeName = "Pohon Ulin";
        public TreeCategory category = TreeCategory.Legal;
        public int maxHP = 150;
        public int currentHP = 150;
        public int woodReward = 15;
        public int seedlingReward = 1;

        [Header("State")]
        public bool isFelled = false;
        public bool isClassificationRevealed = false;
        [SerializeField] private float interactDistance = 2.5f;

        [Header("Respawn Settings")]
        [SerializeField] private float respawnCooldown = 15.0f;

        private Transform playerTransform;
        private bool isPlayerNearby = false;
        private float lastHitTime = 0f;
        private float hitCooldown = 0.5f;
        private Vector3 startPosition;
        private Quaternion startRotation;
        private Vector3 startScale;
        private Coroutine respawnRoutine;
        private float respawnTimer = 0f;

        private void OnValidate()
        {
            ApplyTreeTypeDefaults();
        }

        private void Awake()
        {
            NormalizeTreeScale();
            startPosition = transform.position;
            startRotation = transform.rotation;
            startScale = transform.localScale;
            if (startScale == Vector3.zero) startScale = Vector3.one;
        }

        private void NormalizeTreeScale()
        {
            Renderer rend = GetComponentInChildren<Renderer>();
            float currentHeight = 0f;
            if (rend != null)
            {
                currentHeight = rend.bounds.size.y;
            }

            float targetHeight = GetTargetHeightForTree(treeType);

            if (currentHeight > 0.05f && currentHeight < 6.5f)
            {
                float factor = targetHeight / currentHeight;
                transform.localScale = transform.localScale * factor;
            }
            else if (Mathf.Abs(transform.lossyScale.y) < 3.5f)
            {
                float currentY = Mathf.Max(0.1f, Mathf.Abs(transform.lossyScale.y));
                float factor = targetHeight / currentY;
                transform.localScale = transform.localScale * factor;
            }

            if (interactDistance < 3.2f)
            {
                interactDistance = 3.2f;
            }

            Terrain terrain = Terrain.activeTerrain;
            if (terrain == null) terrain = Object.FindFirstObjectByType<Terrain>();

            if (terrain != null && rend != null)
            {
                float terrainY = terrain.SampleHeight(transform.position) + terrain.transform.position.y;
                if (rend.bounds.min.y < terrainY)
                {
                    float deltaY = terrainY - rend.bounds.min.y;
                    transform.position += Vector3.up * deltaY;
                }
            }
        }

        private float GetTargetHeightForTree(TreeType type)
        {
            switch (type)
            {
                case TreeType.Beringin:
                    return 12.0f;
                case TreeType.Ulin:
                    return 11.5f;
                case TreeType.Merbau:
                    return 11.0f;
                case TreeType.Jati:
                    return 10.5f;
                case TreeType.Mahoni:
                    return 10.0f;
                case TreeType.Gaharu:
                    return 10.0f;
                case TreeType.Bambu:
                    return 9.0f;
                default:
                    return 10.5f;
            }
        }

        private void ApplyTreeTypeDefaults()
        {
            switch (treeType)
            {
                case TreeType.Ulin:
                    treeName = "Pohon Ulin";
                    category = TreeCategory.Legal;
                    maxHP = 150;
                    woodReward = 15;
                    seedlingReward = 1;
                    break;

                case TreeType.Merbau:
                    treeName = "Pohon Merbau";
                    category = TreeCategory.Legal;
                    maxHP = 130;
                    woodReward = 13;
                    seedlingReward = 1;
                    break;

                case TreeType.Jati:
                    treeName = "Pohon Jati";
                    category = TreeCategory.Legal;
                    maxHP = 100;
                    woodReward = 10;
                    seedlingReward = 1;
                    break;

                case TreeType.Bambu:
                    treeName = "Pohon Bambu";
                    category = TreeCategory.Legal;
                    maxHP = 70;
                    woodReward = 9;
                    seedlingReward = 1;
                    break;

                case TreeType.Beringin:
                    treeName = "Pohon Beringin";
                    category = TreeCategory.Protected;
                    maxHP = 170;
                    woodReward = 0;
                    seedlingReward = 0;
                    break;

                case TreeType.Gaharu:
                    treeName = "Pohon Gaharu";
                    category = TreeCategory.Protected;
                    maxHP = 136;
                    woodReward = 0;
                    seedlingReward = 0;
                    break;

                case TreeType.Mahoni:
                    treeName = "Pohon Mahoni";
                    category = TreeCategory.Protected;
                    maxHP = 120;
                    woodReward = 0;
                    seedlingReward = 0;
                    break;
            }
            currentHP = maxHP;
        }

        private void Start()
        {
            ApplyTreeTypeDefaults();
            if (startScale == Vector3.zero)
            {
                NormalizeTreeScale();
                startPosition = transform.position;
                startRotation = transform.rotation;
                startScale = transform.localScale;
                if (startScale == Vector3.zero) startScale = Vector3.one;
            }
            ResetTree(false);

            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) playerTransform = p.transform;
        }

        private void Update()
        {
            if (isFelled)
            {
                if (respawnTimer > 0f)
                {
                    respawnTimer -= Time.deltaTime;
                    if (respawnTimer <= 0f)
                    {
                        ResetTree(true);
                    }
                }
                return;
            }

            if (playerTransform == null)
            {
                GameObject p = GameObject.FindGameObjectWithTag("Player");
                if (p != null) playerTransform = p.transform;
                return;
            }

            Vector3 diff = playerTransform.position - transform.position;
            diff.y = 0;
            isPlayerNearby = (diff.magnitude <= interactDistance);

            if (isPlayerNearby)
            {
                if (PlayerController.Instance != null && PlayerController.Instance.IsInDialogue) return;

                var keyboard = Keyboard.current;
                var mouse = Mouse.current;

                bool attackTriggered = (keyboard != null && keyboard.eKey.wasPressedThisFrame)
                    || (mouse != null && mouse.leftButton.wasPressedThisFrame)
                    || Input.GetKeyDown(KeyCode.E)
                    || Input.GetMouseButtonDown(0);

                if (attackTriggered && Time.time - lastHitTime >= hitCooldown)
                {
                    HitTree();
                }
            }
        }

        public void RevealClassification()
        {
            isClassificationRevealed = true;
        }

        private void HitTree()
        {
            lastHitTime = Time.time;
            AudioManager.GetOrCreate().PlayChopWood(transform.position);

            if (category == TreeCategory.Protected)
            {
                StartCoroutine(ShakeRoutine());
                Debug.LogWarning($"<color=red>[Pohon Dilindungi] Kamu memukul {treeName}! Babi hutan seketika mengamuk!</color>");
                if (Gameplay2Manager.Instance != null)
                {
                    Gameplay2Manager.Instance.TriggerProtectedTreeAggro();
                }
                return;
            }

            int totalDamage = 20;

            if (Gameplay2Manager.Instance != null)
            {
                if (Gameplay2Manager.Instance.wargaNPC != null &&
                    Gameplay2Manager.Instance.wargaNPC.isRecruited &&
                    !Gameplay2Manager.Instance.wargaNPC.isDead)
                {
                    totalDamage += Gameplay2Manager.Instance.wargaNPC.attackDamage;
                }

                if (Gameplay2Manager.Instance.mahasiswaNPC != null &&
                    Gameplay2Manager.Instance.mahasiswaNPC.isRecruited &&
                    !Gameplay2Manager.Instance.mahasiswaNPC.isDead)
                {
                    totalDamage += Gameplay2Manager.Instance.mahasiswaNPC.attackDamage;
                }
            }

            currentHP -= totalDamage;
            StartCoroutine(ShakeRoutine());

            Debug.Log($"<color=green>[Tebang Bersama] {treeName} terkena {totalDamage} damage! Sisa HP: {currentHP}/{maxHP}</color>");

            if (currentHP <= 0)
            {
                FellTree();
            }
        }

        private IEnumerator ShakeRoutine()
        {
            Vector3 orig = transform.position;
            for (int i = 0; i < 5; i++)
            {
                transform.position = orig + new Vector3(Random.Range(-0.08f, 0.08f), 0, Random.Range(-0.08f, 0.08f));
                yield return new WaitForSeconds(0.02f);
            }
            transform.position = orig;
        }

        private void FellTree()
        {
            isFelled = true;
            isPlayerNearby = false;
            respawnTimer = respawnCooldown;
            Debug.Log($"<color=green>[Pohon Tumbang] {treeName} tumbang! Mendapatkan {woodReward} Balok & {seedlingReward} Bibit. Akan muncul kembali dalam {respawnCooldown} detik.</color>");

            if (Gameplay2Manager.Instance != null)
            {
                Gameplay2Manager.Instance.AddWoodAndSeedling(woodReward, seedlingReward);
            }

            if (respawnRoutine != null)
            {
                StopCoroutine(respawnRoutine);
            }
            respawnRoutine = StartCoroutine(FellAndRespawnRoutine());
        }

        private IEnumerator FellAndRespawnRoutine()
        {
            float fallDuration = 0.8f;
            float elapsed = 0f;
            Quaternion initialRot = transform.rotation;
            Quaternion targetRot = initialRot * Quaternion.Euler(70f, 0f, 0f);

            while (elapsed < fallDuration)
            {
                transform.rotation = Quaternion.Slerp(initialRot, targetRot, elapsed / fallDuration);
                elapsed += Time.deltaTime;
                yield return null;
            }

            SetTreeVisualsActive(false);

            yield return new WaitForSeconds(respawnCooldown);

            ResetTree(true);
        }

        private void SetTreeVisualsActive(bool active)
        {
            Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
            foreach (var r in renderers)
            {
                r.enabled = active;
            }

            Collider[] colliders = GetComponentsInChildren<Collider>(true);
            foreach (var c in colliders)
            {
                c.enabled = active;
            }
        }

        public void ResetTree(bool playGrowAnimation = false)
        {
            if (respawnRoutine != null)
            {
                StopCoroutine(respawnRoutine);
                respawnRoutine = null;
            }

            isFelled = false;
            respawnTimer = 0f;
            currentHP = maxHP;

            if (Gameplay2Manager.Instance != null && Gameplay2Manager.Instance.wargaNPC != null && Gameplay2Manager.Instance.wargaNPC.isRecruited)
            {
                isClassificationRevealed = true;
            }
            else
            {
                isClassificationRevealed = false;
            }

            transform.position = startPosition;
            transform.rotation = startRotation;
            transform.localScale = startScale;

            SetTreeVisualsActive(true);

            if (playGrowAnimation)
            {
                StartCoroutine(GrowAnimationRoutine());
            }

            Debug.Log($"<color=cyan>[Pohon Respawn] {treeName} telah tumbuh kembali!</color>");
        }

        private IEnumerator GrowAnimationRoutine()
        {
            float duration = 0.5f;
            float elapsed = 0f;
            Vector3 start = startScale * 0.1f;

            while (elapsed < duration)
            {
                transform.localScale = Vector3.Lerp(start, startScale, elapsed / duration);
                elapsed += Time.deltaTime;
                yield return null;
            }
            transform.localScale = startScale;
        }

        private void OnDisable()
        {
            if (respawnRoutine != null)
            {
                StopCoroutine(respawnRoutine);
                respawnRoutine = null;
            }
        }

        private void OnGUI()
        {
            if (isFelled) return;

            if (isPlayerNearby)
            {
                Vector3 screenPos = Camera.main != null ? Camera.main.WorldToScreenPoint(transform.position + Vector3.up * 2f) : Vector3.zero;

                string info = "";
                if (category == TreeCategory.Protected)
                {
                    info = isClassificationRevealed
                        ? $"<color=red><b>[DILINDUNGI]</b> {treeName}\n(JANGAN DITEBANG! Babi Hutan Mengamuk)</color>"
                        : $"{treeName}\n[Klik Kiri / E] Tebang Pohon";
                }
                else
                {
                    info = isClassificationRevealed
                        ? $"<color=green><b>[BOLEH]</b> {treeName} (HP: {currentHP}/{maxHP})\nBalok: +{woodReward} | Bibit: +{seedlingReward}</color>\n[Klik Kiri / E] Tebang Pohon"
                        : $"{treeName} (HP: {currentHP}/{maxHP})\n[Klik Kiri / E] Tebang Pohon";
                }

                GUIStyle style = new GUIStyle(GUI.skin.box);
                style.fontSize = 12;
                style.alignment = TextAnchor.MiddleCenter;

                float boxW = 320;
                float boxH = 55;
                float x = (screenPos.z > 0) ? screenPos.x - boxW / 2 : Screen.width / 2 - boxW / 2;
                float y = (screenPos.z > 0) ? Screen.height - screenPos.y - boxH : Screen.height - 100;

                x = Mathf.Clamp(x, 20, Screen.width - boxW - 20);
                y = Mathf.Clamp(y, 20, Screen.height - boxH - 20);

                GUI.Box(new Rect(x, y, boxW, boxH), info, style);
            }
        }

        private void OnDrawGizmos()
        {
            if (category == TreeCategory.Protected)
            {
                Gizmos.color = Color.red;
                Gizmos.DrawWireSphere(transform.position + Vector3.up * 2f, 0.6f);
            }
            else
            {
                Gizmos.color = Color.green;
                Gizmos.DrawWireSphere(transform.position + Vector3.up * 2f, 0.6f);
            }
        }
    }
}

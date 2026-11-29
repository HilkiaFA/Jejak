using UnityEngine;
using Jejak.Core;

namespace Jejak.Gameplay3
{
    public enum G3NPCType
    {
        Warga,
        Mahasiswa
    }

    public class Gameplay3NPC : MonoBehaviour
    {
        [Header("NPC Profile")]
        public G3NPCType npcType = G3NPCType.Warga;
        public string npcName = "Warga Desa";
        public int maxHP = 50;
        public int currentHP = 50;

        [Header("State")]
        public bool isCollapsed = false;
        public bool isPermanentlyDead = false;
        public float reviveTimer = 15.0f;
        private const float MaxReviveTime = 15.0f;

        [Header("Follow Settings")]
        [SerializeField] private float followSpeed = 4.0f;
        [SerializeField] private float stopDistance = 2.0f;
        [SerializeField] private Vector3 followOffset = new Vector3(-1.2f, 0f, -1.5f);

        private Transform playerTransform;
        private Vector3 spawnPosition;
        private Quaternion spawnRotation;
        private Terrain cachedTerrain;
        private Animator animator;

        private void Awake()
        {
            spawnPosition = transform.position;
            spawnRotation = transform.rotation;
        }

        private void Start()
        {
            animator = GetComponentInChildren<Animator>();
            if (animator == null) animator = GetComponent<Animator>();
            if (animator != null && animator.runtimeAnimatorController == null)
            {
                animator.runtimeAnimatorController = Resources.Load<RuntimeAnimatorController>("Anim_Warga");
            }

            if (npcType == G3NPCType.Warga)
            {
                npcName = "Warga Desa";
                followOffset = new Vector3(-1.2f, 0f, -1.5f);
            }
            else
            {
                npcName = "Mahasiswa";
                followOffset = new Vector3(1.2f, 0f, -1.5f);
            }

            maxHP = 50;
            currentHP = maxHP;
            spawnPosition = transform.position;
            spawnRotation = transform.rotation;

            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) playerTransform = p.transform;

            StickToGround();
        }

        public void SetWalkingAnimation(bool isWalking)
        {
            if (animator != null)
            {
                animator.SetBool("IsWalking", isWalking);
            }
        }

        private Terrain GetTerrain()
        {
            if (cachedTerrain == null)
            {
                cachedTerrain = Terrain.activeTerrain;
                if (cachedTerrain == null)
                {
                    cachedTerrain = Object.FindFirstObjectByType<Terrain>();
                }
            }
            return cachedTerrain;
        }

        private void StickToGround()
        {
            Vector3 pos = transform.position;
            Ray ray = new Ray(pos + Vector3.up * 2f, Vector3.down);
            int layerMask = ~LayerMask.GetMask("Ignore Raycast");
            if (Physics.Raycast(ray, out RaycastHit hit, 10f, layerMask, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.gameObject != gameObject && !hit.collider.transform.IsChildOf(transform))
                {
                    transform.position = new Vector3(pos.x, hit.point.y + 0.02f, pos.z);
                    return;
                }
            }

            Terrain terrain = GetTerrain();
            if (terrain != null)
            {
                float terrainY = terrain.SampleHeight(pos) + terrain.transform.position.y;
                transform.position = new Vector3(pos.x, terrainY + 0.02f, pos.z);
            }
        }

        private void Update()
        {
            if (isPermanentlyDead) return;

            if (isCollapsed)
            {
                HandleReviveTimer();
                return;
            }

            if (playerTransform != null)
            {
                FollowPlayer();
            }
        }

        private void FollowPlayer()
        {
            Vector3 targetPos = playerTransform.position + playerTransform.TransformDirection(followOffset);

            Terrain terrain = GetTerrain();
            if (terrain != null)
            {
                targetPos.y = terrain.SampleHeight(targetPos) + terrain.transform.position.y + 0.02f;
            }

            Vector3 currentPosFlat = new Vector3(transform.position.x, 0f, transform.position.z);
            Vector3 targetPosFlat = new Vector3(targetPos.x, 0f, targetPos.z);
            float dist = Vector3.Distance(currentPosFlat, targetPosFlat);

            if (dist > stopDistance)
            {
                Vector3 moveDir = (targetPosFlat - currentPosFlat).normalized;
                if (moveDir.sqrMagnitude > 0.001f)
                {
                    Quaternion targetRot = Quaternion.LookRotation(moveDir);
                    transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, 8f * Time.deltaTime);
                }
                transform.position = Vector3.MoveTowards(transform.position, targetPos, followSpeed * Time.deltaTime);
                SetWalkingAnimation(true);
            }
            else
            {
                SetWalkingAnimation(false);
            }
            StickToGround();
        }

        public void TakeDamage(int damage)
        {
            if (isCollapsed || isPermanentlyDead) return;

            currentHP -= damage;
            Debug.Log($"<color=orange>[GP3 NPC] {npcName} terkena serudukan! HP: {currentHP}/{maxHP}</color>");

            if (currentHP <= 0)
            {
                Collapse();
            }
        }

        private void Collapse()
        {
            isCollapsed = true;
            currentHP = 0;
            reviveTimer = MaxReviveTime;
            SetWalkingAnimation(false);
            AudioManager.GetOrCreate().PlayDeath(transform.position);

            Debug.Log($"<color=red>[GP3 NPC Tumbang] {npcName} tumbang! Waktu revive di Checkpoint: 15 detik!</color>");

            if (Gameplay3HUD.Instance != null)
            {
                Gameplay3HUD.Instance.ShowBanner($"{npcName} tumbang! Segera lari ke Checkpoint untuk memulihkannya (15s)!", 4f);
            }

            var rend = GetComponent<Renderer>();
            if (rend != null)
            {
                rend.material.color = Color.gray;
            }
        }

        private void HandleReviveTimer()
        {
            reviveTimer -= Time.deltaTime;

            if (reviveTimer <= 0f)
            {
                DiePermanently();
            }
        }

        private void DiePermanently()
        {
            isPermanentlyDead = true;
            isCollapsed = false;
            reviveTimer = 0f;

            Debug.Log($"<color=red>[GP3 NPC Mati Permanen] Waktu revive habis! {npcName} gugur permanen.</color>");

            if (Gameplay3HUD.Instance != null)
            {
                Gameplay3HUD.Instance.ShowBanner($"Waktu habis! {npcName} gugur permanen.", 4f);
            }

            var rend = GetComponent<Renderer>();
            if (rend != null) rend.enabled = false;

            var col = GetComponent<Collider>();
            if (col != null) col.enabled = false;
        }

        public void ReviveAtCheckpoint()
        {
            if (isPermanentlyDead || !isCollapsed) return;

            isCollapsed = false;
            currentHP = maxHP;
            reviveTimer = MaxReviveTime;

            Debug.Log($"<color=green>[GP3 NPC Revive] {npcName} berhasil diselamatkan dan pulih kembali!</color>");

            var rend = GetComponent<Renderer>();
            if (rend != null)
            {
                rend.material.color = Color.white;
                rend.enabled = true;
            }

            var col = GetComponent<Collider>();
            if (col != null) col.enabled = true;
        }

        public void ResetNPC()
        {
            isCollapsed = false;
            isPermanentlyDead = false;
            currentHP = maxHP;
            reviveTimer = MaxReviveTime;
            transform.position = spawnPosition;
            transform.rotation = spawnRotation;
            SetWalkingAnimation(false);
            StickToGround();

            var rend = GetComponent<Renderer>();
            if (rend != null)
            {
                rend.material.color = Color.white;
                rend.enabled = true;
            }

            var col = GetComponent<Collider>();
            if (col != null) col.enabled = true;
        }
    }
}

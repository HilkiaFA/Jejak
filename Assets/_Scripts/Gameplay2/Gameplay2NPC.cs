using UnityEngine;
using Jejak.Core;

namespace Jejak.Gameplay2
{
    public enum NPCType
    {
        Warga,
        Mahasiswa
    }

    public class Gameplay2NPC : MonoBehaviour
    {
        [Header("NPC Profile")]
        public NPCType npcType = NPCType.Warga;
        public string npcName = "Warga Desa";
        public int maxHP = 50;
        public int currentHP = 50;
        public int attackDamage = 3;

        [Header("Status")]
        public bool isRecruited = false;
        public bool isDead = false;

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
            EnsureVisuals();
        }

        private void EnsureVisuals()
        {
            MeshRenderer mr = GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.enabled = false;
                Destroy(mr);
            }
            MeshFilter mf = GetComponent<MeshFilter>();
            if (mf != null)
            {
                mf.sharedMesh = null;
                Destroy(mf);
            }

            CapsuleCollider cc = GetComponent<CapsuleCollider>();
            if (cc != null)
            {
                cc.center = new Vector3(0f, 0.9f, 0f);
                cc.height = 1.8f;
                cc.radius = 0.35f;
            }

            animator = GetComponentInChildren<Animator>();
            if (animator == null)
            {
                animator = GetComponent<Animator>();
            }

            Transform existingModel = transform.Find("CharacterModel");
            if (existingModel == null && (animator == null || transform.childCount == 0))
            {
                GameObject modelPrefab = null;
                if (npcType == NPCType.Mahasiswa)
                {
                    modelPrefab = Resources.Load<GameObject>("male01_2");
                }
                else
                {
                    modelPrefab = Resources.Load<GameObject>("male02_3");
                }

                if (modelPrefab != null)
                {
                    GameObject model = Instantiate(modelPrefab, transform);
                    model.name = "CharacterModel";
                    model.transform.localPosition = Vector3.zero;
                    model.transform.localRotation = Quaternion.identity;
                }
            }

            animator = GetComponentInChildren<Animator>();
            if (animator == null)
            {
                animator = gameObject.AddComponent<Animator>();
            }

            if (animator != null && animator.runtimeAnimatorController == null)
            {
                animator.runtimeAnimatorController = Resources.Load<RuntimeAnimatorController>("Anim_Warga");
            }
        }

        private void Start()
        {
            EnsureVisuals();

            if (npcType == NPCType.Warga)
            {
                npcName = "Warga Desa";
                maxHP = 50;
                attackDamage = 3;
                followOffset = new Vector3(-1.2f, 0f, -1.5f);
            }
            else
            {
                npcName = "Mahasiswa";
                maxHP = 50;
                attackDamage = 10;
                followOffset = new Vector3(1.2f, 0f, -1.5f);
            }

            currentHP = maxHP;
            spawnPosition = transform.position;
            spawnRotation = transform.rotation;
            ResetNPC();

            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) playerTransform = p.transform;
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

        public void SetWalkingAnimation(bool isWalking)
        {
            if (animator != null)
            {
                animator.SetBool("IsWalking", isWalking);
            }
        }

        private void Update()
        {
            if (isDead)
            {
                SetWalkingAnimation(false);
                return;
            }

            if (isRecruited && playerTransform != null)
            {
                FollowPlayer();
            }
            else
            {
                SetWalkingAnimation(false);
                StickToGround();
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

        public void TakeDamage(int dmg)
        {
            if (isDead) return;

            currentHP -= dmg;
            Debug.Log($"<color=orange>[NPC] {npcName} terkena serudukan babi! HP: {currentHP}/{maxHP}</color>");

            if (currentHP <= 0)
            {
                Die();
            }
        }

        private void Die()
        {
            isDead = true;
            isRecruited = false;
            currentHP = 0;
            SetWalkingAnimation(false);
            AudioManager.GetOrCreate().PlayDeath(transform.position);
            Debug.Log($"<color=red>[NPC Mati] {npcName} tewas diseruduk babi hutan!</color>");

            if (Gameplay2HUD.Instance != null)
            {
                Gameplay2HUD.Instance.ShowBanner($"{npcName} gugur diserang babi!", 3.5f);
            }

            SkinnedMeshRenderer[] renderers = GetComponentsInChildren<SkinnedMeshRenderer>(true);
            foreach (var r in renderers)
            {
                r.enabled = false;
            }

            Collider col = GetComponent<Collider>();
            if (col != null) col.enabled = false;
        }

        public void Recruit()
        {
            isRecruited = true;
            Debug.Log($"<color=green>[Rekrut Sukses] {npcName} bergabung membantu MC!</color>");

            if (npcType == NPCType.Warga)
            {
                if (Gameplay2Manager.Instance != null)
                {
                    foreach (var tree in Gameplay2Manager.Instance.trees)
                    {
                        if (tree != null) tree.RevealClassification();
                    }
                }
            }
        }

        public void ResetNPC()
        {
            isRecruited = false;
            isDead = false;
            currentHP = maxHP;
            transform.position = spawnPosition;
            transform.rotation = spawnRotation;
            SetWalkingAnimation(false);
            StickToGround();

            SkinnedMeshRenderer[] renderers = GetComponentsInChildren<SkinnedMeshRenderer>(true);
            foreach (var r in renderers)
            {
                r.enabled = true;
            }

            Collider col = GetComponent<Collider>();
            if (col != null) col.enabled = true;
        }
    }
}

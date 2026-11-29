using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using Jejak.Player;
using Jejak.Core;

namespace Jejak.Gameplay2
{
    public class Gameplay2Boar : MonoBehaviour
    {
        [Header("Settings")]
        [SerializeField] private float speed = 5.0f;
        [SerializeField] private float walkSpeed = 3.0f;
        [SerializeField] private float attackRange = 1.3f;
        [SerializeField] private int attackDamage = 30;
        [SerializeField] private float attackCooldown = 1.5f;

        [Header("Stats")]
        [SerializeField] private int maxHP = 120;
        [SerializeField] private int currentHP = 120;

        private Vector3 startNestPos;
        private Quaternion startNestRot;
        private bool isInvading = false;
        private float lastAttackTime = 0f;
        private float lastHitByPlayerTime = -999f;
        private bool isDead = false;
        private Terrain cachedTerrain;
        private Transform checkpointTransform;
        private int boarIndex = 0;
        private AudioSource boarAudioSource;
        private Animator animator;

        private static Gameplay2Boar[] allBoarsCache;
        private static float lastBoarCacheTime = -1f;

        public int CurrentHP => currentHP;
        public int MaxHP => maxHP;

        private void Start()
        {
            currentHP = maxHP;
            boarIndex = transform.GetSiblingIndex();

            FindCheckpoint();
            animator = GetComponentInChildren<Animator>();

            float angle = boarIndex * 72f * Mathf.Deg2Rad;
            Vector3 offset = new Vector3(Mathf.Cos(angle) * 2.2f, 0f, Mathf.Sin(angle) * 2.2f);
            startNestPos = transform.position + offset;
            startNestRot = transform.rotation;
            transform.position = startNestPos;

            SnapToGround();
            boarAudioSource = AudioManager.GetOrCreate().SetupBoarAudioSource(gameObject);
            SetMovingAnimation(false);
        }

        private void SetMovingAnimation(bool isMoving)
        {
            if (animator != null)
            {
                animator.SetBool("IsMoving", isMoving);
            }
        }

        private void FindCheckpoint()
        {
            GameObject cp = GameObject.Find("Checkpoint");
            if (cp != null) checkpointTransform = cp.transform;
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

        private void SnapToGround()
        {
            Terrain terrain = GetTerrain();
            if (terrain != null)
            {
                float terrainY = terrain.SampleHeight(transform.position) + terrain.transform.position.y;
                transform.position = new Vector3(transform.position.x, terrainY + 0.02f, transform.position.z);

                if (terrain.terrainData != null)
                {
                    Vector3 tPos = terrain.transform.position;
                    Vector3 tSize = terrain.terrainData.size;
                    float normX = (transform.position.x - tPos.x) / tSize.x;
                    float normZ = (transform.position.z - tPos.z) / tSize.z;

                    if (normX >= 0f && normX <= 1f && normZ >= 0f && normZ <= 1f)
                    {
                        Vector3 terrainNormal = terrain.terrainData.GetInterpolatedNormal(normX, normZ);
                        Vector3 forward = transform.forward;
                        Vector3 projectedForward = Vector3.ProjectOnPlane(forward, terrainNormal);
                        if (projectedForward.sqrMagnitude > 0.001f)
                        {
                            transform.rotation = Quaternion.LookRotation(projectedForward.normalized, terrainNormal);
                        }
                    }
                }
            }
        }

        private void Update()
        {
            if (isDead) return;
            if (Gameplay2Manager.Instance == null) return;

            if (checkpointTransform == null) FindCheckpoint();

            CheckPlayerAttackInput();

            if (isInvading)
            {
                ChaseAndAttackTargets();
            }
            else
            {
                transform.position = Vector3.MoveTowards(transform.position, startNestPos, 3f * Time.deltaTime);
                transform.rotation = Quaternion.Slerp(transform.rotation, startNestRot, 5f * Time.deltaTime);
                SnapToGround();
            }

            ApplySeparation();
            EnforceCheckpointBoundary();
        }

        private static Gameplay2Boar[] GetAllBoars()
        {
            if (allBoarsCache == null || Time.time - lastBoarCacheTime > 2.0f)
            {
                allBoarsCache = Object.FindObjectsByType<Gameplay2Boar>(FindObjectsSortMode.None);
                lastBoarCacheTime = Time.time;
            }
            return allBoarsCache;
        }

        private void ApplySeparation()
        {
            Gameplay2Boar[] boars = GetAllBoars();
            if (boars == null) return;

            Vector3 separation = Vector3.zero;
            float separationRadius = 1.8f;

            foreach (var other in boars)
            {
                if (other == null || other == this || other.isDead) continue;

                Vector3 diff = transform.position - other.transform.position;
                diff.y = 0f;
                float dist = diff.magnitude;

                if (dist < separationRadius && dist > 0.001f)
                {
                    float force = (separationRadius - dist) / separationRadius;
                    separation += (diff / dist) * force;
                }
                else if (dist <= 0.001f)
                {
                    float angle = boarIndex * 72f * Mathf.Deg2Rad;
                    separation += new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                }
            }

            if (separation.sqrMagnitude > 0.001f)
            {
                transform.position += separation * (3.5f * Time.deltaTime);
                SnapToGround();
            }
        }

        private void EnforceCheckpointBoundary()
        {
            if (checkpointTransform == null) return;

            Vector3 toBoar = transform.position - checkpointTransform.position;
            toBoar.y = 0f;
            float dist = toBoar.magnitude;
            float safeLimit = 4.8f;

            if (dist < safeLimit)
            {
                Vector3 pushDir = dist > 0.01f ? toBoar.normalized : transform.forward;
                pushDir.y = 0f;
                transform.position = new Vector3(
                    checkpointTransform.position.x + pushDir.x * safeLimit,
                    transform.position.y,
                    checkpointTransform.position.z + pushDir.z * safeLimit
                );
                SnapToGround();
            }
        }

        private void CheckPlayerAttackInput()
        {
            if (PlayerController.Instance != null && PlayerController.Instance.IsInDialogue) return;
            if (Gameplay2Manager.Instance == null || Gameplay2Manager.Instance.playerTransform == null) return;

            float distToPlayer = Vector3.Distance(transform.position, Gameplay2Manager.Instance.playerTransform.position);
            if (distToPlayer > 2.5f) return;

            var keyboard = Keyboard.current;
            var mouse = Mouse.current;

            bool attackTriggered = (keyboard != null && keyboard.eKey.wasPressedThisFrame)
                || (mouse != null && mouse.leftButton.wasPressedThisFrame)
                || Input.GetKeyDown(KeyCode.E)
                || Input.GetMouseButtonDown(0);

            if (attackTriggered && Time.time - lastHitByPlayerTime >= 0.4f)
            {
                lastHitByPlayerTime = Time.time;
                TakeDamageFromPlayer(20);
            }
        }

        public void TakeDamageFromPlayer(int damage)
        {
            if (isDead) return;

            currentHP -= damage;
            StartCoroutine(FlashRedRoutine());

            if (currentHP <= 0)
            {
                Die();
            }
        }

        private IEnumerator FlashRedRoutine()
        {
            var renderer = GetComponentInChildren<Renderer>();
            if (renderer != null)
            {
                Color originalColor = renderer.material.color;
                renderer.material.color = Color.red;
                yield return new WaitForSeconds(0.12f);
                renderer.material.color = originalColor;
            }
        }

        private void Die()
        {
            isDead = true;
            SetMovingAnimation(false);
            if (boarAudioSource != null) boarAudioSource.Stop();
            StartCoroutine(RespawnRoutine());
        }

        private IEnumerator RespawnRoutine()
        {
            var col = GetComponent<Collider>();
            if (col != null) col.enabled = false;

            var rend = GetComponentInChildren<Renderer>();
            if (rend != null) rend.enabled = false;

            yield return new WaitForSeconds(5.0f);

            transform.position = startNestPos;
            transform.rotation = startNestRot;
            SnapToGround();
            currentHP = maxHP;
            isDead = false;

            if (rend != null) rend.enabled = true;
            if (col != null) col.enabled = true;
            if (boarAudioSource != null && !boarAudioSource.isPlaying) boarAudioSource.Play();
        }

        private void ChaseAndAttackTargets()
        {
            Transform bestTarget = null;
            float closestDist = 999f;

            if (!Gameplay2Manager.Instance.isPlayerInCheckpoint && Gameplay2Manager.Instance.playerTransform != null)
            {
                float d = Vector3.Distance(transform.position, Gameplay2Manager.Instance.playerTransform.position);
                if (d < closestDist)
                {
                    closestDist = d;
                    bestTarget = Gameplay2Manager.Instance.playerTransform;
                }
            }

            var warga = Gameplay2Manager.Instance.wargaNPC;
            if (warga != null && warga.isRecruited && !warga.isDead && !Gameplay2Manager.Instance.isPlayerInCheckpoint)
            {
                float d = Vector3.Distance(transform.position, warga.transform.position);
                if (d < closestDist)
                {
                    closestDist = d;
                    bestTarget = warga.transform;
                }
            }

            var mhs = Gameplay2Manager.Instance.mahasiswaNPC;
            if (mhs != null && mhs.isRecruited && !mhs.isDead && !Gameplay2Manager.Instance.isPlayerInCheckpoint)
            {
                float d = Vector3.Distance(transform.position, mhs.transform.position);
                if (d < closestDist)
                {
                    closestDist = d;
                    bestTarget = mhs.transform;
                }
            }

            if (bestTarget != null)
            {
                Vector3 targetPos = bestTarget.position;
                float angleOffset = (boarIndex * 72f) * Mathf.Deg2Rad;
                Vector3 flankOffset = new Vector3(Mathf.Cos(angleOffset), 0, Mathf.Sin(angleOffset)) * 1.5f;
                targetPos += flankOffset;

                Vector3 dir = (targetPos - transform.position);
                dir.y = 0;

                if (dir.magnitude > 0.2f)
                {
                    Quaternion rot = Quaternion.LookRotation(dir.normalized) * Quaternion.Euler(0f, 180f, 0f);
                    transform.rotation = Quaternion.Slerp(transform.rotation, rot, 8f * Time.deltaTime);
                    Vector3 flatTarget = new Vector3(targetPos.x, transform.position.y, targetPos.z);
                    transform.position = Vector3.MoveTowards(transform.position, flatTarget, speed * Time.deltaTime);
                    SnapToGround();
                    SetMovingAnimation(true);
                }
                else
                {
                    SetMovingAnimation(false);
                }

                if (Vector3.Distance(transform.position, bestTarget.position) <= attackRange)
                {
                    if (Time.time - lastAttackTime >= attackCooldown)
                    {
                        PerformAttack(bestTarget);
                    }
                }
            }
            else
            {
                Vector3 dir = (startNestPos - transform.position);
                dir.y = 0;

                if (dir.magnitude > 0.5f)
                {
                    Quaternion rot = Quaternion.LookRotation(dir.normalized) * Quaternion.Euler(0f, 180f, 0f);
                    transform.rotation = Quaternion.Slerp(transform.rotation, rot, 5f * Time.deltaTime);
                    Vector3 flatTarget = new Vector3(startNestPos.x, transform.position.y, startNestPos.z);
                    transform.position = Vector3.MoveTowards(transform.position, flatTarget, walkSpeed * Time.deltaTime);
                    SnapToGround();
                    SetMovingAnimation(true);
                }
                else
                {
                    transform.rotation = Quaternion.Slerp(transform.rotation, startNestRot, 5f * Time.deltaTime);
                    SetMovingAnimation(false);
                }
            }
        }

        private void PerformAttack(Transform target)
        {
            if (Gameplay2Manager.Instance != null && Gameplay2Manager.Instance.isPlayerInCheckpoint)
            {
                return;
            }

            lastAttackTime = Time.time;
            if (animator != null) animator.SetTrigger("Attack");

            if (target == Gameplay2Manager.Instance.playerTransform)
            {
                Gameplay2Manager.Instance.DamageMC(attackDamage);
            }
            else
            {
                Gameplay2NPC npc = target.GetComponent<Gameplay2NPC>();
                if (npc != null)
                {
                    npc.TakeDamage(attackDamage);
                }
            }
        }

        public void StartInvasion()
        {
            isInvading = true;
        }

        public void ResetBoar()
        {
            ResetToNest();
        }

        public void ResetToNest()
        {
            isInvading = false;
            isDead = false;
            currentHP = maxHP;
            transform.position = startNestPos;
            transform.rotation = startNestRot;
            SnapToGround();
            SetMovingAnimation(false);

            var col = GetComponent<Collider>();
            if (col != null) col.enabled = true;

            var rend = GetComponentInChildren<Renderer>();
            if (rend != null) rend.enabled = true;
            if (boarAudioSource != null && !boarAudioSource.isPlaying) boarAudioSource.Play();
        }

        private void OnGUI()
        {
            if (isDead) return;
            if (Gameplay2Manager.Instance == null || Gameplay2Manager.Instance.playerTransform == null) return;

            float dist = Vector3.Distance(transform.position, Gameplay2Manager.Instance.playerTransform.position);
            if (dist <= 2.5f)
            {
                Vector3 screenPos = Camera.main != null ? Camera.main.WorldToScreenPoint(transform.position + Vector3.up * 1.2f) : Vector3.zero;

                if (screenPos.z > 0)
                {
                    GUIStyle style = new GUIStyle(GUI.skin.box);
                    style.fontSize = 12;
                    style.fontStyle = FontStyle.Bold;
                    style.normal.textColor = Color.red;
                    style.alignment = TextAnchor.MiddleCenter;

                    string promptText = $"Babi Hutan\nHP: {currentHP}/{maxHP}\n[Klik Kiri / E] Pukul Kapak (-20)";
                    GUI.Box(new Rect(screenPos.x - 100, Screen.height - screenPos.y - 45, 200, 50), promptText, style);
                }
            }
        }
    }
}

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Jejak.Core;

namespace Jejak.Gameplay3
{
    public class Gameplay3Manager : MonoBehaviour
    {
        public static Gameplay3Manager Instance { get; private set; }

        [Header("Seedlings & Progress")]
        public int seedlingsInventory = 5;
        public int plantedCount = 0;
        public int targetPlantings = 5;

        [Header("Stats MC")]
        public int mcMaxHP = 100;
        public int mcCurrentHP = 100;

        [Header("Entities & Points")]
        public Transform checkpointTransform;
        public Transform playerTransform;
        public Gameplay3NPC wargaNPC;
        public Gameplay3NPC mahasiswaNPC;
        public List<PlantingSpot> plantingSpots = new List<PlantingSpot>();
        public List<Gameplay3Boar> enemies = new List<Gameplay3Boar>();

        [Header("Free Planting Area Settings")]
        [SerializeField] private BoxCollider plantingAreaBox;
        [SerializeField] private float minTreeDistance = 8.0f;
        [SerializeField] private GameObject treePrefab;
        [SerializeField] private GameObject[] treePrefabs;
        private List<Vector3> plantedPositions = new List<Vector3>();
        private List<GameObject> plantedTrees = new List<GameObject>();
        private Terrain cachedTerrain;

        [Header("States")]
        public bool IsPlayerInCheckpoint { get; private set; } = false;
        public bool isGameplayFinished = false;
        private bool isHealingAtCheckpoint = false;
        private bool isPlantingInProgress = false;

        public float MinTreeDistance => minTreeDistance;
        public bool HasActivePlantingZone => (plantingAreaBox != null || PlantingZone.Instance != null);
        public bool IsPlantingInProgress => isPlantingInProgress;

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else Destroy(gameObject);
        }

        private void Start()
        {
            FindSceneReferences();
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

        private void FindSceneReferences()
        {
            if (playerTransform == null)
            {
                GameObject p = GameObject.FindGameObjectWithTag("Player");
                if (p != null) playerTransform = p.transform;
            }

            if (checkpointTransform == null)
            {
                GameObject cp = GameObject.Find("Checkpoint");
                if (cp != null) checkpointTransform = cp.transform;
            }

            Transform rootScope = (transform.parent != null) ? transform.parent : transform;

            wargaNPC = null;
            mahasiswaNPC = null;
            Gameplay3NPC[] npcs = rootScope.GetComponentsInChildren<Gameplay3NPC>(true);
            foreach (var npc in npcs)
            {
                if (npc.npcType == G3NPCType.Warga) wargaNPC = npc;
                else if (npc.npcType == G3NPCType.Mahasiswa) mahasiswaNPC = npc;
            }

            plantingSpots.Clear();
            plantingSpots.AddRange(rootScope.GetComponentsInChildren<PlantingSpot>(true));

            enemies.Clear();
            enemies.AddRange(rootScope.GetComponentsInChildren<Gameplay3Boar>(true));

            if (treePrefab == null)
            {
                treePrefab = Resources.Load<GameObject>("LPW_Tree_C1_9m_01");
            }
            if (treePrefab == null)
            {
                var sceneTree = GameObject.Find("LPW_Tree_C1_9m_01");
                if (sceneTree != null) treePrefab = sceneTree;
            }

            FindPlantingAreaBox(rootScope);
        }

        private void FindPlantingAreaBox(Transform rootScope)
        {
            if (plantingAreaBox == null)
            {
                if (PlantingZone.Instance != null)
                {
                    plantingAreaBox = PlantingZone.Instance.GetComponent<BoxCollider>();
                }
                else
                {
                    var pz = Object.FindFirstObjectByType<PlantingZone>();
                    if (pz != null)
                    {
                        plantingAreaBox = pz.GetComponent<BoxCollider>();
                    }
                }
            }

            if (plantingAreaBox == null)
            {
                var allBoxes = rootScope.GetComponentsInChildren<BoxCollider>(true);
                foreach (var b in allBoxes)
                {
                    string bName = b.gameObject.name.ToLower();
                    if (bName.Contains("plant") || bName.Contains("zone") || bName.Contains("area") || bName.Contains("tanam"))
                    {
                        plantingAreaBox = b;
                        break;
                    }
                }
            }

            if (plantingAreaBox == null)
            {
                var zoneGo = new GameObject("Planting_Zone_Area");
                zoneGo.transform.SetParent(rootScope);
                zoneGo.transform.localPosition = new Vector3(0, 0, 0);
                plantingAreaBox = zoneGo.AddComponent<BoxCollider>();
                plantingAreaBox.size = new Vector3(90f, 30f, 90f);
                plantingAreaBox.center = new Vector3(0, 10f, 0);
                plantingAreaBox.isTrigger = true;
                zoneGo.AddComponent<PlantingZone>();
            }
        }

        public void StartGameplay3(int carriedSeedlings = 5)
        {
            if (transform.parent != null && !transform.parent.gameObject.activeSelf)
            {
                transform.parent.gameObject.SetActive(true);
            }
            gameObject.SetActive(true);

            seedlingsInventory = Mathf.Max(targetPlantings, carriedSeedlings);
            plantedCount = 0;
            mcCurrentHP = mcMaxHP;
            isGameplayFinished = false;
            isPlantingInProgress = false;

            plantedPositions.Clear();
            foreach (var tree in plantedTrees)
            {
                if (tree != null) Destroy(tree);
            }
            plantedTrees.Clear();

            FindSceneReferences();

            if (checkpointTransform != null && playerTransform != null)
            {
                var cc = playerTransform.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
                playerTransform.position = checkpointTransform.position + Vector3.up * 1.5f;
                if (cc != null) cc.enabled = true;

                var pc = playerTransform.GetComponent<Player.PlayerController>();
                if (pc != null) pc.ResetVelocity();
            }

            if (wargaNPC != null) wargaNPC.ResetNPC();
            if (mahasiswaNPC != null) mahasiswaNPC.ResetNPC();

            foreach (var spot in plantingSpots)
            {
                if (spot != null) spot.ResetSpot();
            }

            foreach (var enemy in enemies)
            {
                if (enemy != null) enemy.ResetBoar();
            }

            Debug.Log("<color=green>[Gameplay 3] Dimulai: Pemulihan Hutan!</color>");

            if (Gameplay3HUD.Instance != null)
            {
                Gameplay3HUD.Instance.ShowBanner("GAMEPLAY 3: PEMULIHAN HUTAN!\nTanam seluruh bibit di area hutan bersama Warga & Mahasiswa!", 6f);
            }
        }

        private void Update()
        {
            if (isGameplayFinished) return;

            CheckCheckpointStatus();
            CheckPlantingInput();
        }

        private void CheckPlantingInput()
        {
            if (!CanPlant()) return;

            var kb = Keyboard.current;
            bool ePressed = (kb != null && kb.eKey.wasPressedThisFrame) || Input.GetKeyDown(KeyCode.E);

            if (ePressed)
            {
                TryFreePlant();
            }
        }

        public bool IsInsidePlantingArea(Vector3 worldPos)
        {
            if (plantingAreaBox != null)
            {
                Vector3 localPos = plantingAreaBox.transform.InverseTransformPoint(worldPos);
                Vector3 center = plantingAreaBox.center;
                Vector3 size = plantingAreaBox.size;

                bool inX = Mathf.Abs(localPos.x - center.x) <= (size.x * 0.5f);
                bool inZ = Mathf.Abs(localPos.z - center.z) <= (size.z * 0.5f);
                bool inY = Mathf.Abs(localPos.y - center.y) <= (size.y * 0.5f + 15.0f);
                return inX && inZ && inY;
            }

            if (PlantingZone.Instance != null)
            {
                return PlantingZone.Instance.IsInside(worldPos);
            }

            return true;
        }

        public float GetClosestPlantedTreeDistance(Vector3 worldPos)
        {
            if (plantedPositions.Count == 0) return float.MaxValue;

            float closest = float.MaxValue;
            Vector2 p2 = new Vector2(worldPos.x, worldPos.z);
            foreach (var pos in plantedPositions)
            {
                float d = Vector2.Distance(p2, new Vector2(pos.x, pos.z));
                if (d < closest) closest = d;
            }
            return closest;
        }

        public bool TryFreePlant()
        {
            if (!CanPlant()) return false;
            if (isPlantingInProgress) return false;
            if (playerTransform == null) return false;

            Vector3 playerPos = playerTransform.position;

            if (!IsInsidePlantingArea(playerPos))
            {
                if (Gameplay3HUD.Instance != null)
                {
                    Gameplay3HUD.Instance.ShowBanner("Di luar area penanaman! Masuk ke area hutan untuk menanam.", 3f);
                }
                return false;
            }

            float closestDist = GetClosestPlantedTreeDistance(playerPos);
            if (closestDist < minTreeDistance)
            {
                if (Gameplay3HUD.Instance != null)
                {
                    Gameplay3HUD.Instance.ShowBanner($"Terlalu dekat dengan pohon lain! Beri jarak minimal {minTreeDistance:F0}m (Jarak saat ini: {closestDist:F1}m).", 3f);
                }
                return false;
            }

            isPlantingInProgress = true;

            if (Player.PlayerController.Instance != null)
            {
                Player.PlayerController.Instance.PlayPlantingAnimation(
                    () => ExecutePlant(playerPos),
                    () => { isPlantingInProgress = false; }
                );
            }
            else
            {
                ExecutePlant(playerPos);
                isPlantingInProgress = false;
            }

            return true;
        }

        private void ExecutePlant(Vector3 playerPos)
        {
            Vector3 forwardOffset = (playerTransform != null) ? playerTransform.forward * 1.8f : Vector3.forward * 1.8f;
            Vector3 plantPos = playerPos + forwardOffset;

            Terrain terrain = GetTerrain();
            if (terrain != null)
            {
                float ty = terrain.SampleHeight(plantPos) + terrain.transform.position.y;
                plantPos.y = ty;
            }

            plantedPositions.Add(plantPos);
            seedlingsInventory = Mathf.Max(0, seedlingsInventory - 1);
            plantedCount++;

            SpawnPlantedTree(plantPos);

            Debug.Log($"<color=green>[GP3 Tanam Bebas] Pohon LPW_Tree_C1_9m_01 berhasil ditanam di {plantPos}! Progres: {plantedCount}/{targetPlantings}</color>");

            if (Gameplay3HUD.Instance != null)
            {
                Gameplay3HUD.Instance.ShowBanner($"Bibit Berhasil Ditanam! ({plantedCount}/{targetPlantings})", 3.0f);
            }

            if (plantedCount >= targetPlantings)
            {
                StartCoroutine(EndingRoutine());
            }
        }

        private void SpawnPlantedTree(Vector3 plantPos)
        {
            if (treePrefab == null)
            {
                treePrefab = Resources.Load<GameObject>("LPW_Tree_C1_9m_01");
            }
            if (treePrefab == null)
            {
                var sceneTree = GameObject.Find("LPW_Tree_C1_9m_01");
                if (sceneTree != null) treePrefab = sceneTree;
            }

            GameObject prefabToSpawn = treePrefab;
            if (prefabToSpawn == null && treePrefabs != null && treePrefabs.Length > 0)
            {
                prefabToSpawn = treePrefabs[Random.Range(0, treePrefabs.Length)];
            }

            GameObject spawnedTree = null;
            if (prefabToSpawn != null)
            {
                spawnedTree = Instantiate(prefabToSpawn, plantPos, Quaternion.Euler(0, Random.Range(0f, 360f), 0));
            }
            else
            {
                spawnedTree = CreateDefaultTree(plantPos);
            }

            if (spawnedTree != null)
            {
                spawnedTree.name = $"PlantedTree_{plantedCount}";
                Transform rootScope = (transform.parent != null) ? transform.parent : transform;
                spawnedTree.transform.SetParent(rootScope);
                plantedTrees.Add(spawnedTree);
                StartCoroutine(GrowTreeRoutine(spawnedTree.transform));
            }
        }

        private IEnumerator GrowTreeRoutine(Transform treeTransform)
        {
            if (treeTransform == null) yield break;
            Vector3 targetScale = treeTransform.localScale;
            treeTransform.localScale = targetScale * 0.05f;

            float duration = 1.4f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                if (treeTransform == null) yield break;
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                float ease = 1f - Mathf.Pow(1f - t, 3);
                treeTransform.localScale = Vector3.Lerp(targetScale * 0.05f, targetScale, ease);
                yield return null;
            }
            if (treeTransform != null) treeTransform.localScale = targetScale;
        }

        private GameObject CreateDefaultTree(Vector3 plantPos)
        {
            GameObject tree = new GameObject("PlantedSapling");
            tree.transform.position = plantPos;

            GameObject trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            trunk.name = "Trunk";
            trunk.transform.SetParent(tree.transform);
            trunk.transform.localPosition = new Vector3(0, 0.8f, 0);
            trunk.transform.localScale = new Vector3(0.2f, 0.8f, 0.2f);
            var trunkRend = trunk.GetComponent<Renderer>();
            if (trunkRend != null) trunkRend.material.color = new Color(0.4f, 0.22f, 0.1f);
            Collider col1 = trunk.GetComponent<Collider>();
            if (col1 != null) Destroy(col1);

            GameObject crown = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            crown.name = "Crown";
            crown.transform.SetParent(tree.transform);
            crown.transform.localPosition = new Vector3(0, 2.0f, 0);
            crown.transform.localScale = new Vector3(1.4f, 1.6f, 1.4f);
            var crownRend = crown.GetComponent<Renderer>();
            if (crownRend != null) crownRend.material.color = new Color(0.15f, 0.7f, 0.2f);
            Collider col2 = crown.GetComponent<Collider>();
            if (col2 != null) Destroy(col2);

            return tree;
        }

        private void CheckCheckpointStatus()
        {
            if (checkpointTransform == null || playerTransform == null) return;

            Vector3 diff = playerTransform.position - checkpointTransform.position;
            diff.y = 0;
            IsPlayerInCheckpoint = (diff.magnitude <= 3.8f);

            if (IsPlayerInCheckpoint)
            {
                ApplyCheckpointHealing();
            }
            else
            {
                isHealingAtCheckpoint = false;
            }
        }

        private void ApplyCheckpointHealing()
        {
            bool healedSomeone = false;

            if (mcCurrentHP < mcMaxHP)
            {
                mcCurrentHP = mcMaxHP;
                healedSomeone = true;
            }

            if (wargaNPC != null && wargaNPC.isCollapsed && !wargaNPC.isPermanentlyDead)
            {
                wargaNPC.ReviveAtCheckpoint();
                healedSomeone = true;
            }

            if (mahasiswaNPC != null && mahasiswaNPC.isCollapsed && !mahasiswaNPC.isPermanentlyDead)
            {
                mahasiswaNPC.ReviveAtCheckpoint();
                healedSomeone = true;
            }

            if (healedSomeone && !isHealingAtCheckpoint)
            {
                isHealingAtCheckpoint = true;
                if (Gameplay3HUD.Instance != null)
                {
                    Gameplay3HUD.Instance.ShowBanner("Checkpoint Aman: Kondisi Dipulihkan & NPC Bangkit Kembali!", 3.5f);
                }
            }
        }

        public bool CanPlant()
        {
            return (seedlingsInventory > 0 && plantedCount < targetPlantings && !isGameplayFinished);
        }

        public void OnSeedlingPlanted(PlantingSpot spot)
        {
            seedlingsInventory = Mathf.Max(0, seedlingsInventory - 1);
            plantedCount++;

            Debug.Log($"<color=green>[GP3 Tanam] Bibit berhasil ditanam! Progres: {plantedCount}/{targetPlantings}</color>");

            if (Gameplay3HUD.Instance != null)
            {
                Gameplay3HUD.Instance.ShowBanner($"Bibit Berhasil Ditanam! Lokasi ({plantedCount}/{targetPlantings})", 3.5f);
            }

            if (plantedCount >= targetPlantings)
            {
                StartCoroutine(EndingRoutine());
            }
        }

        public void DamageMC(int damage)
        {
            if (IsPlayerInCheckpoint || isGameplayFinished) return;

            mcCurrentHP -= damage;
            Debug.Log($"<color=red>[GP3 MC Rusak] Diseruduk babi! HP: {mcCurrentHP}/{mcMaxHP}</color>");

            if (Gameplay3HUD.Instance != null)
            {
                Gameplay3HUD.Instance.TriggerHitFlash();
            }

            if (mcCurrentHP <= 0)
            {
                mcCurrentHP = 0;
                AudioManager.GetOrCreate().PlayDeath(playerTransform != null ? playerTransform.position : (Vector3?)null);
                StartCoroutine(MCDeathRoutine());
            }
        }

        private IEnumerator MCDeathRoutine()
        {
            Debug.Log("<color=red>[GP3 MC Pingsan] Kembali ke Checkpoint...</color>");

            if (Gameplay3HUD.Instance != null)
            {
                Gameplay3HUD.Instance.ShowBanner("MC Pingsan! Dievakuasi ke Checkpoint...", 3.5f);
            }

            yield return new WaitForSeconds(2.0f);

            mcCurrentHP = mcMaxHP;

            foreach (var e in enemies)
            {
                if (e != null) e.ResetBoar();
            }

            if (checkpointTransform != null && playerTransform != null)
            {
                var cc = playerTransform.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
                playerTransform.position = checkpointTransform.position + Vector3.up * 1.5f;
                if (cc != null) cc.enabled = true;

                var pc = playerTransform.GetComponent<Player.PlayerController>();
                if (pc != null) pc.ResetVelocity();
                IsPlayerInCheckpoint = true;
            }
        }

        private IEnumerator EndingRoutine()
        {
            isGameplayFinished = true;
            Debug.Log("<color=green>[GAMEPLAY 3 SELESAI] Seluruh 5 bibit berhasil ditanam! Menuju Scene_Future.</color>");

            if (Gameplay3HUD.Instance != null)
            {
                Gameplay3HUD.Instance.TriggerEnding();
            }
            else
            {
                Core.SceneTransitionManager.GetOrCreate().TransitionToFutureScene(1.3f);
            }

            yield return null;
        }
    }
}

using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Jejak.Gameplay3
{
    public class Gameplay3HUD : MonoBehaviour
    {
        public static Gameplay3HUD Instance { get; private set; }

        private float redBorderAlpha = 0f;
        private string bannerMessage = "";
        private float bannerTimer = 0f;

        private bool isEnding = false;

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else Destroy(gameObject);
        }

        private void Update()
        {
            if (bannerTimer > 0f)
            {
                bannerTimer -= Time.deltaTime;
                if (bannerTimer <= 0f) bannerMessage = "";
            }

            if (redBorderAlpha > 0f)
            {
                redBorderAlpha = Mathf.MoveTowards(redBorderAlpha, 0f, 1.5f * Time.deltaTime);
            }
        }

        public void ShowBanner(string msg, float duration = 3.5f)
        {
            if (isEnding) return;
            bannerMessage = msg;
            bannerTimer = duration;
        }

        public void TriggerHitFlash()
        {
            if (isEnding) return;
            redBorderAlpha = 0.8f;
        }

        public void TriggerEnding()
        {
            isEnding = true;
            bannerMessage = "";
            Jejak.Core.SceneTransitionManager.GetOrCreate().TransitionToFutureScene(1.3f);
        }

        private void OnGUI()
        {
            if (Gameplay3Manager.Instance == null) return;
            if (!Gameplay3Manager.Instance.gameObject.activeInHierarchy) return;
            if (isEnding) return;

            if (redBorderAlpha > 0.05f)
            {
                Color oldC = GUI.color;
                GUI.color = new Color(1f, 0f, 0f, redBorderAlpha);
                int bw = 24;
                GUI.DrawTexture(new Rect(0, 0, Screen.width, bw), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(0, Screen.height - bw, Screen.width, bw), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(0, 0, bw, Screen.height), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(Screen.width - bw, 0, bw, Screen.height), Texture2D.whiteTexture);
                GUI.color = oldC;
            }

            DrawMainHUD();
            DrawPlantingPrompt();

            if (!string.IsNullOrEmpty(bannerMessage))
            {
                GUIStyle bStyle = new GUIStyle(GUI.skin.box);
                bStyle.fontSize = 15;
                bStyle.fontStyle = FontStyle.Bold;
                bStyle.alignment = TextAnchor.MiddleCenter;

                GUI.color = Color.yellow;
                GUI.Box(new Rect(Screen.width / 2 - 320, 25, 640, 65), bannerMessage, bStyle);
                GUI.color = Color.white;
            }
        }

        private void DrawPlantingPrompt()
        {
            if (Gameplay3Manager.Instance == null) return;
            if (!Gameplay3Manager.Instance.CanPlant()) return;

            Transform p = Gameplay3Manager.Instance.playerTransform;
            if (p == null) return;

            Vector3 playerPos = p.position;
            bool isInside = Gameplay3Manager.Instance.IsInsidePlantingArea(playerPos);
            float closestDist = Gameplay3Manager.Instance.GetClosestPlantedTreeDistance(playerPos);
            float minDist = Gameplay3Manager.Instance.MinTreeDistance;
            bool isPlanting = Gameplay3Manager.Instance.IsPlantingInProgress;

            string promptText;
            Color boxColor;

            if (isPlanting)
            {
                promptText = "Sedang Menanam Bibit Pohon...";
                boxColor = new Color(0.2f, 0.9f, 0.4f, 0.95f);
            }
            else if (!isInside)
            {
                promptText = "Cari Area Penanaman Hutan untuk Menanam";
                boxColor = new Color(0.6f, 0.7f, 0.8f, 0.85f);
            }
            else if (closestDist < minDist)
            {
                promptText = $"[Terlalu Dekat] Beri jarak minimal {minDist:F0}m (Saat ini: {closestDist:F1}m)";
                boxColor = new Color(0.9f, 0.65f, 0.2f, 0.85f);
            }
            else
            {
                promptText = "[Tekan E] Tanam Bibit di Sini";
                boxColor = new Color(0.2f, 0.85f, 0.3f, 0.9f);
            }

            GUIStyle style = new GUIStyle(GUI.skin.box);
            style.fontSize = 14;
            style.fontStyle = FontStyle.Bold;
            style.alignment = TextAnchor.MiddleCenter;
            style.normal.textColor = Color.white;

            float bw = 440;
            float bh = 42;
            float bx = Screen.width / 2 - bw / 2;
            float by = Screen.height - 110;

            Color oldC = GUI.color;
            GUI.color = boxColor;
            GUI.Box(new Rect(bx, by, bw, bh), promptText, style);
            GUI.color = oldC;
        }

        private void DrawMainHUD()
        {
            int planted = Gameplay3Manager.Instance.plantedCount;
            int target = Gameplay3Manager.Instance.targetPlantings;
            int seeds = Gameplay3Manager.Instance.seedlingsInventory;

            GUIStyle boxStyle = new GUIStyle(GUI.skin.box);
            boxStyle.fontSize = 13;
            boxStyle.fontStyle = FontStyle.Bold;
            boxStyle.alignment = TextAnchor.MiddleLeft;

            GUILayout.BeginArea(new Rect(20, 20, 310, 160), boxStyle);
            GUILayout.Space(4);
            GUILayout.Label($"Lokasi Ditanam : <b><color=green>{planted} / {target}</color></b>");
            GUILayout.Label($"Sisa Bibit : <b>{seeds}</b>");
            GUILayout.Label($"HP MC : <b>{Gameplay3Manager.Instance.mcCurrentHP}/{Gameplay3Manager.Instance.mcMaxHP}</b>");

            var w = Gameplay3Manager.Instance.wargaNPC;
            string wText = "Tidak Ada";
            if (w != null)
            {
                if (w.isPermanentlyDead) wText = "<color=gray>Gugur Permanen</color>";
                else if (w.isCollapsed) wText = $"<color=red>TUMBANG ({Mathf.CeilToInt(w.reviveTimer)}s)!</color>";
                else wText = $"<color=green>{w.currentHP}/{w.maxHP}</color>";
            }
            GUILayout.Label($"Warga : <b>{wText}</b>");

            var m = Gameplay3Manager.Instance.mahasiswaNPC;
            string mText = "Tidak Ada";
            if (m != null)
            {
                if (m.isPermanentlyDead) mText = "<color=gray>Gugur Permanen</color>";
                else if (m.isCollapsed) mText = $"<color=red>TUMBANG ({Mathf.CeilToInt(m.reviveTimer)}s)!</color>";
                else mText = $"<color=green>{m.currentHP}/{m.maxHP}</color>";
            }
            GUILayout.Label($"Mahasiswa : <b>{mText}</b>");

            if (Gameplay3Manager.Instance.IsPlayerInCheckpoint)
            {
                GUI.color = Color.green;
                GUILayout.Label("Status: <b>DI CHECKPOINT (AMAN)</b>");
                GUI.color = Color.white;
            }
            GUILayout.EndArea();
        }
    }
}

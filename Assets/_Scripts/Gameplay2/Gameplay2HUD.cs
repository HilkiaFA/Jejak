using UnityEngine;
using UnityEngine.InputSystem;
using Jejak.Player;

namespace Jejak.Gameplay2
{
    public class Gameplay2HUD : MonoBehaviour
    {
        public static Gameplay2HUD Instance { get; private set; }

        private float redBorderAlpha = 0f;
        private string bannerMessage = "";
        private float bannerTimer = 0f;

        private Gameplay2NPC nearbyNPC = null;
        private Gameplay2NPC currentInteractingNPC = null;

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

            CheckNPCProximity();

            if (nearbyNPC != null && currentInteractingNPC == null)
            {
                var kb = Keyboard.current;
                bool ePressed = (kb != null && kb.eKey.wasPressedThisFrame) || Input.GetKeyDown(KeyCode.E);
                if (ePressed)
                {
                    OpenDialogue(nearbyNPC);
                }
            }

            if (currentInteractingNPC != null)
            {
                var kb = Keyboard.current;
                bool escPressed = (kb != null && kb.escapeKey.wasPressedThisFrame) || Input.GetKeyDown(KeyCode.Escape);
                if (escPressed)
                {
                    CloseDialogue();
                    return;
                }

                bool opt1Pressed = (kb != null && (kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame))
                    || Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1);
                bool opt2Pressed = (kb != null && (kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame))
                    || Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2);

                if (opt1Pressed)
                {
                    SelectOption(1);
                }
                else if (opt2Pressed)
                {
                    SelectOption(2);
                }
            }

            if (Gameplay2Manager.Instance != null &&
                Gameplay2Manager.Instance.currentWood >= Gameplay2Manager.Instance.targetWood &&
                Gameplay2Manager.Instance.isPlayerInCheckpoint &&
                Gameplay2Manager.Instance.currentPhase != G2Phase.Finished)
            {
                var kb = Keyboard.current;
                bool submitPressed = (kb != null && kb.eKey.wasPressedThisFrame) || Input.GetKeyDown(KeyCode.E);
                if (submitPressed)
                {
                    Gameplay2Manager.Instance.SubmitWoodAndBuildBridge();
                }
            }
        }

        private void OnDisable()
        {
            if (currentInteractingNPC != null)
            {
                CloseDialogue();
            }
        }

        public void OpenDialogue(Gameplay2NPC npc)
        {
            currentInteractingNPC = npc;
            if (PlayerController.Instance != null)
            {
                PlayerController.Instance.SetDialogueMode(true);
            }
            else
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }

        public void CloseDialogue()
        {
            currentInteractingNPC = null;
            if (PlayerController.Instance != null)
            {
                PlayerController.Instance.SetDialogueMode(false);
            }
            else
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        private void CheckNPCProximity()
        {
            if (Gameplay2Manager.Instance == null || Gameplay2Manager.Instance.playerTransform == null) return;

            Transform pt = Gameplay2Manager.Instance.playerTransform;
            nearbyNPC = null;

            var warga = Gameplay2Manager.Instance.wargaNPC;
            if (warga != null && !warga.isRecruited && !warga.isDead)
            {
                if (Vector3.Distance(pt.position, warga.transform.position) <= 2.5f)
                {
                    nearbyNPC = warga;
                    return;
                }
            }

            var mhs = Gameplay2Manager.Instance.mahasiswaNPC;
            if (mhs != null && !mhs.isRecruited && !mhs.isDead)
            {
                if (Vector3.Distance(pt.position, mhs.transform.position) <= 2.5f)
                {
                    nearbyNPC = mhs;
                    return;
                }
            }

            if (currentInteractingNPC != null)
            {
                if (Vector3.Distance(pt.position, currentInteractingNPC.transform.position) > 4.0f || currentInteractingNPC.isDead)
                {
                    CloseDialogue();
                }
            }
        }

        public void SelectOption(int option)
        {
            if (currentInteractingNPC == null) return;

            if (option == 1)
            {
                if (currentInteractingNPC.npcType == NPCType.Warga)
                {
                    currentInteractingNPC.Recruit();
                    ShowBanner("Warga Bergabung! Ulin, Merbau, Jati, dan Bambu boleh ditebang. Beringin, Gaharu, dan Mahoni jangan.", 6f);
                }
                else
                {
                    currentInteractingNPC.Recruit();
                    ShowBanner("Mahasiswa Bergabung! Siap membantu menebang pohon yang diperbolehkan.", 5f);
                }
            }
            else
            {
                if (currentInteractingNPC.npcType == NPCType.Warga)
                {
                    ShowBanner("Warga: \"Ya sudah, hati-hati. Kalau berubah pikiran, saya di sini.\"", 3f);
                }
                else
                {
                    ShowBanner("Mahasiswa: \"Oke, Kak. Kalau butuh bantuan, panggil aku.\"", 3f);
                }
            }
            CloseDialogue();
        }

        public void ShowBanner(string msg, float duration = 3.5f)
        {
            bannerMessage = msg;
            bannerTimer = duration;
        }

        public void TriggerHitFlash()
        {
            redBorderAlpha = 0.8f;
        }

        private void OnGUI()
        {
            if (Gameplay2Manager.Instance == null) return;
            if (!Gameplay2Manager.Instance.gameObject.activeInHierarchy) return;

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

            int wood = Gameplay2Manager.Instance.currentWood;
            int targetWood = Gameplay2Manager.Instance.targetWood;
            int seedlings = Gameplay2Manager.Instance.currentSeedlings;
            float timer = Mathf.Max(0, Gameplay2Manager.Instance.remainingTime);
            int min = Mathf.FloorToInt(timer / 60f);
            int sec = Mathf.FloorToInt(timer % 60f);
            string timeStr = string.Format("{0:00}:{1:00}", min, sec);

            GUIStyle boxStyle = new GUIStyle(GUI.skin.box);
            boxStyle.fontSize = 13;
            boxStyle.fontStyle = FontStyle.Bold;
            boxStyle.alignment = TextAnchor.MiddleLeft;

            GUILayout.BeginArea(new Rect(20, 20, 300, 165), boxStyle);
            GUILayout.Space(4);
            GUILayout.Label($"Balok : <b>{wood} / {targetWood}</b> | Bibit : <b>{seedlings}</b>");

            if (Gameplay2Manager.Instance.currentPhase == G2Phase.InvasionPeriod)
            {
                GUI.color = Color.red;
                GUILayout.Label($"INVASI : <b>{timeStr}</b>");
                GUI.color = Color.white;
            }
            else if (Gameplay2Manager.Instance.currentPhase == G2Phase.EnragedInvasion)
            {
                GUI.color = Color.red;
                GUILayout.Label($"BABI MENGAMUK : <b>{timeStr}</b>");
                GUI.color = Color.white;
            }
            else
            {
                GUILayout.Label($"Waktu Aman : <b>{timeStr}</b>");
            }

            GUILayout.Label($"HP MC : <b>{Gameplay2Manager.Instance.mcCurrentHP}/{Gameplay2Manager.Instance.mcMaxHP}</b>");

            var w = Gameplay2Manager.Instance.wargaNPC;
            string wStatus = (w == null) ? "Tidak Ada" : w.isDead ? "<color=red>Gugur</color>" : w.isRecruited ? $"<color=green>{w.currentHP}/{w.maxHP}</color>" : "<color=yellow>Belum Rekrut</color>";
            GUILayout.Label($"Warga : <b>{wStatus}</b> (Bantuan +3 DMG)");

            var m = Gameplay2Manager.Instance.mahasiswaNPC;
            string mStatus = (m == null) ? "Tidak Ada" : m.isDead ? "<color=red>Gugur</color>" : m.isRecruited ? $"<color=green>{m.currentHP}/{m.maxHP}</color>" : "<color=yellow>Belum Rekrut</color>";
            GUILayout.Label($"Mahasiswa : <b>{mStatus}</b> (Bantuan +10 DMG)");
            GUILayout.EndArea();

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

            if (nearbyNPC != null && currentInteractingNPC == null)
            {
                Vector3 screenPos = Camera.main != null ? Camera.main.WorldToScreenPoint(nearbyNPC.transform.position + Vector3.up * 2f) : Vector3.zero;

                if (screenPos.z > 0)
                {
                    GUIStyle promptStyle = new GUIStyle(GUI.skin.box);
                    promptStyle.fontSize = 13;
                    promptStyle.fontStyle = FontStyle.Bold;
                    promptStyle.alignment = TextAnchor.MiddleCenter;

                    float bw = 260;
                    float bh = 40;
                    float px = screenPos.x - bw / 2;
                    float py = Screen.height - screenPos.y - bh;

                    px = Mathf.Clamp(px, 20, Screen.width - bw - 20);
                    py = Mathf.Clamp(py, 20, Screen.height - bh - 20);

                    GUI.Box(new Rect(px, py, bw, bh), $"[Tekan E] Bicara dengan {nearbyNPC.npcName}", promptStyle);
                }
            }

            if (currentInteractingNPC != null)
            {
                GUIStyle dBox = new GUIStyle(GUI.skin.box);
                dBox.fontSize = 14;
                dBox.fontStyle = FontStyle.Bold;

                float bw = 640;
                float bh = 220;
                float bx = Screen.width / 2 - bw / 2;
                float by = Screen.height - bh - 30;

                GUILayout.BeginArea(new Rect(bx, by, bw, bh), dBox);
                GUILayout.Space(6);

                GUIStyle nameStyle = new GUIStyle(GUI.skin.label);
                nameStyle.fontSize = 15;
                nameStyle.fontStyle = FontStyle.Bold;
                nameStyle.normal.textColor = Color.yellow;

                GUIStyle textStyle = new GUIStyle(GUI.skin.label);
                textStyle.fontSize = 13;
                textStyle.wordWrap = true;

                GUIStyle btnStyle = new GUIStyle(GUI.skin.button);
                btnStyle.fontSize = 13;
                btnStyle.fontStyle = FontStyle.Bold;
                btnStyle.wordWrap = true;
                btnStyle.alignment = TextAnchor.MiddleLeft;
                btnStyle.padding = new RectOffset(12, 12, 6, 6);

                if (currentInteractingNPC.npcType == NPCType.Warga)
                {
                    GUILayout.Label("Warga Desa:", nameStyle);
                    GUILayout.Label("\"Mau menebang pohon lagi, Nak? Hutan ini sudah banyak yang rusak.\"", textStyle);
                    GUILayout.Space(8);
                    if (GUILayout.Button("1. [Ajak Kerja Sama] \"Bukan, Pak. Saya mau memperbaiki jembatan tanpa merusak hutan. Mau bantu?\"", btnStyle, GUILayout.Height(44)))
                    {
                        SelectOption(1);
                    }
                    GUILayout.Space(4);
                    if (GUILayout.Button("2. [Tidak Jadi] \"Tidak jadi, Pak. Saya jalan sendiri saja.\"", btnStyle, GUILayout.Height(36)))
                    {
                        SelectOption(2);
                    }
                }
                else
                {
                    GUILayout.Label("Mahasiswa:", nameStyle);
                    GUILayout.Label("\"Kak, mau bangun jembatan? Aku bisa bantu nebang.\"", textStyle);
                    GUILayout.Space(8);
                    if (GUILayout.Button("1. [Ajak Kerja Sama] \"Boleh. Tapi kita hanya tebang pohon yang diperbolehkan, ya.\"", btnStyle, GUILayout.Height(44)))
                    {
                        SelectOption(1);
                    }
                    GUILayout.Space(4);
                    if (GUILayout.Button("2. [Tidak Jadi] \"Tidak usah, aku bisa sendiri.\"", btnStyle, GUILayout.Height(36)))
                    {
                        SelectOption(2);
                    }
                }

                GUIStyle footerStyle = new GUIStyle(GUI.skin.label);
                footerStyle.fontSize = 11;
                footerStyle.normal.textColor = Color.gray;
                footerStyle.alignment = TextAnchor.MiddleRight;
                GUILayout.Label("[Klik pilihan di atas atau tekan tombol 1 / 2 | ESC: Batal]", footerStyle);

                GUILayout.EndArea();
            }

            if (Gameplay2Manager.Instance.currentWood >= Gameplay2Manager.Instance.targetWood &&
                Gameplay2Manager.Instance.isPlayerInCheckpoint &&
                Gameplay2Manager.Instance.currentPhase != G2Phase.Finished)
            {
                GUIStyle pStyle = new GUIStyle(GUI.skin.box);
                pStyle.fontSize = 15;
                pStyle.fontStyle = FontStyle.Bold;
                pStyle.alignment = TextAnchor.MiddleCenter;
                GUI.color = Color.green;
                GUI.Box(new Rect(Screen.width / 2 - 280, Screen.height - 90, 560, 48), "[TEKAN E] Serahkan 100 Balok & Bangun Jembatan Gotong Royong!", pStyle);
                GUI.color = Color.white;
            }
        }
    }
}

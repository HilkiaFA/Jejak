using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Jejak.UI
{
    public class MainMenuManager : MonoBehaviour
    {
        [Header("Scene Configuration")]
        [SerializeField] private string targetSceneName = "Scene_Past";

        [Header("Background Design")]
        [SerializeField] private Sprite backgroundSprite;
        [SerializeField] private Color backgroundColor = new Color(0.08f, 0.12f, 0.14f, 1f);
        [SerializeField] private bool useBackgroundSprite = true;

        [Header("Title Design")]
        [SerializeField] private string titleText = "JEJAK";
        [SerializeField] private Sprite titleLogoSprite;
        [SerializeField] private Color titleColor = new Color(0.95f, 0.85f, 0.45f, 1f);
        [SerializeField] private int titleFontSize = 76;
        [SerializeField] private Font titleFont;

        [Header("Subtitle Design")]
        [SerializeField] private string subtitleText = "Petualangan Konservasi & Eksplorasi Alam";
        [SerializeField] private Color subtitleColor = new Color(0.85f, 0.92f, 0.85f, 0.9f);
        [SerializeField] private int subtitleFontSize = 22;
        [SerializeField] private Font subtitleFont;

        [Header("Menu Card Panel")]
        [SerializeField] private bool showPanel = true;
        [SerializeField] private Color panelColor = new Color(0f, 0f, 0f, 0.5f);
        [SerializeField] private Sprite panelSprite;

        [Header("Play Button Design (Main)")]
        [SerializeField] private string playButtonText = "MAIN";
        [SerializeField] private Sprite playButtonSprite;
        [SerializeField] private Color playButtonNormalColor = new Color(0.18f, 0.58f, 0.34f, 1f);
        [SerializeField] private Color playButtonHighlightedColor = new Color(0.24f, 0.72f, 0.42f, 1f);
        [SerializeField] private Color playButtonPressedColor = new Color(0.12f, 0.42f, 0.24f, 1f);
        [SerializeField] private Color playButtonTextColor = Color.white;
        [SerializeField] private int playButtonFontSize = 28;
        [SerializeField] private Vector2 playButtonSize = new Vector2(300f, 65f);

        [Header("Exit Button Design (Keluar)")]
        [SerializeField] private string exitButtonText = "KELUAR";
        [SerializeField] private Sprite exitButtonSprite;
        [SerializeField] private Color exitButtonNormalColor = new Color(0.65f, 0.22f, 0.22f, 1f);
        [SerializeField] private Color exitButtonHighlightedColor = new Color(0.8f, 0.28f, 0.28f, 1f);
        [SerializeField] private Color exitButtonPressedColor = new Color(0.48f, 0.15f, 0.15f, 1f);
        [SerializeField] private Color exitButtonTextColor = Color.white;
        [SerializeField] private int exitButtonFontSize = 28;
        [SerializeField] private Vector2 exitButtonSize = new Vector2(300f, 65f);

        [Header("Footer Note")]
        [SerializeField] private string footerText = "Tekan ESC untuk keluar";
        [SerializeField] private Color footerColor = new Color(0.7f, 0.7f, 0.7f, 0.6f);
        [SerializeField] private int footerFontSize = 16;

        [Header("Audio Configuration")]
        [SerializeField] private AudioClip backgroundMusic;
        [SerializeField] private AudioClip buttonClickSFX;
        [Range(0f, 1f)] [SerializeField] private float musicVolume = 0.5f;
        [Range(0f, 1f)] [SerializeField] private float sfxVolume = 1f;

        [Header("UI Component References")]
        [SerializeField] private Image backgroundImage;
        [SerializeField] private Image panelImage;
        [SerializeField] private Image logoImage;
        [SerializeField] private Text titleLabel;
        [SerializeField] private Text subtitleLabel;
        [SerializeField] private Button playButton;
        [SerializeField] private Text playButtonLabel;
        [SerializeField] private Button exitButton;
        [SerializeField] private Text exitButtonLabel;
        [SerializeField] private Text footerLabel;
        [SerializeField] private AudioSource audioSource;

        private void Awake()
        {
            EnsureUIHierarchy();
            ApplyDesign();
        }

        private void Start()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            if (playButton != null)
            {
                playButton.onClick.RemoveAllListeners();
                playButton.onClick.AddListener(PlayGame);
            }

            if (exitButton != null)
            {
                exitButton.onClick.RemoveAllListeners();
                exitButton.onClick.AddListener(ExitGame);
            }

            SetupAudio();
        }

        private void Update()
        {
            if (Cursor.lockState != CursorLockMode.None)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }

#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                ExitGame();
            }
#else
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                ExitGame();
            }
#endif
        }

        private void SetupAudio()
        {
            if (backgroundMusic == null) return;

            if (audioSource == null)
            {
                audioSource = GetComponent<AudioSource>();
                if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
            }

            audioSource.clip = backgroundMusic;
            audioSource.loop = true;
            audioSource.volume = musicVolume;
            audioSource.playOnAwake = false;
            audioSource.Play();
        }

        public void PlayGame()
        {
            PlaySFX();
            SceneManager.LoadScene(targetSceneName);
        }

        public void ExitGame()
        {
            PlaySFX();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void PlaySFX()
        {
            if (buttonClickSFX == null) return;

            if (audioSource == null)
            {
                audioSource = GetComponent<AudioSource>();
                if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
            }

            audioSource.PlayOneShot(buttonClickSFX, sfxVolume);
        }

        [ContextMenu("Apply Design")]
        public void ApplyDesign()
        {
            if (backgroundImage != null)
            {
                if (useBackgroundSprite && backgroundSprite != null)
                {
                    backgroundImage.sprite = backgroundSprite;
                    backgroundImage.color = Color.white;
                }
                else
                {
                    backgroundImage.sprite = null;
                    backgroundImage.color = backgroundColor;
                }
            }

            if (panelImage != null)
            {
                panelImage.gameObject.SetActive(showPanel);
                panelImage.color = panelColor;
                if (panelSprite != null) panelImage.sprite = panelSprite;
            }

            if (logoImage != null)
            {
                if (titleLogoSprite != null)
                {
                    logoImage.gameObject.SetActive(true);
                    logoImage.sprite = titleLogoSprite;
                }
                else
                {
                    logoImage.gameObject.SetActive(false);
                }
            }

            if (titleLabel != null)
            {
                titleLabel.text = titleText;
                titleLabel.color = titleColor;
                titleLabel.fontSize = titleFontSize;
                if (titleFont != null) titleLabel.font = titleFont;
            }

            if (subtitleLabel != null)
            {
                subtitleLabel.text = subtitleText;
                subtitleLabel.color = subtitleColor;
                subtitleLabel.fontSize = subtitleFontSize;
                if (subtitleFont != null) subtitleLabel.font = subtitleFont;
            }

            if (playButton != null)
            {
                RectTransform rt = playButton.GetComponent<RectTransform>();
                if (rt != null) rt.sizeDelta = playButtonSize;

                Image btnImg = playButton.GetComponent<Image>();
                if (btnImg != null && playButtonSprite != null)
                {
                    btnImg.sprite = playButtonSprite;
                }

                ColorBlock cb = playButton.colors;
                cb.normalColor = playButtonNormalColor;
                cb.highlightedColor = playButtonHighlightedColor;
                cb.pressedColor = playButtonPressedColor;
                cb.selectedColor = playButtonHighlightedColor;
                cb.colorMultiplier = 1f;
                playButton.colors = cb;
            }

            if (playButtonLabel != null)
            {
                playButtonLabel.text = playButtonText;
                playButtonLabel.color = playButtonTextColor;
                playButtonLabel.fontSize = playButtonFontSize;
                if (titleFont != null) playButtonLabel.font = titleFont;
            }

            if (exitButton != null)
            {
                RectTransform rt = exitButton.GetComponent<RectTransform>();
                if (rt != null) rt.sizeDelta = exitButtonSize;

                Image btnImg = exitButton.GetComponent<Image>();
                if (btnImg != null && exitButtonSprite != null)
                {
                    btnImg.sprite = exitButtonSprite;
                }

                ColorBlock cb = exitButton.colors;
                cb.normalColor = exitButtonNormalColor;
                cb.highlightedColor = exitButtonHighlightedColor;
                cb.pressedColor = exitButtonPressedColor;
                cb.selectedColor = exitButtonHighlightedColor;
                cb.colorMultiplier = 1f;
                exitButton.colors = cb;
            }

            if (exitButtonLabel != null)
            {
                exitButtonLabel.text = exitButtonText;
                exitButtonLabel.color = exitButtonTextColor;
                exitButtonLabel.fontSize = exitButtonFontSize;
                if (titleFont != null) exitButtonLabel.font = titleFont;
            }

            if (footerLabel != null)
            {
                footerLabel.text = footerText;
                footerLabel.color = footerColor;
                footerLabel.fontSize = footerFontSize;
            }
        }

        public void EnsureUIHierarchy()
        {
            if (backgroundImage != null && playButton != null && exitButton != null)
            {
                return;
            }

            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas == null)
            {
                canvas = Object.FindFirstObjectByType<Canvas>();
            }

            if (canvas == null)
            {
                GameObject canvasObj = new GameObject("Canvas");
                canvas = canvasObj.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080);
                scaler.matchWidthOrHeight = 0.5f;
                canvasObj.AddComponent<GraphicRaycaster>();
            }

            Transform canvasTr = canvas.transform;

            if (backgroundImage == null)
            {
                Transform bgTr = canvasTr.Find("Background");
                if (bgTr == null)
                {
                    GameObject bgObj = new GameObject("Background");
                    bgObj.transform.SetParent(canvasTr, false);
                    backgroundImage = bgObj.AddComponent<Image>();
                    RectTransform rt = bgObj.GetComponent<RectTransform>();
                    rt.anchorMin = Vector2.zero;
                    rt.anchorMax = Vector2.one;
                    rt.sizeDelta = Vector2.zero;
                    bgObj.transform.SetAsFirstSibling();
                }
                else
                {
                    backgroundImage = bgTr.GetComponent<Image>();
                }
            }

            Transform panelTr = canvasTr.Find("Panel_Menu");
            if (panelTr == null)
            {
                GameObject panelObj = new GameObject("Panel_Menu");
                panelObj.transform.SetParent(canvasTr, false);
                panelImage = panelObj.AddComponent<Image>();
                RectTransform rt = panelObj.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(650f, 600f);
                panelTr = panelObj.transform;
            }
            else
            {
                panelImage = panelTr.GetComponent<Image>();
            }

            if (titleLabel == null)
            {
                Transform tTr = panelTr.Find("Text_Title");
                if (tTr == null)
                {
                    GameObject tObj = new GameObject("Text_Title");
                    tObj.transform.SetParent(panelTr, false);
                    titleLabel = tObj.AddComponent<Text>();
                    titleLabel.alignment = TextAnchor.MiddleCenter;
                    titleLabel.fontStyle = FontStyle.Bold;
                    RectTransform rt = tObj.GetComponent<RectTransform>();
                    rt.anchorMin = new Vector2(0.5f, 1f);
                    rt.anchorMax = new Vector2(0.5f, 1f);
                    rt.pivot = new Vector2(0.5f, 1f);
                    rt.anchoredPosition = new Vector2(0f, -40f);
                    rt.sizeDelta = new Vector2(600f, 90f);
                }
                else
                {
                    titleLabel = tTr.GetComponent<Text>();
                }
            }

            if (subtitleLabel == null)
            {
                Transform sTr = panelTr.Find("Text_Subtitle");
                if (sTr == null)
                {
                    GameObject sObj = new GameObject("Text_Subtitle");
                    sObj.transform.SetParent(panelTr, false);
                    subtitleLabel = sObj.AddComponent<Text>();
                    subtitleLabel.alignment = TextAnchor.MiddleCenter;
                    RectTransform rt = sObj.GetComponent<RectTransform>();
                    rt.anchorMin = new Vector2(0.5f, 1f);
                    rt.anchorMax = new Vector2(0.5f, 1f);
                    rt.pivot = new Vector2(0.5f, 1f);
                    rt.anchoredPosition = new Vector2(0f, -135f);
                    rt.sizeDelta = new Vector2(600f, 50f);
                }
                else
                {
                    subtitleLabel = sTr.GetComponent<Text>();
                }
            }

            Transform btnContainer = panelTr.Find("ButtonContainer");
            if (btnContainer == null)
            {
                GameObject bcObj = new GameObject("ButtonContainer");
                bcObj.transform.SetParent(panelTr, false);
                VerticalLayoutGroup vlg = bcObj.AddComponent<VerticalLayoutGroup>();
                vlg.spacing = 25f;
                vlg.childAlignment = TextAnchor.MiddleCenter;
                vlg.childControlWidth = false;
                vlg.childControlHeight = false;
                vlg.childForceExpandWidth = false;
                vlg.childForceExpandHeight = false;
                RectTransform rt = bcObj.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(0f, -40f);
                rt.sizeDelta = new Vector2(400f, 220f);
                btnContainer = bcObj.transform;
            }

            if (playButton == null)
            {
                Transform pTr = btnContainer.Find("Button_Play");
                if (pTr == null)
                {
                    GameObject pObj = new GameObject("Button_Play");
                    pObj.transform.SetParent(btnContainer, false);
                    pObj.AddComponent<Image>();
                    playButton = pObj.AddComponent<Button>();
                    RectTransform rt = pObj.GetComponent<RectTransform>();
                    rt.sizeDelta = playButtonSize;

                    GameObject txtObj = new GameObject("Text");
                    txtObj.transform.SetParent(pObj.transform, false);
                    playButtonLabel = txtObj.AddComponent<Text>();
                    playButtonLabel.alignment = TextAnchor.MiddleCenter;
                    playButtonLabel.fontStyle = FontStyle.Bold;
                    RectTransform trt = txtObj.GetComponent<RectTransform>();
                    trt.anchorMin = Vector2.zero;
                    trt.anchorMax = Vector2.one;
                    trt.sizeDelta = Vector2.zero;
                }
                else
                {
                    playButton = pTr.GetComponent<Button>();
                    playButtonLabel = pTr.GetComponentInChildren<Text>();
                }
            }

            if (exitButton == null)
            {
                Transform eTr = btnContainer.Find("Button_Exit");
                if (eTr == null)
                {
                    GameObject eObj = new GameObject("Button_Exit");
                    eObj.transform.SetParent(btnContainer, false);
                    eObj.AddComponent<Image>();
                    exitButton = eObj.AddComponent<Button>();
                    RectTransform rt = eObj.GetComponent<RectTransform>();
                    rt.sizeDelta = exitButtonSize;

                    GameObject txtObj = new GameObject("Text");
                    txtObj.transform.SetParent(eObj.transform, false);
                    exitButtonLabel = txtObj.AddComponent<Text>();
                    exitButtonLabel.alignment = TextAnchor.MiddleCenter;
                    exitButtonLabel.fontStyle = FontStyle.Bold;
                    RectTransform trt = txtObj.GetComponent<RectTransform>();
                    trt.anchorMin = Vector2.zero;
                    trt.anchorMax = Vector2.one;
                    trt.sizeDelta = Vector2.zero;
                }
                else
                {
                    exitButton = eTr.GetComponent<Button>();
                    exitButtonLabel = eTr.GetComponentInChildren<Text>();
                }
            }

            if (footerLabel == null)
            {
                Transform fTr = panelTr.Find("Text_Footer");
                if (fTr == null)
                {
                    GameObject fObj = new GameObject("Text_Footer");
                    fObj.transform.SetParent(panelTr, false);
                    footerLabel = fObj.AddComponent<Text>();
                    footerLabel.alignment = TextAnchor.MiddleCenter;
                    RectTransform rt = fObj.GetComponent<RectTransform>();
                    rt.anchorMin = new Vector2(0.5f, 0f);
                    rt.anchorMax = new Vector2(0.5f, 0f);
                    rt.pivot = new Vector2(0.5f, 0f);
                    rt.anchoredPosition = new Vector2(0f, 25f);
                    rt.sizeDelta = new Vector2(600f, 35f);
                }
                else
                {
                    footerLabel = fTr.GetComponent<Text>();
                }
            }

            UnityEngine.EventSystems.EventSystem es = Object.FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>();
            if (es == null)
            {
                GameObject esObj = new GameObject("EventSystem");
                esObj.AddComponent<UnityEngine.EventSystems.EventSystem>();
                esObj.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
            }
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            ApplyDesign();
        }
#endif
    }
}

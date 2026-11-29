using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;
using UnityEngine.InputSystem;
using Jejak.Player;
using Jejak.Gameplay1;
using Jejak.Gameplay2;
using Jejak.Gameplay3;

namespace Jejak.Core
{
    public class CutsceneVideoManager : MonoBehaviour
    {
        public static CutsceneVideoManager Instance { get; private set; }

        public enum ActiveVideo
        {
            None,
            IntroVideo,
            OutroVideo,
            Gameplay3Video
        }

        [Header("Video Player and UI")]
        [SerializeField] private VideoPlayer videoPlayer;
        [SerializeField] private GameObject videoScreenUI;

        [Header("Video Clips")]
        [SerializeField] private VideoClip introVideoClip;
        [SerializeField] private VideoClip outroVideoClip;
        [SerializeField] private VideoClip gameplay3VideoClip;

        [Header("Gameplay Objects and Groups")]
        [SerializeField] private GameObject playerObject;
        [SerializeField] private GameObject pastWorldGroup;
        [SerializeField] private GameObject gameplay1Group;
        [SerializeField] private GameObject gameplay2Group;
        [SerializeField] private GameObject gameplay3Group;

        [Header("Skip Settings")]
        [SerializeField] private bool allowSkip = true;

        private ActiveVideo currentActiveVideo = ActiveVideo.None;
        private float videoStartTime = 0f;
        private bool hasVideoStarted = false;

        private RenderTexture cutsceneRenderTexture;
        private RawImage videoDisplayRawImage;
        private int storedSeedlingsForGP3 = 5;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else
            {
                Destroy(gameObject);
                return;
            }

            FindVideoPlayerComponent();
            FindSceneReferences();
            PrepareCutsceneDisplay();
        }

        private void FindVideoPlayerComponent()
        {
            if (videoPlayer == null) videoPlayer = GetComponent<VideoPlayer>();
            if (videoPlayer == null) videoPlayer = GetComponentInChildren<VideoPlayer>();
            if (videoPlayer == null) videoPlayer = gameObject.AddComponent<VideoPlayer>();

            videoPlayer.playOnAwake = false;
            videoPlayer.waitForFirstFrame = true;
            videoPlayer.aspectRatio = VideoAspectRatio.FitInside;
            videoPlayer.isLooping = false;
        }

        private void FindSceneReferences()
        {
            if (playerObject == null)
            {
                playerObject = GameObject.FindGameObjectWithTag("Player");
            }
            if (gameplay1Group == null)
            {
                gameplay1Group = GameObject.Find("Gameplay1_Group");
            }
            if (gameplay2Group == null)
            {
                gameplay2Group = GameObject.Find("Gameplay2_Group");
            }
            if (gameplay3Group == null)
            {
                gameplay3Group = GameObject.Find("Gameplay3_Group");
            }
        }

        private void PrepareCutsceneDisplay()
        {
            ConfigureCameraAndPlayer(false);

            if (gameplay1Group != null) gameplay1Group.SetActive(false);
            if (gameplay2Group != null) gameplay2Group.SetActive(false);
            if (gameplay3Group != null) gameplay3Group.SetActive(false);

            EnsureCutsceneUI();

            SetupVideoSource(introVideoClip, "Closing PKKMB 2.mp4");
            if (videoPlayer != null)
            {
                videoPlayer.Prepare();
            }
        }

        private void EnsureCutsceneUI()
        {
            if (videoScreenUI == null)
            {
                var canvasObj = GameObject.Find("Canvas");
                if (canvasObj != null && canvasObj.GetComponent<Canvas>() != null)
                {
                    videoScreenUI = canvasObj;
                }
            }

            if (videoScreenUI == null)
            {
                videoScreenUI = new GameObject("Canvas_Cutscene");
                videoScreenUI.layer = 5;
            }

            videoScreenUI.SetActive(true);

            Canvas canvas = videoScreenUI.GetComponent<Canvas>();
            if (canvas == null) canvas = videoScreenUI.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.overrideSorting = true;
            canvas.sortingOrder = 999;

            var scaler = videoScreenUI.GetComponent<CanvasScaler>();
            if (scaler == null) scaler = videoScreenUI.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            var raycaster = videoScreenUI.GetComponent<GraphicRaycaster>();
            if (raycaster == null) raycaster = videoScreenUI.AddComponent<GraphicRaycaster>();

            Transform bgTr = videoScreenUI.transform.Find("BlackBackdrop");
            if (bgTr == null)
            {
                GameObject bgObj = new GameObject("BlackBackdrop");
                bgObj.transform.SetParent(videoScreenUI.transform, false);
                bgObj.layer = 5;
                var bgImg = bgObj.AddComponent<Image>();
                bgImg.color = Color.black;
                bgImg.raycastTarget = false;
                RectTransform rt = bgObj.GetComponent<RectTransform>();
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.sizeDelta = Vector2.zero;
                bgObj.transform.SetAsFirstSibling();
            }

            Transform vidTr = videoScreenUI.transform.Find("VideoRawImage");
            if (vidTr == null)
            {
                GameObject vidObj = new GameObject("VideoRawImage");
                vidObj.transform.SetParent(videoScreenUI.transform, false);
                vidObj.layer = 5;
                videoDisplayRawImage = vidObj.AddComponent<RawImage>();
                videoDisplayRawImage.color = Color.white;
                videoDisplayRawImage.raycastTarget = false;

                var fitter = vidObj.AddComponent<AspectRatioFitter>();
                fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
                fitter.aspectRatio = 16f / 9f;

                RectTransform rt = vidObj.GetComponent<RectTransform>();
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.sizeDelta = Vector2.zero;
            }
            else
            {
                videoDisplayRawImage = vidTr.GetComponent<RawImage>();
            }

            EnsureRenderTexture();

            Transform hintTr = videoScreenUI.transform.Find("Text_SkipHint");
            if (hintTr == null)
            {
                GameObject hintObj = new GameObject("Text_SkipHint");
                hintObj.transform.SetParent(videoScreenUI.transform, false);
                hintObj.layer = 5;
                var txt = hintObj.AddComponent<Text>();
                txt.text = "[SPASI] Lewati Cutscene";
                txt.alignment = TextAnchor.LowerRight;
                txt.fontSize = 20;
                txt.fontStyle = FontStyle.Bold;
                txt.color = new Color(1f, 1f, 1f, 0.75f);
                txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                RectTransform rt = hintObj.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(1f, 0f);
                rt.anchorMax = new Vector2(1f, 0f);
                rt.pivot = new Vector2(1f, 0f);
                rt.anchoredPosition = new Vector2(-40f, 35f);
                rt.sizeDelta = new Vector2(350f, 50f);
                hintObj.transform.SetAsLastSibling();
            }
            else
            {
                hintTr.SetAsLastSibling();
            }
        }

        private void EnsureRenderTexture()
        {
            if (cutsceneRenderTexture == null)
            {
                cutsceneRenderTexture = new RenderTexture(1920, 1080, 0, RenderTextureFormat.ARGB32);
                cutsceneRenderTexture.name = "CutsceneRenderTexture";
                cutsceneRenderTexture.Create();
            }

            if (videoDisplayRawImage != null)
            {
                videoDisplayRawImage.texture = cutsceneRenderTexture;
            }

            if (videoPlayer != null)
            {
                videoPlayer.renderMode = VideoRenderMode.RenderTexture;
                videoPlayer.targetTexture = cutsceneRenderTexture;
            }
        }

        private void Start()
        {
            PlayIntroCutscene();
        }

        private void Update()
        {
            if (currentActiveVideo == ActiveVideo.None) return;

            if (videoPlayer != null)
            {
                if (!hasVideoStarted)
                {
                    if (videoPlayer.isPlaying || videoPlayer.time > 0.05f || videoPlayer.frame > 0)
                    {
                        hasVideoStarted = true;
                    }
                }

                if (hasVideoStarted)
                {
                    bool isVideoFinished = false;

                    if (!videoPlayer.isPlaying && videoPlayer.isPrepared && (Time.time - videoStartTime > 0.8f))
                    {
                        isVideoFinished = true;
                    }
                    else if (videoPlayer.length > 0 && videoPlayer.time >= (videoPlayer.length - 0.2f))
                    {
                        isVideoFinished = true;
                    }
                    else if (videoPlayer.frameCount > 0 && videoPlayer.frame > 0 && (ulong)videoPlayer.frame >= (videoPlayer.frameCount - 2))
                    {
                        isVideoFinished = true;
                    }
                    else if (videoPlayer.length > 0 && (Time.time - videoStartTime) >= ((float)videoPlayer.length + 0.5f))
                    {
                        isVideoFinished = true;
                    }

                    if (isVideoFinished)
                    {
                        Debug.Log("<color=cyan>[Cutscene] Video selesai diputar secara alami, beralih ke dunia permainan.</color>");
                        TriggerVideoFinished();
                        return;
                    }
                }
                else
                {
                    if (videoPlayer.length > 0 && (Time.time - videoStartTime) >= ((float)videoPlayer.length + 2.0f))
                    {
                        TriggerVideoFinished();
                        return;
                    }
                }
            }

            if (allowSkip && (Time.time - videoStartTime > 1.0f))
            {
                var keyboard = Keyboard.current;
                bool skipPressed = (keyboard != null && (keyboard.spaceKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame))
                    || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Escape);

                if (skipPressed)
                {
                    Debug.Log("<color=yellow>[Cutscene] Video dilewati (Skip)!</color>");
                    TriggerVideoFinished();
                }
            }
        }

        private void TriggerVideoFinished()
        {
            if (currentActiveVideo == ActiveVideo.IntroVideo)
            {
                FinishIntroVideo();
            }
            else if (currentActiveVideo == ActiveVideo.OutroVideo)
            {
                FinishOutroVideo();
            }
            else if (currentActiveVideo == ActiveVideo.Gameplay3Video)
            {
                FinishGameplay3Video();
            }
        }

        public void PlayIntroCutscene()
        {
            currentActiveVideo = ActiveVideo.IntroVideo;
            videoStartTime = Time.time;
            hasVideoStarted = false;

            PrepareCutsceneDisplay();

            bool videoReady = SetupVideoSource(introVideoClip, "Closing PKKMB 2.mp4");

            if (videoReady)
            {
                if (videoScreenUI != null) videoScreenUI.SetActive(true);

                videoPlayer.enabled = true;
                videoPlayer.loopPointReached -= OnIntroVideoFinished;
                videoPlayer.loopPointReached += OnIntroVideoFinished;
                videoPlayer.errorReceived -= OnVideoError;
                videoPlayer.errorReceived += OnVideoError;
                videoPlayer.Play();
                Debug.Log("<color=cyan>[Cutscene] Memutar Video 1 (Intro Bagian B)...</color>");
            }
            else
            {
                Debug.LogWarning("[Cutscene] File Video 1 tidak ditemukan. Langsung memulai Gameplay 1.");
                FinishIntroVideo();
            }
        }

        private bool SetupVideoSource(VideoClip clip, string fallbackFileName)
        {
            EnsureRenderTexture();

            videoPlayer.enabled = true;
            videoPlayer.isLooping = false;
            videoPlayer.renderMode = VideoRenderMode.RenderTexture;
            videoPlayer.targetTexture = cutsceneRenderTexture;

            var audioSrc = GetComponent<AudioSource>();
            if (audioSrc == null) audioSrc = gameObject.AddComponent<AudioSource>();
            audioSrc.playOnAwake = false;
            audioSrc.volume = 1f;
            videoPlayer.audioOutputMode = VideoAudioOutputMode.AudioSource;
            videoPlayer.EnableAudioTrack(0, true);
            videoPlayer.SetTargetAudioSource(0, audioSrc);

            if (clip != null)
            {
                videoPlayer.source = VideoSource.VideoClip;
                videoPlayer.clip = clip;
                return true;
            }

            string filePath = Path.Combine(Application.dataPath, "Color", fallbackFileName);
            if (File.Exists(filePath))
            {
                videoPlayer.source = VideoSource.Url;
                videoPlayer.url = filePath;
                return true;
            }

            string altPath = Path.Combine(Application.dataPath, "Color", "Closing PKKMB 2.mp4");
            if (File.Exists(altPath))
            {
                videoPlayer.source = VideoSource.Url;
                videoPlayer.url = altPath;
                return true;
            }

            string altPath2 = Path.Combine(Application.dataPath, "Color", "Closing PKKMB.mp4");
            if (File.Exists(altPath2))
            {
                videoPlayer.source = VideoSource.Url;
                videoPlayer.url = altPath2;
                return true;
            }

            return false;
        }

        private void ConfigureCameraAndPlayer(bool enablePlayerControls)
        {
            if (playerObject == null) playerObject = GameObject.FindGameObjectWithTag("Player");
            if (playerObject == null) return;

            var cc = playerObject.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = enablePlayerControls;

            var pc = playerObject.GetComponent<PlayerController>();
            if (pc != null) pc.enabled = enablePlayerControls;

            var fpc = playerObject.GetComponent<FirstPersonController>();
            if (fpc != null)
            {
                fpc.cameraCanMove = enablePlayerControls;
                fpc.enableJump = enablePlayerControls;
                fpc.enableCrouch = enablePlayerControls;
            }

            var playerCanvases = playerObject.GetComponentsInChildren<Canvas>(true);
            foreach (var c in playerCanvases)
            {
                c.enabled = enablePlayerControls;
            }
        }

        private void OnIntroVideoFinished(VideoPlayer source)
        {
            FinishIntroVideo();
        }

        private void OnVideoError(VideoPlayer source, string message)
        {
            Debug.LogWarning("[Cutscene] Video playback error: " + message);
            TriggerVideoFinished();
        }

        private void FinishIntroVideo()
        {
            if (currentActiveVideo != ActiveVideo.IntroVideo) return;
            currentActiveVideo = ActiveVideo.None;

            if (videoPlayer != null)
            {
                videoPlayer.loopPointReached -= OnIntroVideoFinished;
                videoPlayer.errorReceived -= OnVideoError;
                videoPlayer.Stop();
                videoPlayer.enabled = false;
            }

            if (videoScreenUI != null) videoScreenUI.SetActive(false);

            StartPastGameplay1();
        }

        public void StartPastGameplay1()
        {
            ConfigureCameraAndPlayer(true);

            if (pastWorldGroup != null) pastWorldGroup.SetActive(true);
            if (gameplay1Group != null) gameplay1Group.SetActive(true);
            if (gameplay2Group != null) gameplay2Group.SetActive(false);
            if (gameplay3Group != null) gameplay3Group.SetActive(false);

            Debug.Log("<color=green>[Gameplay] Karakter terbangun di MASA LALU! Memulai Gameplay 1.</color>");

            if (Gameplay1Manager.Instance != null)
            {
                Gameplay1Manager.Instance.gameObject.SetActive(true);
                Gameplay1Manager.Instance.StartGameplay1();
            }
        }

        public void PlayOutroCutscene()
        {
            currentActiveVideo = ActiveVideo.OutroVideo;
            videoStartTime = Time.time;
            hasVideoStarted = false;

            PrepareCutsceneDisplay();

            if (pastWorldGroup != null) pastWorldGroup.SetActive(false);
            if (gameplay1Group != null) gameplay1Group.SetActive(false);
            if (gameplay2Group != null) gameplay2Group.SetActive(false);
            if (gameplay3Group != null) gameplay3Group.SetActive(false);

            bool videoReady = SetupVideoSource(outroVideoClip, "Closing PKKMB.mp4");

            if (videoReady)
            {
                if (videoScreenUI != null) videoScreenUI.SetActive(true);

                videoPlayer.enabled = true;
                videoPlayer.loopPointReached -= OnOutroFinished;
                videoPlayer.loopPointReached += OnOutroFinished;
                videoPlayer.errorReceived -= OnVideoError;
                videoPlayer.errorReceived += OnVideoError;
                videoPlayer.Play();
                Debug.Log("<color=cyan>[Cutscene] Memutar Video 2 (The Consequence - Bagian D)...</color>");
            }
            else
            {
                Debug.LogWarning("[Cutscene] File Video 2 tidak ditemukan. Langsung memulai Gameplay 2.");
                FinishOutroVideo();
            }
        }

        private void OnOutroFinished(VideoPlayer source)
        {
            FinishOutroVideo();
        }

        private void FinishOutroVideo()
        {
            if (currentActiveVideo != ActiveVideo.OutroVideo) return;
            currentActiveVideo = ActiveVideo.None;

            if (videoPlayer != null)
            {
                videoPlayer.loopPointReached -= OnOutroFinished;
                videoPlayer.errorReceived -= OnVideoError;
                videoPlayer.Stop();
                videoPlayer.enabled = false;
            }

            if (videoScreenUI != null) videoScreenUI.SetActive(false);

            StartGameplay2();
        }

        public void StartGameplay2()
        {
            ConfigureCameraAndPlayer(true);

            if (pastWorldGroup != null) pastWorldGroup.SetActive(true);
            if (gameplay1Group != null) gameplay1Group.SetActive(false);
            if (gameplay2Group != null) gameplay2Group.SetActive(true);
            if (gameplay3Group != null) gameplay3Group.SetActive(false);

            Debug.Log("<color=green>[Gameplay] Bangun kembali di 2011 untuk KESEMPATAN KEDUA! Memulai Gameplay 2.</color>");

            if (Gameplay2Manager.Instance != null)
            {
                Gameplay2Manager.Instance.gameObject.SetActive(true);
                Gameplay2Manager.Instance.StartGameplay2();
            }
        }

        public void StartGameplay3Transition(int seedlings = 5)
        {
            storedSeedlingsForGP3 = seedlings;

            string filePath = Path.Combine(Application.dataPath, "Color", "Closing PKKMB 3.mp4");
            if (gameplay3VideoClip != null || File.Exists(filePath))
            {
                PlayGameplay3Cutscene();
            }
            else
            {
                LaunchGameplay3Directly();
            }
        }

        public void PlayGameplay3Cutscene()
        {
            currentActiveVideo = ActiveVideo.Gameplay3Video;
            videoStartTime = Time.time;
            hasVideoStarted = false;

            PrepareCutsceneDisplay();

            if (pastWorldGroup != null) pastWorldGroup.SetActive(false);
            if (gameplay1Group != null) gameplay1Group.SetActive(false);
            if (gameplay2Group != null) gameplay2Group.SetActive(false);
            if (gameplay3Group != null) gameplay3Group.SetActive(false);

            bool videoReady = SetupVideoSource(gameplay3VideoClip, "Closing PKKMB 3.mp4");

            if (videoReady)
            {
                if (videoScreenUI != null) videoScreenUI.SetActive(true);

                videoPlayer.enabled = true;
                videoPlayer.loopPointReached -= OnGameplay3VideoFinished;
                videoPlayer.loopPointReached += OnGameplay3VideoFinished;
                videoPlayer.errorReceived -= OnVideoError;
                videoPlayer.errorReceived += OnVideoError;
                videoPlayer.Play();
                Debug.Log("<color=cyan>[Cutscene] Memutar Video 3 (Transisi ke Gameplay 3)...</color>");
            }
            else
            {
                LaunchGameplay3Directly();
            }
        }

        private void OnGameplay3VideoFinished(VideoPlayer source)
        {
            FinishGameplay3Video();
        }

        private void FinishGameplay3Video()
        {
            if (currentActiveVideo != ActiveVideo.Gameplay3Video) return;
            currentActiveVideo = ActiveVideo.None;

            if (videoPlayer != null)
            {
                videoPlayer.loopPointReached -= OnGameplay3VideoFinished;
                videoPlayer.errorReceived -= OnVideoError;
                videoPlayer.Stop();
                videoPlayer.enabled = false;
            }

            if (videoScreenUI != null) videoScreenUI.SetActive(false);

            LaunchGameplay3Directly();
        }

        public void LaunchGameplay3Directly()
        {
            ConfigureCameraAndPlayer(true);

            if (pastWorldGroup != null) pastWorldGroup.SetActive(true);
            if (gameplay1Group != null) gameplay1Group.SetActive(false);
            if (gameplay2Group != null) gameplay2Group.SetActive(false);

            if (gameplay3Group == null)
            {
                var gp3Mgr = Object.FindFirstObjectByType<Gameplay3Manager>(FindObjectsInactive.Include);
                if (gp3Mgr != null && gp3Mgr.transform.parent != null)
                {
                    gameplay3Group = gp3Mgr.transform.parent.gameObject;
                }
            }

            if (gameplay3Group != null)
            {
                gameplay3Group.SetActive(true);
                var gp3Manager = gameplay3Group.GetComponentInChildren<Gameplay3Manager>(true);
                if (gp3Manager != null)
                {
                    gp3Manager.gameObject.SetActive(true);
                    gp3Manager.StartGameplay3(storedSeedlingsForGP3);
                }
            }

            Debug.Log("<color=green>[Gameplay] Gameplay 3 (Pemulihan Hutan) aktif dan dimulai!</color>");
        }

        private void OnDestroy()
        {
            if (cutsceneRenderTexture != null)
            {
                cutsceneRenderTexture.Release();
                Destroy(cutsceneRenderTexture);
                cutsceneRenderTexture = null;
            }
        }
    }
}

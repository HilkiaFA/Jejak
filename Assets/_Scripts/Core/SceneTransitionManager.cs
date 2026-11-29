using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using Jejak.Player;

namespace Jejak.Core
{
    public class SceneTransitionManager : MonoBehaviour
    {
        public static SceneTransitionManager Instance { get; private set; }

        private float whiteAlpha = 0f;
        private bool isTransitioning = false;
        private Texture2D whiteTexture;

        public static SceneTransitionManager GetOrCreate()
        {
            if (Instance == null)
            {
                GameObject go = new GameObject("SceneTransitionManager");
                Instance = go.AddComponent<SceneTransitionManager>();
            }
            return Instance;
        }

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
                CreateWhiteTexture();
                SceneManager.sceneLoaded += OnSceneLoaded;
            }
            else if (Instance != this)
            {
                Destroy(gameObject);
                return;
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                SceneManager.sceneLoaded -= OnSceneLoaded;
            }
        }

        private void CreateWhiteTexture()
        {
            if (whiteTexture == null)
            {
                whiteTexture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                whiteTexture.SetPixel(0, 0, Color.white);
                whiteTexture.SetPixel(0, 1, Color.white);
                whiteTexture.SetPixel(1, 0, Color.white);
                whiteTexture.SetPixel(1, 1, Color.white);
                whiteTexture.Apply();
            }
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == "Scene_Future")
            {
                PositionPlayerInFutureHouse();
                StartCoroutine(FadeFromWhiteRoutine());
            }
        }

        private void PositionPlayerInFutureHouse()
        {
            GameObject player = GameObject.Find("FirstPersonController");
            if (player == null)
            {
                FirstPersonController fpc = FindFirstObjectByType<FirstPersonController>();
                if (fpc != null) player = fpc.gameObject;
            }
            if (player == null) return;

            Vector3 targetPosition = new Vector3(236.3f, 9.85f, 108.0f);
            Quaternion targetRotation = Quaternion.Euler(0f, 165f, 0f);

            GameObject house = GameObject.Find("Rumah Dosen Baru");
            if (house != null)
            {
                Renderer targetRenderer = null;
                Renderer[] renderers = house.GetComponentsInChildren<Renderer>(true);
                foreach (Renderer r in renderers)
                {
                    if (r.gameObject.name.Contains("INT_Bedroom_Rug") || r.gameObject.name.Contains("Rug_Blue"))
                    {
                        targetRenderer = r;
                        break;
                    }
                }

                if (targetRenderer == null)
                {
                    foreach (Renderer r in renderers)
                    {
                        if (r.gameObject.name.Contains("INT_Bedroom_Bed"))
                        {
                            targetRenderer = r;
                            break;
                        }
                    }
                }

                if (targetRenderer != null)
                {
                    Bounds b = targetRenderer.bounds;
                    if (targetRenderer.gameObject.name.Contains("Bed"))
                    {
                        targetPosition = new Vector3(b.center.x + 1.2f, b.min.y + 1.05f, b.center.z);
                    }
                    else
                    {
                        targetPosition = new Vector3(b.center.x, b.max.y + 1.05f, b.center.z);
                    }
                }
            }

            CharacterController cc = player.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;

            Rigidbody rb = player.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
                rb.position = targetPosition;
                rb.rotation = targetRotation;
            }

            player.transform.position = targetPosition;
            player.transform.rotation = targetRotation;

            PlayerController pc = player.GetComponent<PlayerController>();
            if (pc != null) pc.ResetVelocity();

            if (cc != null) cc.enabled = true;
        }

        public void TransitionToFutureScene(float fadeOutDuration = 1.3f)
        {
            if (isTransitioning) return;
            StartCoroutine(FadeToWhiteAndLoadRoutine(fadeOutDuration));
        }

        private IEnumerator FadeToWhiteAndLoadRoutine(float duration)
        {
            isTransitioning = true;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                whiteAlpha = Mathf.Clamp01(elapsed / duration);
                yield return null;
            }
            whiteAlpha = 1.0f;

            AsyncOperation asyncLoad = SceneManager.LoadSceneAsync("Scene_Future");
            while (!asyncLoad.isDone)
            {
                yield return null;
            }
        }

        private IEnumerator FadeFromWhiteRoutine()
        {
            whiteAlpha = 1.0f;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;

            PositionPlayerInFutureHouse();
            yield return null;
            PositionPlayerInFutureHouse();

            yield return new WaitForSeconds(0.15f);

            float duration = 1.8f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                whiteAlpha = 1.0f - Mathf.Clamp01(elapsed / duration);
                yield return null;
            }
            whiteAlpha = 0f;
            isTransitioning = false;
        }

        private void OnGUI()
        {
            if (whiteAlpha > 0.001f)
            {
                if (whiteTexture == null) CreateWhiteTexture();
                Color oldC = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, whiteAlpha);
                GUI.depth = -9999;
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), whiteTexture);
                GUI.color = oldC;
            }
        }
    }
}

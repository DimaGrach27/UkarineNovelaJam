using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

namespace ReflectionOfAmber.Scripts.GlobalProject
{
    public sealed class GameVersionDisplay : MonoBehaviour
    {
        private static GameVersionDisplay instance;
        private Text label;
        private RectTransform labelRect;
        private Rect lastSafeArea;

        [Serializable]
        private sealed class BuildIdentity
        {
            public string version;
            public string commit;
            public bool dirty;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => instance = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            if (instance != null) return;
            var existing = FindAnyObjectByType<GameVersionDisplay>();
            if (existing != null) { instance = existing; return; }
            var root = new GameObject("Game Version", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            DontDestroyOnLoad(root);
            instance = root.AddComponent<GameVersionDisplay>();
        }

        private void Awake()
        {
            var canvas = GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = short.MaxValue;
            var scaler = GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            var textObject = new GameObject("Build Identity", typeof(RectTransform), typeof(Text), typeof(Shadow));
            textObject.transform.SetParent(transform, false);
            label = textObject.GetComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = 18;
            label.color = new Color(1, 1, 1, 0.7f);
            label.alignment = TextAnchor.LowerRight;
            label.raycastTarget = false;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            labelRect = textObject.GetComponent<RectTransform>();
            labelRect.pivot = new Vector2(1, 0);
            labelRect.sizeDelta = new Vector2(900, 30);
            textObject.GetComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.8f);
            UpdatePosition();
            label.text = $"v{Application.version} · {PlatformName()}" + (Application.isEditor ? " · Editor" : "");
        }

        private IEnumerator Start()
        {
            // Editor displays current PlayerSettings, not stale metadata from a previous build.
            if (Application.isEditor) yield break;
            var path = Application.streamingAssetsPath.TrimEnd('/') + "/game-build-version.json";
            var url = path.Contains("://") ? path : new Uri(path).AbsoluteUri;
            using (var request = UnityWebRequest.Get(url))
            {
                yield return request.SendWebRequest();
                if (request.result != UnityWebRequest.Result.Success) yield break;
                BuildIdentity identity;
                try { identity = JsonUtility.FromJson<BuildIdentity>(request.downloadHandler.text); }
                catch (ArgumentException) { yield break; }
                if (identity == null || string.IsNullOrEmpty(identity.commit)) yield break;
                var shortCommit = identity.commit.Substring(0, Math.Min(7, identity.commit.Length));
                label.text = $"v{identity.version} · {PlatformName()} · {shortCommit}" + (identity.dirty ? " · dirty" : "");
            }
        }

        private void Update()
        {
            if (Screen.safeArea != lastSafeArea) UpdatePosition();
        }

        private void UpdatePosition()
        {
            lastSafeArea = Screen.safeArea;
            var anchor = new Vector2(lastSafeArea.xMax / Mathf.Max(1, Screen.width), lastSafeArea.yMin / Mathf.Max(1, Screen.height));
            labelRect.anchorMin = labelRect.anchorMax = anchor;
            labelRect.anchoredPosition = new Vector2(-16, 12);
        }

        private static string PlatformName()
        {
            switch (Application.platform)
            {
                case RuntimePlatform.WindowsPlayer:
                case RuntimePlatform.WindowsEditor: return "Windows";
                case RuntimePlatform.OSXPlayer:
                case RuntimePlatform.OSXEditor: return "macOS";
                case RuntimePlatform.LinuxPlayer:
                case RuntimePlatform.LinuxEditor: return "Linux";
                case RuntimePlatform.Android: return "Android";
                case RuntimePlatform.IPhonePlayer: return "iOS";
                case RuntimePlatform.WebGLPlayer: return "WebGL";
                default: return Application.platform.ToString();
            }
        }
    }
}


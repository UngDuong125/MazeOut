using System.Text;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace MazeOut
{
    /// <summary>
    /// HUD: số màn, số mạng, nút chơi lại và bảng "Hết mạng".
    /// Tự dựng Canvas lúc chạy, chỉ cần gắn cạnh ArrowGame.
    /// </summary>
    public class GameHUD : MonoBehaviour
    {
        [SerializeField] ArrowGame game;

        [Header("Màu")]
        [Tooltip("Chữ trên thanh HUD (số màn, nhãn nút Chơi lại). Chọn tương phản với màu nền camera.")]
        [SerializeField] Color textColor = new(0.17f, 0.18f, 0.22f);
        [SerializeField] Color lifeColor = new(0.95f, 0.42f, 0.42f);
        [SerializeField] Color lostLifeColor = new(0f, 0f, 0f, 0.15f);
        [SerializeField] Color buttonColor = new(0f, 0f, 0f, 0.08f);
        [SerializeField] Color primaryButtonColor = new(0.95f, 0.42f, 0.42f);

        Font font;
        Text levelText, livesText, failSubtitle;
        GameObject failPanel;
        RectTransform safeArea;
        Rect lastSafeArea;

        void Awake()
        {
            if (game == null) game = GetComponent<ArrowGame>();
            if (game == null) game = FindAnyObjectByType<ArrowGame>();
            if (game == null)
            {
                Debug.LogError("GameHUD: không tìm thấy ArrowGame");
                enabled = false;
                return;
            }
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            EnsureEventSystem();
            Build();
        }

        void OnEnable()
        {
            if (game == null) return;
            game.LevelStarted += OnLevelStarted;
            game.LivesChanged += OnLivesChanged;
            game.LevelFailed += OnLevelFailed;
        }

        void OnDisable()
        {
            if (game == null) return;
            game.LevelStarted -= OnLevelStarted;
            game.LivesChanged -= OnLivesChanged;
            game.LevelFailed -= OnLevelFailed;
        }

        void Update()
        {
            if (Screen.safeArea != lastSafeArea) ApplySafeArea();
        }

        void OnLevelStarted(int index) => levelText.text = $"Màn {index + 1}/{game.LevelCount}";

        void OnLivesChanged(int lives)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < game.MaxLives; i++)
            {
                var c = ColorUtility.ToHtmlStringRGBA(i < lives ? lifeColor : lostLifeColor);
                sb.Append($"<color=#{c}>♥</color>");
            }
            livesText.text = sb.ToString();
            if (!game.IsFailed) failPanel.SetActive(false); // nạp màn / chơi lại → ẩn bảng thua
        }

        void OnLevelFailed()
        {
            failSubtitle.text = game.CurrentLevelIndex >= 0 ? $"Màn {game.CurrentLevelIndex + 1}" : "";
            failPanel.SetActive(true);
        }

        // ---------------- dựng UI ----------------

        void Build()
        {
            var canvasGo = new GameObject("HUD", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;

            safeArea = NewRect("SafeArea", canvasGo.transform);
            ApplySafeArea();

            // Thanh trên: mạng | số màn | nút chơi lại
            var top = NewRect("TopBar", safeArea);
            top.anchorMin = new Vector2(0f, 1f);
            top.anchorMax = new Vector2(1f, 1f);
            top.pivot = new Vector2(0.5f, 1f);
            top.sizeDelta = new Vector2(0f, 170f);
            top.anchoredPosition = Vector2.zero;

            livesText = NewText("Lives", top, "", 72, TextAnchor.MiddleLeft);
            var lr = livesText.rectTransform;
            lr.anchorMin = Vector2.zero;
            lr.anchorMax = new Vector2(0.35f, 1f);
            lr.offsetMin = new Vector2(48f, 0f);
            lr.offsetMax = Vector2.zero;

            levelText = NewText("Level", top, "", 64, TextAnchor.MiddleCenter, textColor);
            var lv = levelText.rectTransform;
            lv.anchorMin = new Vector2(0.3f, 0f);
            lv.anchorMax = new Vector2(0.7f, 1f);
            lv.offsetMin = lv.offsetMax = Vector2.zero;

            var restart = NewButton("Restart", top, "Chơi lại", 44, buttonColor, textColor, game.RestartLevel);
            restart.anchorMin = restart.anchorMax = restart.pivot = new Vector2(1f, 0.5f);
            restart.sizeDelta = new Vector2(260f, 110f);
            restart.anchoredPosition = new Vector2(-40f, 0f);

            // Bảng thua: phủ cả màn hình để chặn tap xuống bàn chơi
            var panel = NewImage("FailPanel", canvasGo.transform, new Color(0f, 0f, 0f, 0.75f));
            Stretch(panel.rectTransform);
            failPanel = panel.gameObject;

            var title = NewText("Title", panel.transform, "Game Over!", 110, TextAnchor.MiddleCenter);
            Center(title.rectTransform, new Vector2(0.5f, 0.6f), new Vector2(900f, 160f));

            failSubtitle = NewText("Subtitle", panel.transform, "", 56, TextAnchor.MiddleCenter);
            Center(failSubtitle.rectTransform, new Vector2(0.5f, 0.52f), new Vector2(900f, 100f));

            var retry = NewButton("Retry", panel.transform, "Chơi lại", 64, primaryButtonColor, Color.white, game.RestartLevel);
            Center(retry, new Vector2(0.5f, 0.4f), new Vector2(520f, 160f));

            failPanel.SetActive(false);
        }

        void ApplySafeArea()
        {
            lastSafeArea = Screen.safeArea;
            var r = lastSafeArea;
            safeArea.anchorMin = new Vector2(r.xMin / Screen.width, r.yMin / Screen.height);
            safeArea.anchorMax = new Vector2(r.xMax / Screen.width, r.yMax / Screen.height);
            safeArea.offsetMin = safeArea.offsetMax = Vector2.zero;
        }

        static void EnsureEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            go.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }

        static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        static void Center(RectTransform rt, Vector2 anchor, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = Vector2.zero;
        }

        static Image NewImage(string name, Transform parent, Color color)
        {
            var img = NewRect(name, parent).gameObject.AddComponent<Image>();
            img.color = color;
            return img;
        }

        Text NewText(string name, Transform parent, string text, int size, TextAnchor align, Color? color = null)
        {
            var t = NewRect(name, parent).gameObject.AddComponent<Text>();
            t.font = font;
            t.fontSize = size;
            t.alignment = align;
            t.color = color ?? Color.white;
            t.text = text;
            t.supportRichText = true;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        RectTransform NewButton(string name, Transform parent, string label, int size, Color color, Color labelColor,
            UnityAction onClick)
        {
            var img = NewImage(name, parent, color);
            var btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(onClick);
            Stretch(NewText("Label", img.transform, label, size, TextAnchor.MiddleCenter, labelColor).rectTransform);
            return img.rectTransform;
        }
    }
}

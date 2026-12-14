using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using TMPro;
using BallTravel_Remake.Scripts.UI;

namespace BallTravel_Remake.Tools
{
    //OverlayUIプレハブ(クリア・ゲームオーバー・ポーズ)の見た目とボタンをまとめて作り直すエディタ拡張
    //メニュー「Tools/BallTravel/Build Overlay UI」で実行する。何度実行しても、各Panelの中身を作り直すだけで同じ結果になる
    //ClearUI・GameOverUI・PauseUIのSerializeFieldも、ここで結びつけ直す
    public static class OverlayUIBuilder
    {
        private const string PREFAB_PATH = "Assets/BallTravel_Remake/Prefab/OverlayUI.prefab";
        private const string FONT_PATH = "Assets/BallTravel_Remake/Fonts/ZenKurenaido-Regular SDF.asset";

        //色(TitleUIBuilderと揃える)
        private static readonly Color ORANGE = new Color(1f, 0.58f, 0.18f);
        private static readonly Color PANEL_WHITE = new Color(1f, 1f, 1f, 0.92f);
        private static readonly Color TEXT_DARK = new Color(0.28f, 0.2f, 0.14f);
        private static readonly Color BUTTON_NORMAL = new Color(1f, 1f, 1f, 0.6f);
        private static readonly Color BUTTON_PRIMARY = new Color(1f, 0.58f, 0.18f, 0.7f);
        private static readonly Color DIM =new Color(0f, 0f, 0f, 0.5f);

        private static TMP_FontAsset _font;
        private static Sprite _roundSprite;

        [MenuItem("Tools/BallTravel/Build Overlay UI")]
        public static void Build()
        {
            _font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FONT_PATH);
            _roundSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");

            var root = PrefabUtility.LoadPrefabContents(PREFAB_PATH);
            try
            {
                BuildClear(root.GetComponentInChildren<ClearUI>(true));
                BuildGameOver(root.GetComponentInChildren<GameOverUI>(true));
                BuildPause(root.GetComponentInChildren<PauseUI>(true));

                PrefabUtility.SaveAsPrefabAsset(root, PREFAB_PATH);
                Debug.Log("OverlayUIを作り直した");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        //---------------クリア-----------------//
        private static void BuildClear(ClearUI ui)
        {
            var panel = ResetPanel(ui, "Panel");
            var box = CreateBox(panel, new Vector2(900, 800));
            CreateHeading(box, "GAME CLEAR");

            var time = CreateText(box, "Time", "00:00:00.00", 90, TEXT_DARK);
            SetAnchored(time.rectTransform, new Vector2(800, 120), new Vector2(0, 100));
            var rank = CreateText(box, "Rank", "Rank", 100, ORANGE);
            rank.fontStyle = FontStyles.Bold;
            SetAnchored(rank.rectTransform, new Vector2(800, 140), new Vector2(0, -60));

            var retry = CreateButton(box, "Retry", "リトライ", new Vector2(360, 100), 46, BUTTON_PRIMARY, Color.white);
            SetAnchored((RectTransform)retry.transform, new Vector2(360, 100), new Vector2(-210, -280));
            var title = CreateButton(box, "Title", "タイトルに戻る", new Vector2(360, 100), 42);
            SetAnchored((RectTransform)title.transform, new Vector2(360, 100), new Vector2(210, -280));

            var so = new SerializedObject(ui);
            so.FindProperty("_clearPanel").objectReferenceValue = panel.gameObject;
            so.FindProperty("_clearTimeText").objectReferenceValue = time;
            so.FindProperty("_rankText").objectReferenceValue = rank;
            so.FindProperty("_retryButton").objectReferenceValue = retry;
            so.FindProperty("_titleButton").objectReferenceValue = title;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        //---------------ゲームオーバー-----------------//
        private static void BuildGameOver(GameOverUI ui)
        {
            var panel = ResetPanel(ui, "Panel");
            var box = CreateBox(panel, new Vector2(900, 560));
            CreateHeading(box, "GAME OVER");

            var retry = CreateButton(box, "Retry", "リトライ", new Vector2(360, 100), 46, BUTTON_PRIMARY, Color.white);
            SetAnchored((RectTransform)retry.transform, new Vector2(360, 100), new Vector2(-210, -100));
            var title = CreateButton(box, "Title", "タイトルに戻る", new Vector2(360, 100), 42);
            SetAnchored((RectTransform)title.transform, new Vector2(360, 100), new Vector2(210, -100));

            var so = new SerializedObject(ui);
            so.FindProperty("_gameOverPanel").objectReferenceValue = panel.gameObject;
            so.FindProperty("_retryButton").objectReferenceValue = retry;
            so.FindProperty("_titleButton").objectReferenceValue = title;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        //---------------ポーズ-----------------//
        private static void BuildPause(PauseUI ui)
        {
            var panel = ResetPanel(ui, "Panel");
            var box = CreateBox(panel, new Vector2(900, 760));
            CreateHeading(box, "PAUSE");

            var resume = CreateButton(box, "Resume", "ゲームに戻る", new Vector2(560, 100), 46, BUTTON_PRIMARY, Color.white);
            SetAnchored((RectTransform)resume.transform, new Vector2(560, 100), new Vector2(0, 90));
            var controls = CreateButton(box, "Controls", "操作説明", new Vector2(560, 100), 44);
            SetAnchored((RectTransform)controls.transform, new Vector2(560, 100), new Vector2(0, -50));
            var title = CreateButton(box, "Title", "タイトルに戻る", new Vector2(560, 100), 44);
            SetAnchored((RectTransform)title.transform, new Vector2(560, 100), new Vector2(0, -190));

            //操作説明(表示できるだけ。見た目はあとで整える)
            var controlsPanel = CreateImage(panel, "ControlsPanel", new Color(0f, 0f, 0f, 0.8f), null);
            controlsPanel.raycastTarget = true;
            Stretch(controlsPanel.rectTransform);
            var controlsBox = CreateBox(controlsPanel.transform, new Vector2(1100, 700));
            var controlsText = CreateText(controlsBox, "Text",
                "WASD:移動\nマウス:視点操作\nSpace:ジャンプ\nShift:踏ん張り(Spaceと同時押しでジャンプ力をためる)", 46, TEXT_DARK);
            controlsText.alignment = TextAlignmentOptions.MidlineLeft;
            SetAnchored(controlsText.rectTransform, new Vector2(980, 440), new Vector2(0, 50));
            var close = CreateButton(controlsBox, "Close", "もどる", new Vector2(320, 90), 44);
            SetAnchored((RectTransform)close.transform, new Vector2(320, 90), new Vector2(0, -270));
            controlsPanel.gameObject.SetActive(false);

            var so = new SerializedObject(ui);
            so.FindProperty("_pausePanel").objectReferenceValue = panel.gameObject;
            so.FindProperty("_resumeButton").objectReferenceValue = resume;
            so.FindProperty("_titleButton").objectReferenceValue = title;
            so.FindProperty("_controlsButton").objectReferenceValue = controls;
            so.FindProperty("_controlsPanel").objectReferenceValue = controlsPanel.gameObject;
            so.FindProperty("_controlsCloseButton").objectReferenceValue = close;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        //---------------共通パーツ-----------------//
        //UIのルートを全画面に広げ、Panelを作り直して返す(Panelは全画面の暗幕)
        private static RectTransform ResetPanel(MonoBehaviour ui, string panelName)
        {
            var root = (RectTransform)ui.transform;
            Stretch(root);

            for (int i = root.childCount - 1; i >= 0; i--)
            {
                Object.DestroyImmediate(root.GetChild(i).gameObject);
            }

            var panel = CreateImage(root, panelName, DIM, null);
            panel.raycastTarget = true;
            Stretch(panel.rectTransform);
            return panel.rectTransform;
        }

        private static void CreateHeading(Transform parent, string text)
        {
            var heading = CreateText(parent, "Heading", text, 96, Color.white);
            heading.fontStyle = FontStyles.Bold;
            heading.outlineWidth = 0.2f;
            heading.outlineColor = new Color32(255, 140, 40, 255);
            var rect = heading.rectTransform;
            rect.anchorMin = new Vector2(0.5f, 1);
            rect.anchorMax = new Vector2(0.5f, 1);
            rect.pivot = new Vector2(0.5f, 1);
            rect.sizeDelta = new Vector2(800, 130);
            rect.anchoredPosition = new Vector2(0, -50);
        }

        private static RectTransform CreateBox(Transform parent, Vector2 size)
        {
            var box = CreateImage(parent, "Box", PANEL_WHITE, _roundSprite);
            box.type = Image.Type.Sliced;
            SetAnchored(box.rectTransform, size, Vector2.zero);
            return box.rectTransform;
        }

        private static Button CreateButton(Transform parent, string name, string label, Vector2 size, float fontSize,
            Color? background = null, Color? textColor = null)
        {
            var image = CreateImage(parent, name, background ?? BUTTON_NORMAL, _roundSprite);
            image.type = Image.Type.Sliced;
            image.raycastTarget = true;
            image.rectTransform.sizeDelta = size;

            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 0.95f, 0.8f);
            colors.pressedColor = new Color(0.85f, 0.75f, 0.55f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(0.7f, 0.7f, 0.7f, 0.7f);
            button.colors = colors;

            image.gameObject.AddComponent<UIButtonHover>();

            var text = CreateText(image.transform, "Label", label, fontSize, textColor ?? TEXT_DARK);
            Stretch(text.rectTransform);
            return button;
        }

        private static Image CreateImage(Transform parent, string name, Color color, Sprite sprite)
        {
            var rect = CreateRect(name, parent);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static TextMeshProUGUI CreateText(Transform parent, string name, string text, float fontSize, Color color)
        {
            var rect = CreateRect(name, parent);
            var tmp = rect.gameObject.AddComponent<TextMeshProUGUI>();
            if (_font != null) tmp.font = _font;
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.color = color;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static RectTransform CreateRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI");
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        private static void SetAnchored(RectTransform rect, Vector2 size, Vector2 position)
        {
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}

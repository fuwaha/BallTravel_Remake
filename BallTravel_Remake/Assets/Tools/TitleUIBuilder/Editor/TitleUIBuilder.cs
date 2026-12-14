using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using TMPro;
using BallTravel_Remake.Scripts.UI;

namespace BallTravel_Remake.Tools
{
    //Titleシーンのタイトル画面UIをまとめて作るエディタ拡張
    //メニュー「Tools/BallTravel/Build Title UI」で実行する。何度実行しても、TitleUI配下を作り直すだけで同じ結果になる
    public static class TitleUIBuilder
    {
        private const string TITLE_SCENE_PATH = "Assets/BallTravel_Remake/Scenes/Main/Title.unity";
        private const string FONT_PATH = "Assets/BallTravel_Remake/Fonts/ZenKurenaido-Regular SDF.asset";

        //背景の中を転がるボール(見た目はPlayerのボールを使う)
        private const string PLAYER_PREFAB_PATH = "Assets/BallTravel_Remake/Prefab/Player.prefab";
        private const string BALL_NAME = "TitleBall";
        private const string BALL_MODEL_NAME = "Model";

        //色(ゆるい公園の雰囲気)
        private static readonly Color ORANGE = new Color(1f, 0.58f, 0.18f);
        private static readonly Color PANEL_WHITE = new Color(1f, 1f, 1f, 0.88f);
        private static readonly Color TEXT_DARK = new Color(0.28f, 0.2f, 0.14f);
        private static readonly Color BUTTON_NORMAL = new Color(1f, 1f, 1f, 0.6f);
        private static readonly Color BUTTON_PRIMARY = new Color(1f, 0.58f, 0.18f, 0.7f);

        private static TMP_FontAsset _font;
        private static Sprite _roundSprite;
        private static Sprite _circleSprite;

        [MenuItem("Tools/BallTravel/Build Title UI")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(TITLE_SCENE_PATH);

            var titleUI = Object.FindFirstObjectByType<TitleUI>();
            if (titleUI == null)
            {
                Debug.LogError("TitleシーンにTitleUIが見つかりません");
                return;
            }

            BuildBall(titleUI.gameObject.scene);

            _font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FONT_PATH);
            _roundSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            _circleSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");

            //TitleUIのオブジェクト自体をCanvasにして、配下を作り直す
            var root = titleUI.GetComponent<RectTransform>();
            Undo.RegisterFullObjectHierarchyUndo(titleUI.gameObject, "Build Title UI");
            for (int i = root.childCount - 1; i >= 0; i--)
            {
                Object.DestroyImmediate(root.GetChild(i).gameObject);
            }

            var canvas = titleUI.GetComponent<Canvas>();
            if (canvas == null) canvas = titleUI.gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            if (titleUI.GetComponent<GraphicRaycaster>() == null) titleUI.gameObject.AddComponent<GraphicRaycaster>();
            var scaler = titleUI.GetComponent<CanvasScaler>();
            if (scaler == null) scaler = titleUI.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            //---各パネル---
            var main = CreatePanel(root, "MainPanel");
            var stage = CreatePanel(root, "StagePanel");
            var control = CreatePanel(root, "ControlPanel");
            var option = CreatePanel(root, "OptionPanel");

            var logo = CreateLogo(main.transform);
            var menu = CreateMenuColumn(main.transform);
            var startButton = CreateButton(menu, "StartButton", "ゲームスタート", new Vector2(520, 100), 48, BUTTON_PRIMARY, Color.white);
            var controlButton = CreateButton(menu, "ControlButton", "操作説明", new Vector2(520, 100), 44);
            var optionButton = CreateButton(menu, "OptionButton", "設定", new Vector2(520, 100), 44);
            var quitButton = CreateButton(menu, "QuitButton", "終了", new Vector2(520, 100), 44);

            var cards = BuildStagePanel(stage.transform, out var backStage);
            BuildControlPanel(control.transform, out var backControl);
            BuildOptionPanel(option.transform, out var backOption);

            //---TitleUIのSerializeFieldに紐づける---
            var so = new SerializedObject(titleUI);
            so.FindProperty("_mainPanel").objectReferenceValue = main;
            so.FindProperty("_stagePanel").objectReferenceValue = stage;
            so.FindProperty("_controlPanel").objectReferenceValue = control;
            so.FindProperty("_optionPanel").objectReferenceValue = option;
            so.FindProperty("_startButton").objectReferenceValue = startButton;
            so.FindProperty("_controlButton").objectReferenceValue = controlButton;
            so.FindProperty("_optionButton").objectReferenceValue = optionButton;
            so.FindProperty("_quitButton").objectReferenceValue = quitButton;
            so.FindProperty("_tutorialButton").objectReferenceValue = cards[0];
            so.FindProperty("_stage1Button").objectReferenceValue = cards[1];
            so.FindProperty("_stage2Button").objectReferenceValue = cards[2];
            so.FindProperty("_stage3Button").objectReferenceValue = cards[3];
            so.FindProperty("_logo").objectReferenceValue = logo;

            var backs = so.FindProperty("_backButtons");
            backs.arraySize = 3;
            backs.GetArrayElementAtIndex(0).objectReferenceValue = backStage;
            backs.GetArrayElementAtIndex(1).objectReferenceValue = backControl;
            backs.GetArrayElementAtIndex(2).objectReferenceValue = backOption;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(titleUI.gameObject.scene);
            Debug.Log("タイトル画面UIを作成した。Titleシーンを保存してから再生して確認すること");
        }

        //---------------ボール(Playerのボールの見た目を、背景の中に置く)-----------------//
        //Player.prefabのボールのメッシュだけを使う(Playerのスクリプト・カメラ・UI・Rigidbodyは持ち込まない)
        //動かす処理はTitleBallRollが持つ
        private static void BuildBall(Scene titleScene)
        {
            foreach (var root in titleScene.GetRootGameObjects())
            {
                if (root.name == BALL_NAME) Object.DestroyImmediate(root);
            }

            var playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PLAYER_PREFAB_PATH);
            var source = playerPrefab != null ? playerPrefab.GetComponentInChildren<MeshFilter>(true) : null;
            var sourceRenderer = source != null ? source.GetComponent<MeshRenderer>() : null;
            if (source == null || sourceRenderer == null)
            {
                Debug.LogError("Player.prefabにボールのメッシュが見つかりません: " + PLAYER_PREFAB_PATH);
                return;
            }

            var ball = new GameObject(BALL_NAME);
            SceneManager.MoveGameObjectToScene(ball, titleScene);

            var model = new GameObject(BALL_MODEL_NAME);
            model.transform.SetParent(ball.transform, false);
            model.transform.localScale = source.transform.lossyScale;
            model.AddComponent<MeshFilter>().sharedMesh = source.sharedMesh;
            model.AddComponent<MeshRenderer>().sharedMaterials = sourceRenderer.sharedMaterials;

            ball.AddComponent<TitleBallRoll>();
        }

        //---------------ロゴ・メニュー-----------------//
        private static RectTransform CreateLogo(Transform parent)
        {
            var logo = CreateRect("Logo", parent);
            logo.anchorMin = new Vector2(0, 1);
            logo.anchorMax = new Vector2(0, 1);
            logo.pivot = new Vector2(0, 1);
            logo.anchoredPosition = new Vector2(140, -90);
            logo.sizeDelta = new Vector2(1100, 300);

            var title = CreateText(logo, "TitleText", "BallTravel", 180, Color.white);
            title.alignment = TextAlignmentOptions.TopLeft;
            title.fontStyle = FontStyles.Bold;
            title.enableVertexGradient = false;
            var titleRect = title.rectTransform;
            Stretch(titleRect);
            titleRect.offsetMax = new Vector2(0, 0);
            //ロゴの影代わりに縁取りを付ける
            title.outlineWidth = 0.22f;
            title.outlineColor = new Color32(255, 140, 40, 255);

            var sub = CreateText(logo, "SubTitle", "ころころ転がる、ゆるい旅", 48, TEXT_DARK);
            sub.alignment = TextAlignmentOptions.TopLeft;
            var subRect = sub.rectTransform;
            subRect.anchorMin = new Vector2(0, 0);
            subRect.anchorMax = new Vector2(1, 0);
            subRect.pivot = new Vector2(0, 0);
            subRect.sizeDelta = new Vector2(0, 70);
            subRect.anchoredPosition = new Vector2(12, 0);

            return logo;
        }

        private static RectTransform CreateMenuColumn(Transform parent)
        {
            var menu = CreateRect("Menu", parent);
            menu.anchorMin = new Vector2(0, 0);
            menu.anchorMax = new Vector2(0, 0);
            menu.pivot = new Vector2(0, 0);
            menu.anchoredPosition = new Vector2(140, 100);
            menu.sizeDelta = new Vector2(520, 472);

            var layout = menu.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 24;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            return menu;
        }

        //---------------ステージ選択-----------------//
        private static Button[] BuildStagePanel(Transform parent, out Button back)
        {
            CreateHeading(parent, "ステージ選択");

            var row = CreateRect("Cards", parent);
            row.anchorMin = new Vector2(0.5f, 0.5f);
            row.anchorMax = new Vector2(0.5f, 0.5f);
            row.sizeDelta = new Vector2(1700, 560);
            row.anchoredPosition = new Vector2(0, -20);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 40;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            var cards = new Button[4];
            cards[0] = CreateStageCard(row, "TutorialCard", "チュートリアル", "あそびかた", false);
            cards[1] = CreateStageCard(row, "Stage1Card", "Stage 1", "公園", true);
            cards[2] = CreateStageCard(row, "Stage2Card", "Stage 2", "体育館", true);
            cards[3] = CreateStageCard(row, "Stage3Card", "Stage 3", "？？？", true);

            back = CreateBackButton(parent);
            return cards;
        }

        private static Button CreateStageCard(Transform parent, string name, string title, string theme, bool hasRecord)
        {
            var button = CreateButton(parent, name, "", new Vector2(390, 520), 40);
            //カードの中身は縦に並べる
            var label = button.GetComponentInChildren<TextMeshProUGUI>();
            Object.DestroyImmediate(label.gameObject);

            var layout = button.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(20, 20, 40, 30);
            layout.spacing = 16;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            var titleText = CreateText(button.transform, "Title", title, 52, TEXT_DARK);
            titleText.fontStyle = FontStyles.Bold;
            var themeText = CreateText(button.transform, "Theme", theme, 40, ORANGE);

            //ボール風の飾り
            var icon = CreateImage(button.transform, "Icon", ORANGE, _circleSprite);
            var iconElement = icon.gameObject.AddComponent<LayoutElement>();
            iconElement.preferredWidth = 110;
            iconElement.preferredHeight = 110;
            iconElement.minHeight = 110;
            iconElement.minWidth = 110;

            if (hasRecord)
            {
                //ベストタイムとランクの枠(記録の保存とランクの基準が決まったら中身を入れる)
                CreateText(button.transform, "BestTime", "ベスト  --:--", 36, TEXT_DARK);
                CreateText(button.transform, "Rank", "ランク  --", 36, TEXT_DARK);
            }
            return button;
        }

        //---------------操作説明-----------------//
        private static void BuildControlPanel(Transform parent, out Button back)
        {
            CreateHeading(parent, "操作説明");
            var box = CreateBox(parent, "Box", new Vector2(1300, 640), new Vector2(0, -30));

            var layout = box.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(60, 60, 50, 50);
            layout.spacing = 36;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            CreateControlRow(box, "W A S D", "移動");
            CreateControlRow(box, "マウス", "視点操作");
            CreateControlRow(box, "Space", "ジャンプ");
            CreateControlRow(box, "Shift", "踏ん張り(Spaceと同時押しでジャンプ力をためる)");

            back = CreateBackButton(parent);
        }

        private static void CreateControlRow(Transform parent, string key, string description)
        {
            var row = CreateRect("Row", parent);
            row.sizeDelta = new Vector2(0, 96);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 40;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            var badge = CreateImage(row, "Key", ORANGE, _roundSprite);
            badge.type = Image.Type.Sliced;
            badge.rectTransform.sizeDelta = new Vector2(280, 90);
            var keyText = CreateText(badge.transform, "KeyText", key, 44, Color.white);
            Stretch(keyText.rectTransform);

            var desc = CreateText(row, "Description", description, 42, TEXT_DARK);
            desc.alignment = TextAlignmentOptions.MidlineLeft;
            desc.rectTransform.sizeDelta = new Vector2(800, 90);
        }

        //---------------設定(枠だけ)-----------------//
        private static void BuildOptionPanel(Transform parent, out Button back)
        {
            CreateHeading(parent, "設定");
            var box = CreateBox(parent, "Box", new Vector2(1000, 420), new Vector2(0, -30));
            var text = CreateText(box, "Message", "準備中です", 56, TEXT_DARK);
            Stretch(text.rectTransform);

            back = CreateBackButton(parent);
        }

        //---------------共通パーツ-----------------//
        private static CanvasGroup CreatePanel(RectTransform parent, string name)
        {
            var rect = CreateRect(name, parent);
            Stretch(rect);
            return rect.gameObject.AddComponent<CanvasGroup>();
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
            rect.sizeDelta = new Vector2(1000, 130);
            rect.anchoredPosition = new Vector2(0, -60);
        }

        private static RectTransform CreateBox(Transform parent, string name, Vector2 size, Vector2 position)
        {
            var box = CreateImage(parent, name, PANEL_WHITE, _roundSprite);
            box.type = Image.Type.Sliced;
            box.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            box.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            box.rectTransform.sizeDelta = size;
            box.rectTransform.anchoredPosition = position;
            return box.rectTransform;
        }

        private static Button CreateBackButton(Transform parent)
        {
            var button = CreateButton(parent, "BackButton", "もどる", new Vector2(320, 90), 44);
            var rect = (RectTransform)button.transform;
            rect.anchorMin = new Vector2(0, 0);
            rect.anchorMax = new Vector2(0, 0);
            rect.pivot = new Vector2(0, 0);
            rect.anchoredPosition = new Vector2(80, 60);
            return button;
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

        private static Image CreateImage(Transform parent, string name, Color color, Sprite sprite = null)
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
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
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

using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using BallTravel_Remake.Scripts.Managers;

namespace BallTravel_Remake.Scripts.UI
{
    public class TitleUI : MonoBehaviour
    {
        [Header("パネル(切り替え対象)")]
        [SerializeField] private CanvasGroup _mainPanel;
        [SerializeField] private CanvasGroup _stagePanel;
        [SerializeField] private CanvasGroup _controlPanel;
        [SerializeField] private CanvasGroup _optionPanel;

        [Header("メインメニューのボタン")]
        [SerializeField] private Button _startButton;
        [SerializeField] private Button _controlButton;
        [SerializeField] private Button _optionButton;
        [SerializeField] private Button _quitButton;

        [Header("ステージ選択のボタン")]
        [SerializeField] private Button _tutorialButton;
        [SerializeField] private Button _stage1Button;
        [SerializeField] private Button _stage2Button;
        [SerializeField] private Button _stage3Button;

        [Tooltip("各パネルの「もどる」ボタン(押すとメインメニューへ)")]
        [SerializeField] private Button[] _backButtons;

        [Header("演出")]
        [SerializeField] private RectTransform _logo;
        [SerializeField] private float _panelFadeDuration = 0.25f;

        private CanvasGroup _currentPanel;

        void Awake()
        {
            //ボタンはこのUIと一緒に破棄されるため、解除の処理は不要
            _startButton.onClick.AddListener(() => ShowPanel(_stagePanel));
            _controlButton.onClick.AddListener(() => ShowPanel(_controlPanel));
            _optionButton.onClick.AddListener(() => ShowPanel(_optionPanel));
            _quitButton.onClick.AddListener(QuitGame);

            _tutorialButton.onClick.AddListener(OnClickTutorial);
            _stage1Button.onClick.AddListener(OnClickStage1);
            _stage2Button.onClick.AddListener(OnClickStage2);
            _stage3Button.onClick.AddListener(OnClickStage3);

            foreach (var button in _backButtons)
            {
                button.onClick.AddListener(() => ShowPanel(_mainPanel));
            }
        }

        void Start()
        {
            //ゲームから戻ってきたときにカーソルが消えたままにならないようにする
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;

            //最初はメインメニューだけ表示する
            SetPanelVisible(_stagePanel, false);
            SetPanelVisible(_controlPanel, false);
            SetPanelVisible(_optionPanel, false);
            SetPanelVisible(_mainPanel, true);
            _currentPanel = _mainPanel;

            PlayLogoIntro();
        }

        void OnDestroy()
        {
            //DOTweenが破棄済みのオブジェクトを触らないようにする
            _logo.DOKill();
        }

        //---------------ステージ選択のボタン-----------------//
        private void OnClickTutorial()
        {
            LockStageButtons();
            GameManager.Instance.ChangeSceneToTutorial();
        }

        private void OnClickStage1()
        {
            LockStageButtons();
            GameManager.Instance.ChangeSceneToStage1();
        }

        private void OnClickStage2()
        {
            LockStageButtons();
            GameManager.Instance.ChangeSceneToStage2();
        }

        private void OnClickStage3()
        {
            LockStageButtons();
            GameManager.Instance.ChangeSceneToStage3();
        }

        //連打で何度もシーン遷移が呼ばれないようにする
        private void LockStageButtons()
        {
            _tutorialButton.interactable = false;
            _stage1Button.interactable = false;
            _stage2Button.interactable = false;
            _stage3Button.interactable = false;
            _backButtons[0].interactable = false;
        }

        private void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        //---------------画面切り替え-----------------//
        private void ShowPanel(CanvasGroup next)
        {
            if (next == _currentPanel) return;

            HidePanel(_currentPanel);
            next.gameObject.SetActive(true);
            next.interactable = true;
            next.blocksRaycasts = true;
            next.DOKill();
            next.DOFade(1f, _panelFadeDuration);

            _currentPanel = next;
        }

        private void HidePanel(CanvasGroup panel)
        {
            panel.interactable = false;
            panel.blocksRaycasts = false;
            panel.DOKill();
            panel.DOFade(0f, _panelFadeDuration);
        }

        private void SetPanelVisible(CanvasGroup panel, bool isVisible)
        {
            panel.gameObject.SetActive(true);
            panel.alpha = isVisible ? 1f : 0f;
            panel.interactable = isVisible;
            panel.blocksRaycasts = isVisible;
        }

        //---------------演出-----------------//
        //ロゴをバウンドさせて登場させ、そのあとゆるく上下に揺らす
        private void PlayLogoIntro()
        {
            Vector2 basePosition = _logo.anchoredPosition;
            _logo.localScale = Vector3.zero;

            var sequence = DOTween.Sequence();
            sequence.Append(_logo.DOScale(1f, 0.7f).SetEase(Ease.OutBack));
            sequence.Append(_logo.DOAnchorPosY(basePosition.y + 14f, 1.6f)
                .SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo));
            sequence.SetTarget(_logo);
        }
    }
}

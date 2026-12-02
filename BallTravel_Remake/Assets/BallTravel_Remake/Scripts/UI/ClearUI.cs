using UnityEngine;
using UnityEngine.UI;
using TMPro;
using BallTravel_Remake.Scripts.Managers;

namespace BallTravel_Remake.Scripts.UI
{
    public class ClearUI : MonoBehaviour
    {
        [Tooltip("クリア時に表示するパネル(このスクリプトを付けたオブジェクトとは別のオブジェクトにすること)")]
        [SerializeField] private GameObject _clearPanel;
        [SerializeField] private TMP_Text _clearTimeText;
        [SerializeField] private TMP_Text _rankText;
        [Tooltip("直前のチェックポイントからやり直すボタン")]
        [SerializeField] private Button _retryButton;
        [Tooltip("タイトルに戻るボタン")]
        [SerializeField] private Button _titleButton;

        [Header("ランクの基準タイム(秒)")]
        [Tooltip("この時間以内ならSランク")]
        [SerializeField] private float _sRankTime = 60f;
        [Tooltip("この時間以内ならAランク")]
        [SerializeField] private float _aRankTime = 90f;
        [Tooltip("この時間以内ならBランク。これより遅ければCランク")]
        [SerializeField] private float _bRankTime = 120f;

        void Awake()
        {
            //ボタンはこのUIと一緒に破棄されるため、解除の処理は不要
            _retryButton.onClick.AddListener(OnClickRetry);
            _titleButton.onClick.AddListener(OnClickReturnTitle);

            _clearPanel.SetActive(false);
        }

        void Start()
        {
            GameManager.Instance.OnGameClear += ShowClear;
            GameManager.Instance.OnRespawn += HideClear;
        }

        void OnDestroy()
        {
            GameManager.Instance.OnGameClear -= ShowClear;
            GameManager.Instance.OnRespawn -= HideClear;
        }

        //クリア時にクリアタイムとランクを表示する
        //リトライ後にもう一度クリアすることがあるため、ボタンを押せる状態に戻す
        private void ShowClear()
        {
            float clearTime = GameManager.Instance.Timer;

            _clearTimeText.text = ParseTime(clearTime);
            _rankText.text = EvaluateRank(clearTime);
            SetButtonsInteractable(true);
            _clearPanel.SetActive(true);
        }

        //リトライしたときにパネルを非表示にする
        private void HideClear()
        {
            _clearPanel.SetActive(false);
        }

        //リトライボタン
        private void OnClickRetry()
        {
            //連打で何度も呼ばれないようにする
            SetButtonsInteractable(false);

            GameManager.Instance.Retry();
        }

        //タイトルに戻るボタン
        private void OnClickReturnTitle()
        {
            //連打で何度も呼ばれないようにする
            SetButtonsInteractable(false);

            GameManager.Instance.LoadToTitle();
        }

        private void SetButtonsInteractable(bool interactable)
        {
            _retryButton.interactable = interactable;
            _titleButton.interactable = interactable;
        }

        //クリアタイムからランクを判定する
        private string EvaluateRank(float clearTime)
        {
            if (clearTime <= _sRankTime) return "Rank:S";
            if (clearTime <= _aRankTime) return "Rank:A";
            if (clearTime <= _bRankTime) return "Rank:B";
            return "C";
        }

        private string ParseTime(float time)
        {
            int hh = (int)(time / 3600f);
            int mm = (int)(time / 60f) % 60;
            float ss = time % 60;

            return $"{hh:D2}:{mm:D2}:{ss:00.00}";
        }
    }
}

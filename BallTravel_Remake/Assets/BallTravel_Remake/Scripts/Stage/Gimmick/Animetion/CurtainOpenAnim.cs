using UnityEngine;
using UnityEngine.Events;
using DG.Tweening;
using BallTravel_Remake.Scripts.Managers;


namespace BallTravel_Remake.Scripts.Stage.Gimmick
{
    public class CurtainOpenAnim : MonoBehaviour
    {
        [SerializeField] private GameObject _curtainLeft;
        [SerializeField] private GameObject _curtainRight;

        [SerializeField] private float _openDuration = 1f;
        [SerializeField] private float _openDistance = 5f;

        [Tooltip("幕を開くのに必要なゴールネットの数")]
        [SerializeField] private int _requiredCount = 4;

        [Tooltip("幕が開き始めたときに呼ぶ処理(DoorOpenAnim.Open()など)")]
        [SerializeField] private UnityEvent _onOpened;

        private int _completeCount = 0;
        //チェックポイントに触れた時点のカウント(リトライ時にここへ戻す)
        private int _savedCount = 0;

        //幕が開き始めたらtrue。開いたあとはリトライしてもネットを戻さない(Clearが見る)
        public bool IsOpened { get; private set; } = false;

        private void Start()
        {
            GameManager.Instance.OnCheckPointReached += SaveCount;
            GameManager.Instance.OnRespawn += RestoreCount;
        }

        private void OnDestroy()
        {
            GameManager.Instance.OnCheckPointReached -= SaveCount;
            GameManager.Instance.OnRespawn -= RestoreCount;
        }

        private void SaveCount()
        {
            _savedCount = _completeCount;
        }

        //リトライ時: 幕が開いていなければ、チェックポイント以降に入ったネットの分を戻す
        private void RestoreCount()
        {
            if (IsOpened) return;
            _completeCount = _savedCount;
        }

        public void CompleteLane()
        {
            _completeCount++;
            Debug.Log(_completeCount);
            if (_completeCount >= _requiredCount)
                OpenCurtain();
        }

        private void OpenCurtain()
        {
            IsOpened = true;
            _onOpened?.Invoke();
            // 左右の幕を開くアニメーション
            // アニメーションが終わったら両方のカーテンを非表示にする
            DOTween.Sequence()
                .Append
                (
                _curtainLeft.transform.DOMoveX(
                    _curtainLeft.transform.position.x - _openDistance, _openDuration)
                    .SetEase(Ease.InOutQuad)
                )
                .Join
                (
                _curtainRight.transform.DOMoveX(
                    _curtainRight.transform.position.x + _openDistance, _openDuration)
                    .SetEase(Ease.InOutQuad)
                )
                .OnComplete(() =>
                {
                    GetComponent<BoxCollider>().enabled = false; // カーテンのコライダーを無効化
                    _curtainLeft.SetActive(false);
                    _curtainRight.SetActive(false);
                });
        }
    }
}
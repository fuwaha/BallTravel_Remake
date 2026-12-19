using UnityEngine;
using UnityEngine.Events;
using Cysharp.Threading.Tasks;
using BallTravel_Remake.Scripts.Managers;
using BallTravel_Remake.Scripts.Player;

namespace BallTravel_Remake.Scripts.Stage.Gimmick
{
    [RequireComponent(typeof(SphereCollider))]
    public class Clear : MonoBehaviour
    {
        [SerializeField] private CurtainOpenAnim _curtainOpenAnim;
        [Tooltip("クリアしたら消すものを設定")]
        [SerializeField] private GameObject _deleteObj;

        //以下二つはすべてのレーンで設定するわけではないため、参照する場合はnullチェックを入れる
        [Tooltip("次のレーンの入り口を塞いでいる肋木も消す")]
        [SerializeField] private GameObject _nextRokuboku;
        [Tooltip("クリアしたらチェックポイントを出現させる(全部のレーンじゃない)")]
        [SerializeField] private GameObject _checkPoint;

        [Tooltip("クリアしたら呼ぶ処理(RiseGround.Rise()など)")]
        [SerializeField] private UnityEvent _onPassed;

        //無効にするまでの1フレームの間に、もう一度判定されないようにする
        private bool _isCleared;
        //チェックポイントに触れた時点で入っていたら、リトライしても戻さない
        private bool _isClearedConfirmed;

        private void Start()
        {
            GameManager.Instance.OnCheckPointReached += ConfirmCleared;
            GameManager.Instance.OnRetry += ResetCleared;
        }

        private void OnDestroy()
        {
            GameManager.Instance.OnCheckPointReached -= ConfirmCleared;
            GameManager.Instance.OnRetry -= ResetCleared;
        }

        //チェックポイントに触れたとき: もう入っていたら確定する
        private void ConfirmCleared()
        {
            if (!_isCleared) return;
            _isClearedConfirmed = true;
        }

        //リトライ時: チェックポイント以降に入ったネットだけ未達成に戻す(幕が開いたあとは戻さない)
        private void ResetCleared()
        {
            if (_isClearedConfirmed) return;
            if (_curtainOpenAnim.IsOpened) return;
            _isCleared = false;

            _deleteObj.SetActive(true);
            if (_nextRokuboku != null)
                _nextRokuboku.SetActive(true);
            if (_checkPoint != null)
                _checkPoint.SetActive(false);

            GetComponent<SphereCollider>().enabled = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_isCleared) return;

            if (other.TryGetComponent<PlayerControl>(out _))
            {
                _isCleared = true;
                _curtainOpenAnim.CompleteLane();
                GetComponent<SphereCollider>().enabled = false; // クリア判定のコライダーを無効化
                _onPassed?.Invoke();
                DeactivateNextFrame().Forget();
            }
        }

        //物理のコールバックの中でSetActive(false)すると「Destroying GameObjects immediately is not permitted」が出るので、
        //1フレーム待ってから肋木を非表示にして、チェックポイントを出現させる(クリア判定のコライダーは OnTriggerEnter で無効化済み)
        private async UniTaskVoid DeactivateNextFrame()
        {
            await UniTask.NextFrame(PlayerLoopTiming.Update, this.GetCancellationTokenOnDestroy());
            _deleteObj.SetActive(false);

            if (_nextRokuboku != null)
                _nextRokuboku.SetActive(false);
            if (_checkPoint != null)
                _checkPoint.SetActive(true);
        }

        //デバッグ用の関数
        public void DebugClear()
        {
            if (_isCleared) return;

            _isCleared = true;
            _curtainOpenAnim.CompleteLane();
            GetComponent<SphereCollider>().enabled = false; // クリア判定のコライダーを無効化
            _onPassed?.Invoke();
            DeactivateNextFrame().Forget();
        }
    }
}
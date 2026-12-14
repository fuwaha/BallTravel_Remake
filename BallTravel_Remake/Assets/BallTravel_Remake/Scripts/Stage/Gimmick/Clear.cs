using UnityEngine;
using Cysharp.Threading.Tasks;
using BallTravel_Remake.Scripts.Managers;

namespace BallTravel.Remake.scripts.stage.gimmick
{
    public class Clear : MonoBehaviour
    {
        [SerializeField] private CurtainOpenAnim _curtainOpenAnim;

        //無効にするまでの1フレームの間に、もう一度判定されないようにする
        private bool _isCleared = false;
        //チェックポイントに触れた時点で入っていたら、リトライしても戻さない
        private bool _isClearedConfirmed = false;

        private void Start()
        {
            GameManager.Instance.OnCheckPointReached += ConfirmCleared;
            GameManager.Instance.OnRespawn += ResetCleared;
        }

        private void OnDestroy()
        {
            GameManager.Instance.OnCheckPointReached -= ConfirmCleared;
            GameManager.Instance.OnRespawn -= ResetCleared;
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
            GetComponent<SphereCollider>().enabled = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_isCleared) return;

            if (other.CompareTag("Player"))
            {
                _isCleared = true;
                _curtainOpenAnim.CompleteLane();
                GetComponent<SphereCollider>().enabled = false; // クリア判定のコライダーを無効化
                DeactivateNextFrame().Forget();
            }
        }

        //物理のコールバックの中でSetActive(false)すると「Destroying GameObjects immediately is not permitted」が出るので、
        //1フレーム待ってから肋木とクリア判定のオブジェクトを非表示にする
        private async UniTaskVoid DeactivateNextFrame()
        {
            await UniTask.NextFrame(PlayerLoopTiming.Update, this.GetCancellationTokenOnDestroy());
        }
    }
}
using UnityEngine;
using Cysharp.Threading.Tasks;

namespace BallTravel.Remake.scripts.stage.gimmick
{
    public class Clear : MonoBehaviour
    {
        [SerializeField] private CurtainOpenAnim _curtainOpenAnim;

        //無効にするまでの1フレームの間に、もう一度判定されないようにする
        private bool _isCleared = false;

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
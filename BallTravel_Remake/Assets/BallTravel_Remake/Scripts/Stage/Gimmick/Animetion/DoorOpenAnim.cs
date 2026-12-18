using UnityEngine;
using DG.Tweening;
using BallTravel_Remake.Scripts.Managers;

namespace BallTravel_Remake.Scripts.Stage.Gimmick
{
    //Open()が呼ばれたら、ドアを丁番(このオブジェクトの位置)を軸に開く
    //Open()はCurtainOpenAnimなどのUnityEventからInspectorでつなぐ
    //一度開いたら、リトライしても開いたまま
    public class DoorOpenAnim : MonoBehaviour
    {
        [Tooltip("開く角度(Y軸まわり)。マイナスにすると逆向きに開く")]
        [SerializeField] private float _openAngle = 90f;
        [Tooltip("開くのにかかる秒数")]
        [SerializeField] private float _openDuration = 1f;

        private Tween _openAnim;

        private void Start()
        {
            GameManager.Instance.OnPausing += OpenStop;
            GameManager.Instance.OnExitPause += OpenRestart;
        }

        private void OnDestroy()
        {
            GameManager.Instance.OnPausing -= OpenStop;
            GameManager.Instance.OnExitPause -= OpenRestart;

            _openAnim?.Kill();
        }

        //トリガー側のUnityEventから呼ばれる
        public void Open()
        {
            //二回目以降は開かない
            if (_openAnim != null) return;

            _openAnim = transform.DOLocalRotate(Vector3.up * _openAngle, _openDuration, RotateMode.LocalAxisAdd)
                .SetEase(Ease.OutCubic);
        }

        private void OpenStop()
        {
            //開いている途中だけ止める(終わったTweenは消えているので触らない)
            if (_openAnim == null || !_openAnim.IsActive()) return;
            _openAnim.Pause();
        }

        private void OpenRestart()
        {
            if (_openAnim == null || !_openAnim.IsActive()) return;
            _openAnim.Play();
        }
    }
}

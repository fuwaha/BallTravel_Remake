using UnityEngine;
using UnityEngine.Events;
using DG.Tweening;
using BallTravel_Remake.Scripts.Player;
using BallTravel_Remake.Scripts.Managers;

namespace BallTravel_Remake.Scripts.Stage.Gimmick
{
    //ボールが上に乗ると押される(フタが沈む)ボタン
    //押されたら_onPressedに登録した処理(橋のせり上がり・ゴール出現など)を呼ぶ
    //一度押したら、リトライしても押されたまま
    public class PushButton : MonoBehaviour
    {
        [Tooltip("沈ませるフタ(押す所)")]
        [SerializeField] private Transform _cap;
        [Tooltip("フタが沈む深さ")]
        [SerializeField] private float _pressDepth = 0.1f;
        [Tooltip("フタが沈むまでの時間")]
        [SerializeField] private float _pressDuration = 0.15f;
        [Tooltip("押されたときに呼ぶ処理")]
        [SerializeField] private UnityEvent _onPressed;

        private Tween _pressAnim;

        public bool IsPressed { get; private set; } = false;

        private void Start()
        {
            GameManager.Instance.OnPausing += PressStop;
            GameManager.Instance.OnExitPause += PressRestart;
        }

        private void OnDestroy()
        {
            GameManager.Instance.OnPausing -= PressStop;
            GameManager.Instance.OnExitPause -= PressRestart;

            _pressAnim?.Kill();
        }

        //フタの上にある判定(トリガー)にボールが入ったら押す
        private void OnTriggerEnter(Collider other)
        {
            if (IsPressed) return;
            if (other.attachedRigidbody == null) return;
            if (!other.attachedRigidbody.TryGetComponent<PlayerControl>(out _)) return;

            Press();
        }

        private void Press()
        {
            IsPressed = true;

            _pressAnim = _cap.DOLocalMoveY(_cap.localPosition.y - _pressDepth, _pressDuration)
                .SetEase(Ease.OutQuad)
                .SetLink(gameObject);

            _onPressed?.Invoke();
        }

        private void PressStop()
        {
            if (_pressAnim == null || !_pressAnim.IsActive()) return;
            _pressAnim.Pause();
        }

        private void PressRestart()
        {
            if (_pressAnim == null || !_pressAnim.IsActive()) return;
            _pressAnim.Play();
        }
    }
}

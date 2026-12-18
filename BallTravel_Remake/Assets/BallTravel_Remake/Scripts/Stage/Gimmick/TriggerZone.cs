using UnityEngine;
using UnityEngine.Events;
using BallTravel_Remake.Scripts.Player;

namespace BallTravel_Remake.Scripts.Stage.Gimmick
{
    //プレイヤーが触れたら、Inspectorでつないだ処理を呼ぶ汎用トリガー(RiseGround.Rise()など)
    //コライダーはIs Triggerにしておくこと
    [RequireComponent(typeof(Collider))]
    public class TriggerZone : MonoBehaviour
    {
        [Tooltip("プレイヤーが触れたときに呼ぶ処理")]
        [SerializeField] private UnityEvent _onTriggered;
        [Tooltip("ONなら最初の1回だけ呼ぶ")]
        [SerializeField] private bool _isOnce = true;

        private bool _isTriggered;

        private void OnTriggerEnter(Collider other)
        {
            if (_isOnce && _isTriggered) return;
            if (!other.TryGetComponent<PlayerControl>(out _)) return;

            _isTriggered = true;
            _onTriggered.Invoke();
        }
    }
}

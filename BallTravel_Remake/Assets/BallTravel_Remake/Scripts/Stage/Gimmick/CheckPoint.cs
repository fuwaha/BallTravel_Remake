using BallTravel_Remake.Scripts.Player;
using BallTravel_Remake.Scripts.Managers;
using UnityEngine;
using UnityEngine.Events;
using DG.Tweening;

namespace BallTravel_Remake.Scripts.Stage.Gimmick
{
    public class CheckPoint : MonoBehaviour
    {
        [SerializeField] private Transform _spawnPoint;
        [SerializeField] private Transform _nuno;

        [Tooltip("プレイヤーが触れたときに呼ぶ処理(RiseGround.Rise()など)")]
        [SerializeField] private UnityEvent _onPassed;

        void OnTriggerEnter(Collider other)
        {
            if (other.TryGetComponent<PlayerControl>(out PlayerControl playerControl))
            {
                playerControl.SetNewRespawnTransform(_spawnPoint);
                _nuno.DOLocalMoveY(0f, 1f);
                _onPassed?.Invoke();
                GameManager.Instance.ReachCheckPoint();
                Destroy(this);
                Destroy(GetComponent<BoxCollider>());
            }
            else
            {
                Debug.Log("PlayerControlが検出できなかった");
            }
        }
    }
}

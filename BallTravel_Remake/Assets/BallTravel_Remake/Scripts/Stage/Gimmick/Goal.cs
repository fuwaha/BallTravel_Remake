using UnityEngine;
using BallTravel_Remake.Scripts.Managers;
using BallTravel_Remake.Scripts.Player;

namespace BallTravel_Remake.Scripts.Stage.Gimmick
{
    public class Goal : MonoBehaviour
    {
        private void OnTriggerEnter(Collider other)
        {
            if (other.TryGetComponent<PlayerControl>(out _))
            {
                GameManager.Instance.ClearGame();
            }
        }
    }
}

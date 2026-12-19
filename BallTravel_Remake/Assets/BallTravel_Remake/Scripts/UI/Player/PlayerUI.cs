using UnityEngine;
using BallTravel_Remake.Scripts.Player;
using BallTravel_Remake.Scripts.Managers;

namespace BallTravel_Remake.Scripts.UI
{
    public class PlayerUI : MonoBehaviour
    {
        private Canvas _UIcanvas;
        public Health Health { get; private set; }
        public PlayerStatus PlayerStatus { get; private set; }
        public PlayerControl PlayerControl { get; private set; }

        void Awake()
        {
            _UIcanvas = GetComponent<Canvas>();
            Health = transform.parent.GetComponent<Health>();
            PlayerStatus = transform.parent.GetComponent<PlayerStatus>();
            PlayerControl = transform.parent.GetComponent<PlayerControl>();

            GameManager.Instance.OnPausing += HideUI;
            GameManager.Instance.OnExitPause += ShowUI;

            // 配下のUI部品を自動で集めて紐づける(非アクティブなものも含む)
            foreach (var part in GetComponentsInChildren<IPlayerUIPart>(true))
            {
                part.Bind(this);
            }
        }

        void OnDestroy()
        {
            GameManager.Instance.OnPausing -= HideUI;
            GameManager.Instance.OnExitPause -= ShowUI;
        }

        private void HideUI()
        {
            _UIcanvas.enabled = false;
        }
        
        private void ShowUI()
        {
            _UIcanvas.enabled = true;
        }
    }
}

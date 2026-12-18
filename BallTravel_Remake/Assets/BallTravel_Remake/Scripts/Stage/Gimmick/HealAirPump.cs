using BallTravel_Remake.Scripts.Player;
using BallTravel_Remake.Scripts.Managers;
using UnityEngine;

namespace BallTravel_Remake.Scripts.Stage.Gimmick
{
    //とると消える、その後一定時間で復活
    public class HealAirPump : MonoBehaviour
    {
        //空気入れのモデル
        private GameObject _airPumpModel;
        //消えている時間
        [SerializeField] private float _inActiveDuration = 20.0f;
        //タイマー
        private float _activateTimer = 0f; 
        private void Start()
        {
            _airPumpModel = transform.GetChild(0).gameObject;
        }

        void Update()
        {
            if (_airPumpModel.activeSelf) return;
            if (_inActiveDuration <= 0f) return;
            if (GameManager.Instance.IsClear) return;
            if (GameManager.Instance.IsOver) return;
            if (GameManager.Instance.IsPause) return;

            _activateTimer += Time.deltaTime;

            if (_activateTimer >= _inActiveDuration)
            {
                _airPumpModel.SetActive(true);
                _activateTimer = 0f;
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!_airPumpModel.activeSelf) return;

            if (other.TryGetComponent<Health>(out Health health))
            {
                health.Heal(30f);
                _airPumpModel.SetActive(false);
            }
        }
    }
}

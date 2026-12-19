using UnityEngine;
using BallTravel_Remake.Scripts.Managers;

namespace BallTravel_Remake.Scripts.Player
{
    public class PlayerLogic : MonoBehaviour
    {
        [SerializeField] private CameraControl _cameraControl;
        private PlayerControl _player;
        private PlayerInput _playerInput;

        private void Awake()
        {
            _player = GetComponent<PlayerControl>();
            _playerInput = GetComponent<PlayerInput>();
        }

        //GameManagerのAwakeより後に参照する必要があるため、購読はStartで行う
        private void Start()
        {
            GameManager.Instance.OnRetry += ResetCameraRotation;
        }

        private void OnDestroy()
        {
            GameManager.Instance.OnRetry -= ResetCameraRotation;
        }

        //リスポーン時: カメラをリスポーン地点の向き(正面)に戻す
        private void ResetCameraRotation()
        {
            _cameraControl.ResetRotation(_player.RespawnRotation.eulerAngles.y);
        }

        private void Update()
        {
            _player.SwitchPause(_playerInput.IsPausePressed);

            if (GameManager.Instance.IsPause) return;
            if (GameManager.Instance.IsOver) return;
            if (GameManager.Instance.IsClear) return;

            _cameraControl.RotateCamera(_playerInput.LookRotation, _playerInput.IsUsingMouse);
            _player.Jump(_playerInput.IsJumpPressed, _playerInput.IsHangInPressed);
        }

        private void FixedUpdate()
        {
            if (GameManager.Instance.IsPause) return;
            if (GameManager.Instance.IsOver) return;
            if (GameManager.Instance.IsClear) return;

            _player.Move
            (
                _playerInput.MoveDirection,
                _playerInput.IsMoving
            );
        }
    }
}

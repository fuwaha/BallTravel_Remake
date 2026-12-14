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

        private void Update()
        {
            _player.SwitchPause(_playerInput.IsPausePressed);

            if (GameManager.Instance.IsPause) return;
            if (GameManager.Instance.IsOver) return;
            if (GameManager.Instance.IsClear) return;

            _cameraControl.RotateCamera(_playerInput.LookRotation);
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

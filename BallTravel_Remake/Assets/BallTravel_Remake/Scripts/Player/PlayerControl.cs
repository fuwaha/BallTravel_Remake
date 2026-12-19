using System;
using UnityEngine;
using BallTravel_Remake.Scripts.Managers;
using BallTravel_Remake.Scripts.Common;

namespace BallTravel_Remake.Scripts.Player
{
    public class PlayerControl : MonoBehaviour
    {
        [SerializeField] private Camera _playerCamera;
        private Rigidbody _rb;
        private SphereCollider _sphereCollider;
        [Tooltip("リスポーン時に軌跡を消すため、子オブジェクトのTrailを入れる")]
        [SerializeField] private TrailRenderer _trail;
        [Tooltip("初期スポーンポイント(チェックポイントを通ってなければここに戻される)")]
        [SerializeField] private Transform _startSpawnPoint;

        [SerializeField] private float _moveSpeed = 5f;
        [SerializeField] private float _sprintMoveSpeed = 3f;
        [Tooltip("踏ん張り開始してからジャンプ力が最大になるまでの時間")]
        [SerializeField] private float _maxJumpForceSeconds = 1f;
        [Tooltip("最小ジャンプ力")]
        [SerializeField] private float _minJumpForce = 5f;
        [Tooltip("最大ジャンプ力")]
        [SerializeField] private float _maxJumpForce = 8f;
        [Tooltip("入力がない場合、徐々に速度を減衰させる力の大きさ")]
        [SerializeField] private float _delayForce = 10f;
        [Tooltip("接地判定の対象にするレイヤー")]
        [SerializeField] private LayerMask _groundLayer;
        //リスポーンするときの位置と向きを保存しておく変数
        //Transformのまま持つと、初期値がプレイヤー自身を指して一緒に動いてしまうため、値で保存する
        private Vector3 _respawnPosition;
        private Quaternion _respawnRotation;
        public Quaternion RespawnRotation => _respawnRotation;

        private float _addJumpForceFromSeconds = 0f;

        //ポーズに入る直前の速度(解除時に復元する)
        private Vector3 _savedLinearVelocity;
        private Vector3 _savedAngularVelocity;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _sphereCollider = GetComponent<SphereCollider>();
            //最初のチェックポイントを通るまでは、初期スポーンポイント(未設定なら開始位置)に戻す
            if (_startSpawnPoint != null)
            {
                SetNewRespawnTransform(_startSpawnPoint);
            }
            else
            {
                _respawnPosition = transform.position;
                _respawnRotation = transform.rotation;
            }
            _addJumpForceFromSeconds = (_maxJumpForce - _minJumpForce) / _maxJumpForceSeconds;
        }

        //GameManagerのAwakeより後に参照する必要があるため、購読はStartで行う
        private void Start()
        {
            GameManager.Instance.OnPausing += OnPause;
            GameManager.Instance.OnExitPause += OnResume;
            GameManager.Instance.OnGameOver += OnGameEndStop;
            GameManager.Instance.OnGameClear += OnGameEndStop;
            GameManager.Instance.OnRetry += Respawn;
        }

        private void OnDestroy()
        {
            GameManager.Instance.OnPausing -= OnPause;
            GameManager.Instance.OnExitPause -= OnResume;
            GameManager.Instance.OnGameOver -= OnGameEndStop;
            GameManager.Instance.OnGameClear -= OnGameEndStop;
            GameManager.Instance.OnRetry -= Respawn;
        }

        //ゲームオーバー、クリアになったとき: ジャンプのためを捨てて、Rigidbodyを止める
        //リトライで位置ごと戻すため、速度は保存しない(クリア時は再開しない)
        private void OnGameEndStop()
        {
            _currentJumpForce = _minJumpForce;
            _isCharging = false;
            OnJumpForceReset?.Invoke();

            _rb.isKinematic = true;
        }

        //ポーズに入ったとき: ジャンプのためを捨てて、Rigidbodyを止める
        private void OnPause()
        {
            if (GameManager.Instance.IsPause) return;

            //ジャンプのため状態を捨てて、ゲージUIもリセットする
            _currentJumpForce = _minJumpForce;
            _isCharging = false;
            OnJumpForceReset?.Invoke();

            //isKinematicにすると速度が0になるため、先に保存してから止める
            _savedLinearVelocity = _rb.linearVelocity;
            _savedAngularVelocity = _rb.angularVelocity;
            _rb.isKinematic = true;
        }

        //ポーズを解除したとき: 止まる直前の動きを再開する
        private void OnResume()
        {
            if (!GameManager.Instance.IsPause) return;

            //isKinematicを戻してから、保存した速度を入れ直す
            _rb.isKinematic = false;
            _rb.linearVelocity = _savedLinearVelocity;
            _rb.angularVelocity = _savedAngularVelocity;
        }

        /// <summary>
        ///     入力に基づく移動処理
        /// </summary>
        /// <param name="vectorXZ"></param>
        /// 
        public void Move(Vector2 vectorXZ, bool isMoving)
        {
            //入力がない場合は徐々に減速させる
            if (isMoving == false)
            {
                Vector3 velocity = _rb.linearVelocity;

                // XZだけ減速
                Vector3 horizontalVelocity = new Vector3(velocity.x, 0, velocity.z);
                horizontalVelocity = Vector3.MoveTowards(
                    horizontalVelocity,
                    Vector3.zero,
                    _delayForce * Time.fixedDeltaTime);

                // Yはそのまま
                _rb.linearVelocity = new Vector3(
                    horizontalVelocity.x,
                    velocity.y,
                    horizontalVelocity.z);

                // 回転速度も減衰させる
                _rb.angularVelocity = Vector3.MoveTowards(
                    _rb.angularVelocity,
                    Vector3.zero,
                    _delayForce * Time.fixedDeltaTime);
                return;
            }

            // カメラ方向の移動ベクトル計算
            var moveDirection =
                _playerCamera.transform.right * vectorXZ.x +
                _playerCamera.transform.forward * vectorXZ.y;
            moveDirection.y = 0;
            moveDirection.Normalize();

            _rb.AddForce(moveDirection * _moveSpeed);
        }

        private float _currentJumpForce = 0f;
        //踏ん張り + ジャンプでためている途中かどうか
        private bool _isCharging = false;
        //ジャンプ直後は地面から離れても接地判定が数フレーム残り、AddForceが重なって高く飛んでしまう
        //そのため、ジャンプしてからこの秒数の間は接地していない扱いにする
        private const float JUMP_IGNORE_GROUND_SECONDS = 1f;
        //最後にジャンプした時刻(最初はジャンプ済みと判定されないよう十分小さい値にしておく)
        private float _lastJumpTime = float.NegativeInfinity;
        public event Action<float> OnJumpForceChanged;
        public event Action OnJumpForceReset;
        public void Jump(bool isJumpPressed, bool isHangInPressed)
        {
            if (!IsGrounded())
            {
                OnJumpForceReset?.Invoke();
                _currentJumpForce = _minJumpForce;
                _isCharging = false;
                return;
            }

            //踏ん張り + ジャンプボタンを押している場合は力をためる
            if (isJumpPressed && isHangInPressed)
            {
                _isCharging = true;
                _currentJumpForce += _addJumpForceFromSeconds * Time.deltaTime;
                _currentJumpForce = Mathf.Clamp(_currentJumpForce, _minJumpForce, _maxJumpForce);
                OnJumpForceChanged?.Invoke(CommonMethod.ParsePercent(_currentJumpForce, _minJumpForce, _maxJumpForce));
                return;
            }

            //そのままジャンプボタンを離したらためジャンプ(踏ん張りは押したまま)
            bool isChargedJump = _isCharging && !isJumpPressed && isHangInPressed;
            //ジャンプボタン単押しはminJumpForceでそのままジャンプ(ためていた場合は対象外)
            bool isNormalJump = !_isCharging && isJumpPressed && !isHangInPressed;

            if (isChargedJump || isNormalJump)
            {
                _rb.AddForce(Vector3.up * _currentJumpForce, ForceMode.Impulse);
                _lastJumpTime = Time.time;
            }

            //ジャンプした場合も、途中で踏ん張りボタンを離した場合もリセット(ジャンプはしない)
            _currentJumpForce = _minJumpForce;
            OnJumpForceReset?.Invoke();

            //ジャンプボタンを離すまでは、ためた状態を引きずって単押しジャンプしないようにする
            if (!isJumpPressed)
            {
                _isCharging = false;
            }
        }

        private bool IsGrounded()
        {
            //ジャンプ直後は接地判定を無視する
            if (Time.time - _lastJumpTime < JUMP_IGNORE_GROUND_SECONDS) return false;

            //接地判定をレイヤーでしている
            return Physics.Raycast
            (
                transform.position,
                Vector3.down,
                0.4f,
                _groundLayer
            );
        }

        public void SwitchPause(bool pause)
        {
            if (!pause) return;

            GameManager.Instance.SwitchPausingFromKey();
        }

        public void SetNewRespawnTransform(Transform newTransform)
        {
            _respawnPosition = newTransform.position;
            _respawnRotation = newTransform.rotation;
        }
        
        //リトライ時(OnRespawn)に呼ばれる: 保存した位置にワープしてから、止めていたRigidbodyを戻す
        private void Respawn()
        {
            //ワープ中に地形やゴールの判定に触れないよう、当たり判定を切っておく
            _sphereCollider.enabled = false;

            //transformだけだと補間に上書きされて途中で止まることがあるため、Rigidbody側の位置も直接入れる
            _rb.position = _respawnPosition;
            _rb.rotation = _respawnRotation;
            transform.position = _respawnPosition;
            transform.rotation = _respawnRotation;

            //ワープ前の位置から伸びた軌跡が見えないよう、トレイルを消す
            _trail.Clear();

            _rb.isKinematic = false;
            _rb.linearVelocity = Vector3.zero;
            _rb.angularVelocity = Vector3.zero;

            _sphereCollider.enabled = true;
        }
    }
}

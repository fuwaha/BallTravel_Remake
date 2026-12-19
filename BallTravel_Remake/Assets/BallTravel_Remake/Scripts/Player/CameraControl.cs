using UnityEngine;

namespace BallTravel_Remake.Scripts.Player
{
    public class CameraControl : MonoBehaviour
    {
        [SerializeField] private Transform _target;
        [SerializeField] private Vector3 _offset = new Vector3(0f, 1.5f, -6f);
        [SerializeField] private Vector2 _cameraSpeed = new Vector2(3, 3);
        [Tooltip("カメラの下回転の制限")]
        [SerializeField] private float _minPitch = 30f;
        [Tooltip("カメラの上回転の制限")]
        [SerializeField] private float _maxPitch = 90f;
        [Tooltip("障害物のレイヤーを指定")]
        [SerializeField] private LayerMask _obstacleLayer;
        [Tooltip("カメラが障害物との間に設ける間隔")]
        [SerializeField] private float _cameraRadius = 0.2f;
        [Tooltip("コントローラー操作時の視点速度の補正値(入力 × deltaTime × この値)")]
        [SerializeField] private float _gamepadSpeedScale = 100f;
        [Tooltip("開始直後に視点入力を無視する時間(秒)")]
        [SerializeField] private float _ignoreInputTime = 0.2f;

        private float _yaw = 0f;
        private float _pitch = 0f;
        private float _ignoreInputTimer = 0f;
        //リスポーン時に戻すため、開始時のピッチを保存しておく
        private float _startPitch = 0f;

        private Quaternion CameraRotation =>
        Quaternion.Euler(_pitch,_yaw, 0f);

        void Start()
        {
            //シーンに置いたカメラの向きから開始する(ピッチは-180〜180に直してから制限内に収める)
            Vector3 euler = transform.eulerAngles;
            _yaw = euler.y;
            _pitch = Mathf.Clamp(Mathf.DeltaAngle(0f, euler.x), _minPitch, _maxPitch);
            _startPitch = _pitch;

            _ignoreInputTimer = _ignoreInputTime;

            transform.position =
            _target.position + transform.rotation * _offset;
        }

        //リスポーン時に呼ぶ: 指定の向きを正面にして、ピッチは開始時に戻す
        public void ResetRotation(float yaw)
        {
            _yaw = yaw;
            _pitch = _startPitch;
            //フェード中に溜まった入力で振れないよう、少しの間入力を無視する
            _ignoreInputTimer = _ignoreInputTime;
        }
        public void RotateCamera(Vector2 rotation, bool isUsingMouse)
        {
            //開始直後は読み込みで溜まった入力が入るので無視する
            if (_ignoreInputTimer > 0f)
            {
                _ignoreInputTimer -= Time.deltaTime;
                return;
            }

            //マウスはフレームごとの移動量なのでdeltaTimeを掛けない
            Vector2 delta = isUsingMouse
                ? rotation
                : rotation * Time.deltaTime * _gamepadSpeedScale;

            _yaw += delta.x * _cameraSpeed.x;
            _pitch -= delta.y * _cameraSpeed.y;
            _pitch = Mathf.Clamp(_pitch, _minPitch, _maxPitch);
        }

        //カメラとターゲットの間の障害物を検知し、カメラを移動させる関数
        private void CameraTransformToRayHitPos()
        {
            //カメラの所定位置
            Vector3 desiredPos =
            _target.position + transform.rotation * _offset;

            //カメラからターゲットへの距離を計算
            Vector3 rayDirection =
            desiredPos - _target.transform.position;

            float distance = rayDirection.magnitude;

            //カメラとターゲットの間にRayを発射する
            Ray ray = new Ray(_target.position, rayDirection.normalized);
            if (Physics.Raycast(ray,out RaycastHit hit,distance,_obstacleLayer))
            {
                //Rayに障害物が当たればそこにカメラを移動
                transform.position =
                hit.point - ray.direction * _cameraRadius;
            }
            else
            {
                //何もなければ所定位置へ
                transform.position = desiredPos;
            }
        }
        private void LateUpdate()
        {
            transform.rotation = CameraRotation;
            CameraTransformToRayHitPos();
        }


    }
}

using UnityEngine;
using DG.Tweening;

namespace BallTravel_Remake.Scripts.UI
{
    //タイトル画面の背景で、ボールを左右に転がし続ける
    //左→右は跳ねずに転がり、右→左は跳ねながら戻る
    //経路の数値は、Titleシーンのカメラ(-X方向を向いている。画面の右が+Z、左が-Z)に合わせて決め打ちにしている
    public class TitleBallRoll : MonoBehaviour
    {
        //ボールが転がる線(カメラとベンチの間)
        private const float ROLL_X = -12.5f;
        //左端・右端(画面の外から出入りする位置)
        private const float LEFT_Z = 17.8f;
        private const float RIGHT_Z = 29.0f;

        //左→右(跳ねない)
        private const float FORWARD_DURATION = 5f;
        //右→左(跳ねながら戻る)
        private const float RETURN_DURATION = 6f;
        private const int HOP_COUNT = 3;
        private const float HOP_HEIGHT = 0.4f;
        //端で止まる時間
        private const float WAIT_DURATION = 1f;

        private const string MODEL_NAME = "Model";

        private Sequence _sequence;

        void Start()
        {
            var model = transform.Find(MODEL_NAME);
            //地面に接するように、ボールの半径(メッシュの大きさ)を高さにする
            float radius = model.GetComponentInChildren<Renderer>().bounds.extents.y;
            transform.position = new Vector3(ROLL_X, radius, LEFT_Z);

            //転がった距離÷半径が回転角(ラジアン)。+Z方向に転がるときはX軸まわりにプラスの向きに回る
            //往路と復路で距離が同じなので、1周すると回転が元に戻る
            float rollAngle = (RIGHT_Z - LEFT_Z) / radius * Mathf.Rad2Deg;

            _sequence = DOTween.Sequence();

            //左→右
            _sequence.Append(transform.DOMoveZ(RIGHT_Z, FORWARD_DURATION).SetEase(Ease.Linear));
            _sequence.Join(model.DOLocalRotate(new Vector3(rollAngle, 0f, 0f), FORWARD_DURATION, RotateMode.LocalAxisAdd)
                .SetEase(Ease.Linear));
            _sequence.AppendInterval(WAIT_DURATION);

            //右→左(跳ねながら)
            _sequence.Append(transform.DOMoveZ(LEFT_Z, RETURN_DURATION).SetEase(Ease.Linear));
            _sequence.Join(model.DOLocalRotate(new Vector3(-rollAngle, 0f, 0f), RETURN_DURATION, RotateMode.LocalAxisAdd)
                .SetEase(Ease.Linear));
            _sequence.Join(CreateHops(radius));
            _sequence.AppendInterval(WAIT_DURATION);

            _sequence.SetLoops(-1, LoopType.Restart);
            _sequence.SetTarget(transform);
        }

        void OnDestroy()
        {
            _sequence.Kill();
        }

        //復路の間に、HOP_COUNT回跳ねる(1回の長さ = 復路の時間÷回数)
        private Sequence CreateHops(float radius)
        {
            float hopDuration = RETURN_DURATION / HOP_COUNT;
            var hops = DOTween.Sequence();
            for (int i = 0; i < HOP_COUNT; i++)
            {
                hops.Append(transform.DOMoveY(radius + HOP_HEIGHT, hopDuration / 2f).SetEase(Ease.OutQuad));
                hops.Append(transform.DOMoveY(radius, hopDuration / 2f).SetEase(Ease.InQuad));
            }
            return hops;
        }
    }
}

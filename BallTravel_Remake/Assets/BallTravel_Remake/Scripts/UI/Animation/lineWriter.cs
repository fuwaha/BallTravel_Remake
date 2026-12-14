using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using Cysharp.Threading.Tasks;


//線を引いて、その先にボールを表示するスクリプト
public class lineWriter : MonoBehaviour
{
    [Tooltip("線を書き終わる時間")]
    [SerializeField] private float _writeTime = 1;
    [Tooltip("ボールのアルファを0から1にするまでの時間")]
    [SerializeField] private float _printTime = 1;
    [SerializeField] private Image _line;
    [SerializeField] private Image _ball;

    void Awake()
    {
        _line.fillAmount = 0;
        if (_ball != null)
        {
            _ball.color = new Color(1, 1, 1, 0);
            _ball.gameObject.SetActive(false);
        }
    }

    private async UniTaskVoid Start()
    {
        //始まってからすぐ書くと違和感があるので少し待つ
        await UniTask.WaitForSeconds(0.3f);

        _line.DOFillAmount(1, _writeTime);
        await UniTask.WaitForSeconds(_writeTime + 0.5f);

        _ball.gameObject.SetActive(true);
        _ball.DOColor(new Color(1, 1, 1, 1), _printTime);
    }
}

using UnityEngine;
using DG.Tweening;

public class UIRotate : MonoBehaviour
{
    [Tooltip("一回転する時間")]
    [SerializeField] private float _rotateTime = 1.5f;
    [Tooltip("falseなら左回転")]
    [SerializeField] private bool _isRightRotate = false;

    void Start()
    {
        Vector3 rotateDir = _isRightRotate ? new Vector3(0, 0, -360) : new Vector3(0, 0, 360);

        transform.DOLocalRotate(rotateDir, _rotateTime, RotateMode.FastBeyond360)
        .SetEase(Ease.Linear)
        .SetLoops(-1);
    }
}

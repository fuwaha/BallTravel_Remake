using System;
using UnityEngine;
using DG.Tweening;


namespace BallTravel.Remake.scripts.stage.gimmick
{
    public class CurtainOpenAnim : MonoBehaviour
    {
        [SerializeField] private GameObject _curtainLeft;
        [SerializeField] private GameObject _curtainRight;

        [SerializeField] private float _openDuration = 1f;
        [SerializeField] private float _openDistance = 5f;

        private int _completeCount = 0;
        private const int LANE_COUNT = 3; // クリアする必要のあるレーンの数

        public void CompleteLane()
        {
            _completeCount++;
            Debug.Log(_completeCount);
            if (_completeCount >= LANE_COUNT)
                OpenCurtain();
        }

        private void OpenCurtain()
        {
            // 左右の幕を開くアニメーション
            // アニメーションが終わったら両方のカーテンを非表示にする
            DOTween.Sequence()
                .Append
                (
                _curtainLeft.transform.DOMoveX(
                    _curtainLeft.transform.position.x - _openDistance, _openDuration)
                    .SetEase(Ease.InOutQuad)
                )
                .Join
                (
                _curtainRight.transform.DOMoveX(
                    _curtainRight.transform.position.x + _openDistance, _openDuration)
                    .SetEase(Ease.InOutQuad)
                )
                .OnComplete(() =>
                {
                    GetComponent<BoxCollider>().enabled = false; // カーテンのコライダーを無効化
                    _curtainLeft.SetActive(false);
                    _curtainRight.SetActive(false);
                });
        }
    }
}
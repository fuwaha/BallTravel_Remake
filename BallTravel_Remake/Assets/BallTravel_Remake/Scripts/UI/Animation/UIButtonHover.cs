using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using DG.Tweening;

namespace BallTravel_Remake.Scripts.UI
{
    //ボタンにカーソルを乗せたときに少し拡大する
    public class UIButtonHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] private float _hoverScale = 1.08f;
        [SerializeField] private float _duration = 0.12f;

        private Button _button;

        void Awake()
        {
            _button = GetComponent<Button>();
        }

        void OnDisable()
        {
            transform.DOKill();
            transform.localScale = Vector3.one;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (!_button.interactable) return;
            transform.DOKill();
            transform.DOScale(_hoverScale, _duration);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            transform.DOKill();
            transform.DOScale(1f, _duration);
        }
    }
}

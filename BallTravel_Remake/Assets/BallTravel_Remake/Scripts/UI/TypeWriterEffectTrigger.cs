using UnityEngine;
using Cysharp.Threading.Tasks;
using BallTravel_Remake.Scripts.Player;

namespace BallTravel_Remake.Scripts.UI
{
    [RequireComponent(typeof(BoxCollider))]
    public class TypeWriterEffectTrigger : MonoBehaviour
    {
        [SerializeField] private string _tutorialText;
        [Tooltip("1文字表示するごとの間隔（秒）")]
        [SerializeField] private float _showSpeed = 0.1f;
        [Tooltip("全文字表示し終わったら待機する時間")]
        [SerializeField] private float _holdTime = 2f;
        [Tooltip("1文字消すごとの間隔（秒）")]
        [SerializeField] private float _eraseSpeed = 0.1f;

        private void Reset()
        {
            GetComponent<BoxCollider>().isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (TypeWriterEffect.Instance == null) return;

            if (other.TryGetComponent<PlayerControl>(out _))
            {

                TypeWriterEffect.Instance.ShowText(
                    _showSpeed,
                    _holdTime,
                    _eraseSpeed,
                    _tutorialText).Forget();

                GetComponent<BoxCollider>().enabled = false;
            }
        }
    }
}

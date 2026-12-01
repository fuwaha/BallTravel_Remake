using TMPro;
using UnityEngine;
using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using BallTravel_Remake.Scripts.Managers;

namespace BallTravel_Remake.Scripts.UI
{
    public class TypeWriterEffect : MonoBehaviour
    {
        [SerializeField] private TMP_Text _tutorialUI;
        private CancellationToken _destroyToken;
        private CancellationTokenSource _showCts;
        public static TypeWriterEffect Instance { get; private set; }

        void Awake()
        {
            if (Instance == null)
                Instance = this;

            _destroyToken = this.GetCancellationTokenOnDestroy();
        }

        void Start()
        {
            GameManager.Instance.OnGameClear += StopAndClear;
            GameManager.Instance.OnGameOver += StopAndClear;
        }

        void OnDestroy()
        {
            GameManager.Instance.OnGameClear -= StopAndClear;
            GameManager.Instance.OnGameOver -= StopAndClear;
        }

        //表示中の処理を中断してテキストを空にする
        private void StopAndClear()
        {
            _showCts?.Cancel();
            _tutorialUI.text = "";
        }

        //テキストをタイプライターのように一文字ずつ表示、一定時間で削除
        public async UniTask ShowText(float showSpeed,float holdTime,float eraseSpeed,string uiText)
        {
            // 破棄用トークンとつないだ、この呼び出し専用のCTSを作る
            CancellationTokenSource prevCts = _showCts;
            CancellationTokenSource cts = CancellationTokenSource.CreateLinkedTokenSource(_destroyToken);
            _showCts = cts;
            CancellationToken token = cts.Token;

            // 先に最新を差し替えてから前の表示を中断する（前の finally が最新ではないと判断できるように）
            prevCts?.Cancel();

            try
            {
                _tutorialUI.text = "";

                //表示
                for (int i = 0; i < uiText.Length; i++)
                {
                    // \n を検出したら改行する
                    if (uiText[i] == '\\' && i + 1 < uiText.Length
                        && uiText[i + 1] == 'n')
                    {
                        _tutorialUI.text += "\n";
                        i++; // 次の n をスキップ
                    }
                    else
                    {
                        _tutorialUI.text += uiText[i];
                    }

                    await UniTask.Delay(TimeSpan.FromSeconds(showSpeed), cancellationToken: token);
                }

                //しばらくそのまま
                await UniTask.Delay(TimeSpan.FromSeconds(holdTime), cancellationToken: token);

                //末尾から一文字ずつ消す
                string shownText = _tutorialUI.text;
                for (int i = shownText.Length - 1; i >= 0; i--)
                {
                    _tutorialUI.text = shownText.Substring(0, i);
                    await UniTask.Delay(TimeSpan.FromSeconds(eraseSpeed), cancellationToken: token);
                }
            }
            finally
            {
                // 自分が最新の呼び出しのときだけ後片付けをする
                if (_showCts == cts)
                {
                    _showCts = null;

                    if (_tutorialUI != null)
                        _tutorialUI.text = "";
                }

                cts.Dispose();
            }
        }
    }
}

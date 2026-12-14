using UnityEngine;
using UnityEngine.UI;

namespace BallTravel_Remake.Scripts.UI
{
    //2Dのボール画像に、陰影(左上にハイライト、右下に影)を重ねる
    //ボール画像はUIRotateで回転するので、画像の子ではなく「兄弟」として重ねる(光源がボールと一緒に回らないように)
    //ボールは動かない前提なので、最初に位置・大きさを合わせるだけで追従はしない
    //重ねる画像はスクリプトで生成するので、見た目の調整はこのスクリプトの値を変える
    [RequireComponent(typeof(Image))]
    public class UIBallShade : MonoBehaviour
    {
        private const int TEXTURE_SIZE = 128;
        private const string SHADE_NAME = "BallShade";

        [Tooltip("陰影の円の大きさ(画像に対する割合)。ボールの縁からはみ出る/足りないときに調整")]
        [SerializeField, Range(0.8f, 1f)] private float _radius = 0.96f;
        [Tooltip("影の濃さ")]
        [SerializeField, Range(0f, 1f)] private float _shadowStrength = 0.55f;
        [Tooltip("ハイライトの強さ")]
        [SerializeField, Range(0f, 1f)] private float _highlightStrength = 0.5f;

        private static Sprite _sprite;
        private static float _spriteRadius;
        private static float _spriteShadow;
        private static float _spriteHighlight;

        private RectTransform _rect;
        private RectTransform _shadeRect;

        void Start()
        {
            _rect = (RectTransform)transform;

            var shade = new GameObject(SHADE_NAME, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement));
            _shadeRect = (RectTransform)shade.transform;
            _shadeRect.SetParent(_rect.parent, false);
            //ボールの1つ上に重ねる
            _shadeRect.SetSiblingIndex(_rect.GetSiblingIndex() + 1);
            shade.GetComponent<LayoutElement>().ignoreLayout = true;

            var image = shade.GetComponent<Image>();
            image.sprite = GetSprite(_radius, _shadowStrength, _highlightStrength);
            image.raycastTarget = false;

            CopyLayout();
        }

        void OnEnable()
        {
            if (_shadeRect != null) _shadeRect.gameObject.SetActive(true);
        }

        void OnDisable()
        {
            if (_shadeRect != null) _shadeRect.gameObject.SetActive(false);
        }

        void OnDestroy()
        {
            if (_shadeRect != null) Destroy(_shadeRect.gameObject);
        }

        //ボールと同じ位置・大きさにする(回転は写さない)
        private void CopyLayout()
        {
            _shadeRect.anchorMin = _rect.anchorMin;
            _shadeRect.anchorMax = _rect.anchorMax;
            _shadeRect.pivot = _rect.pivot;
            _shadeRect.anchoredPosition = _rect.anchoredPosition;
            _shadeRect.sizeDelta = _rect.sizeDelta;
            _shadeRect.localScale = _rect.localScale;
        }

        //球に見えるように、法線と光の向きから陰影を計算したテクスチャを作る(同じ設定のボールでは使い回す)
        private static Sprite GetSprite(float radius, float shadow, float highlight)
        {
            if (_sprite != null && _spriteRadius == radius && _spriteShadow == shadow && _spriteHighlight == highlight)
            {
                return _sprite;
            }

            var texture = new Texture2D(TEXTURE_SIZE, TEXTURE_SIZE, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            //光は左上手前から
            var light = new Vector3(-0.5f, 0.6f, 0.62f).normalized;
            var shadowColor = new Color(0.12f, 0.05f, 0.02f);
            var pixels = new Color[TEXTURE_SIZE * TEXTURE_SIZE];

            for (int y = 0; y < TEXTURE_SIZE; y++)
            {
                for (int x = 0; x < TEXTURE_SIZE; x++)
                {
                    //-1〜1の座標。円の外は透明
                    float px = (x + 0.5f) / TEXTURE_SIZE * 2f - 1f;
                    float py = (y + 0.5f) / TEXTURE_SIZE * 2f - 1f;
                    float dist = Mathf.Sqrt(px * px + py * py) / radius;
                    if (dist >= 1f)
                    {
                        pixels[y * TEXTURE_SIZE + x] = Color.clear;
                        continue;
                    }

                    //球の表面の法線
                    var normal = new Vector3(px / radius, py / radius, Mathf.Sqrt(1f - dist * dist));
                    float diffuse = Vector3.Dot(normal, light);

                    //光が当たらない側ほど暗く
                    float shadeAmount = Mathf.Clamp01((0.45f - diffuse) / 1.2f);
                    //ハイライトは光源側の小さな点(ツヤ)
                    float specular = Mathf.Pow(Mathf.Max(0f, diffuse), 24f);

                    var color = Color.Lerp(shadowColor, Color.white, specular);
                    float alpha = Mathf.Max(shadeAmount * shadow, specular * highlight);
                    //縁をなめらかにして、ギザギザを防ぐ
                    alpha *= Mathf.Clamp01((1f - dist) * 12f);
                    color.a = alpha;
                    pixels[y * TEXTURE_SIZE + x] = color;
                }
            }

            texture.SetPixels(pixels);
            texture.Apply();

            _sprite = Sprite.Create(texture, new Rect(0, 0, TEXTURE_SIZE, TEXTURE_SIZE), new Vector2(0.5f, 0.5f), 100f);
            _spriteRadius = radius;
            _spriteShadow = shadow;
            _spriteHighlight = highlight;
            return _sprite;
        }
    }
}

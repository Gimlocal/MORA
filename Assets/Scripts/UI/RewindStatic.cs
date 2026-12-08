using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    public sealed class RewindStatic : MonoBehaviour
    {
        private const int Width = 192;
        private const int Height = 108;
        private readonly System.Random _random = new();
        private Texture2D _texture;
        private RawImage _image;
        private Color32[] _pixels;
        private float _startTime;
        private float _duration;

        public static void Play(float duration)
        {
            var overlay = new GameObject("Rewind Static", typeof(Canvas), typeof(RewindStatic));
            Canvas canvas = overlay.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;
            overlay.GetComponent<RewindStatic>().Show(duration);
        }

        private void Show(float duration)
        {
            _image = new GameObject("Static", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            RectTransform rect = _image.rectTransform;
            rect.SetParent(transform, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            _texture = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
            _texture.filterMode = FilterMode.Point;
            _image.texture = _texture;
            _image.raycastTarget = false;
            _pixels = new Color32[Width * Height];
            _duration = duration;
            _startTime = Time.unscaledTime;
            DrawStatic(0f);
        }

        private void Update()
        {
            float progress = (Time.unscaledTime - _startTime) / _duration;
            if (progress >= 1f)
            {
                Destroy(gameObject);
                return;
            }

            DrawStatic(progress);
        }

        private void DrawStatic(float progress)
        {
            int trackingLine = Mathf.RoundToInt(Height * (0.2f + progress * 0.65f));
            int dropoutLine = _random.Next(Height);
            for (int y = 0; y < Height; y++)
            {
                bool tracking = Mathf.Abs(y - trackingLine) < 3;
                bool dropout = Mathf.Abs(y - dropoutLine) < 2;
                int scanline = y % 2;
                for (int x = 0; x < Width; x++)
                {
                    int sample = _random.Next(256);
                    byte shade = (byte)(dropout ? sample / 3 : sample);
                    byte opacity = (byte)(tracking || dropout ? 155 : sample / 5 + scanline * 20);
                    _pixels[y * Width + x] = new Color32(shade, shade, shade, opacity);
                }
            }

            _texture.SetPixels32(_pixels);
            _texture.Apply(false);
            _image.color = new Color(1f, 1f, 1f, 0.62f * (1f - progress));
        }

        private void OnDestroy()
        {
            Destroy(_texture);
        }
    }
}

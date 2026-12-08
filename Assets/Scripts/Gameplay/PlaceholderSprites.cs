using UnityEngine;

namespace ShadowWarrior
{
    /// <summary>Sprite hình vuông 1x1 đơn vị (pivot đáy giữa) tạo lúc chạy, dùng cho thanh máu.</summary>
    public static class PlaceholderSprites
    {
        static Sprite square;

        public static Sprite Square
        {
            get
            {
                if (square == null)
                {
                    Texture2D t = Texture2D.whiteTexture;
                    square = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0f), t.width);
                }
                return square;
            }
        }
    }
}

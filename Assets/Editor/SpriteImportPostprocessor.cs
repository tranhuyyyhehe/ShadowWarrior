using UnityEditor;
using UnityEngine;

namespace ShadowWarrior.EditorTools
{
    /// <summary>Import mọi ảnh trong Assets/Sprites thành Sprite (Single, Bilinear, không mipmap).</summary>
    public class SpriteImportPostprocessor : AssetPostprocessor
    {
        public const float PlayerPpu = 88f;

        // đổi số này để Unity nhập lại toàn bộ ảnh khi quy tắc thay đổi
        public override uint GetVersion() { return 2; }

        static readonly string[] KeepSize = { "Assets/Resources/Portraits/", "Assets/Resources/FxArt/", "Assets/Resources/UI/", "Assets/Resources/Icons/", "Assets/Resources/Backgrounds/" };

        void OnPreprocessTexture()
        {
            // Ảnh vẽ tay nạp bằng Resources.Load<Texture2D> rồi Sprite.Create theo tex.width / height:
            // KHÔNG được kéo về lũy thừa 2 (mặc định ToNearest biến ảnh 415x627 thành 512x512 -> nhân vật bè, hiệu ứng méo tỉ lệ).
            foreach (string k in KeepSize)
                if (assetPath.StartsWith(k))
                {
                    var t = (TextureImporter)assetImporter;
                    t.npotScale = TextureImporterNPOTScale.None;
                    t.mipmapEnabled = false;
                    return;
                }
            if (!assetPath.StartsWith("Assets/Sprites/") && !assetPath.StartsWith("Assets/Resources/WeaponAnim/")) return;
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.filterMode = FilterMode.Bilinear;
            ti.mipmapEnabled = false;
            ti.maxTextureSize = 2048;

            bool placeholder = assetPath.StartsWith("Assets/Sprites/Placeholders/");
            bool player = assetPath.StartsWith("Assets/Resources/WeaponAnim/") || assetPath.StartsWith("Assets/Sprites/Player/") || assetPath.StartsWith("Assets/Sprites/Enemies/");
            // Player: canvas 256px, Idle cao ~176px => 88 PPU cho nhân vật cao ~2 đơn vị.
            ti.spritePixelsPerUnit = placeholder ? 16f : (player ? PlayerPpu : 100f);

            var s = new TextureImporterSettings();
            ti.ReadTextureSettings(s);
            s.spriteAlignment = (int)((placeholder || player) ? SpriteAlignment.BottomCenter : SpriteAlignment.Center);
            if (assetPath.StartsWith("Assets/Resources/WeaponAnim/"))
            {
                s.spriteAlignment = (int)SpriteAlignment.Custom;
                ti.SetTextureSettings(s);
                ti.spritePivot = new Vector2(200f / 560f, 0f);
            }
            else ti.SetTextureSettings(s);
        }
    }
}

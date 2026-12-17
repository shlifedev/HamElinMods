using System;
using UnityEngine;
using UnityEngine.UI;

namespace HamLegacy {
    // A fixed-size copy of the game sprite, including player sprite overrides. Pixel data only.
    internal sealed class Portrait : MonoBehaviour {
        Texture2D texture;
        void OnDestroy() { if (texture) Destroy(texture); }

        internal static string Read(Sprite sprite) {
            if (!sprite || !sprite.texture) return "";
            var tex = sprite.texture;
            var cell = sprite.textureRect;
            var previous = RenderTexture.active;
            var target = RenderTexture.GetTemporary(Life.Size, Life.Size, 0, RenderTextureFormat.ARGB32);
            Texture2D copy = null;
            try {
                Graphics.Blit(tex, target, new Vector2(cell.width / tex.width, cell.height / tex.height), new Vector2(cell.x / tex.width, cell.y / tex.height));
                RenderTexture.active = target;
                copy = new Texture2D(Life.Size, Life.Size, TextureFormat.RGBA32, false);
                copy.ReadPixels(new Rect(0, 0, Life.Size, Life.Size), 0, 0);
                var bytes = new byte[Life.Pixels];
                int i = 0;
                foreach (var pixel in copy.GetPixels32()) {
                    bytes[i++] = pixel.r;
                    bytes[i++] = pixel.g;
                    bytes[i++] = pixel.b;
                    bytes[i++] = pixel.a;
                }
                return Convert.ToBase64String(bytes);
            } finally {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
                if (copy) Destroy(copy);
            }
        }

        internal static void Show(Transform parent, string picture) {
            if (string.IsNullOrEmpty(picture)) return;
            var bytes = Convert.FromBase64String(picture);
            var node = new GameObject("HamLegacyPortrait", typeof(RectTransform));
            node.transform.SetParent(parent, false);
            var rect = (RectTransform)node.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(1, .5f);
            rect.anchoredPosition = new Vector2(-16, 0);
            rect.sizeDelta = new Vector2(26, 26);
            var view = node.AddComponent<Portrait>();
            var texture = view.texture = new Texture2D(Life.Size, Life.Size, TextureFormat.RGBA32, false);
            var pixels = new Color32[Life.Size * Life.Size];
            for (int i = 0, j = 0; i < pixels.Length; i++, j += 4)
                pixels[i] = new Color32(bytes[j], bytes[j + 1], bytes[j + 2], bytes[j + 3]);
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            texture.filterMode = FilterMode.Point;
            var image = node.AddComponent<RawImage>();
            image.texture = texture;
            image.raycastTarget = false;
        }
    }
}

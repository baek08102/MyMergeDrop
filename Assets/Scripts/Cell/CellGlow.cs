using UnityEngine;

namespace MergeDrop
{
    /// <summary>공의 윤곽을 따라 나는 얇은 빛. 같은 모양의 단색 그림을 조금씩 크게 겹쳐 공 뒤에 그린다.</summary>
    public class CellGlow : MonoBehaviour
    {
        // 안쪽은 얇고 또렷하게, 바깥쪽으로 갈수록 옅게. 폭은 월드 단위라 공 크기와 상관없이 같다.
        static readonly float[] Widths = { 0.025f, 0.055f, 0.1f };
        static readonly float[] Alphas = { 1f, 0.3f, 0.1f };
        static readonly Color GlowColor = new Color(1f, 0.86f, 0.45f);

        SpriteRenderer[] layers;

        public static CellGlow Create(Transform visual, Material material)
        {
            var glow = new GameObject("Glow").AddComponent<CellGlow>();
            glow.transform.SetParent(visual, false);

            glow.layers = new SpriteRenderer[Widths.Length];
            for (int i = 0; i < Widths.Length; i++)
            {
                var layer = new GameObject($"Layer{i + 1}").AddComponent<SpriteRenderer>();
                layer.transform.SetParent(glow.transform, false);
                layer.sharedMaterial = material;
                layer.color = new Color(GlowColor.r, GlowColor.g, GlowColor.b, Alphas[i]);
                glow.layers[i] = layer;
            }
            return glow;
        }

        /// <param name="sprite">공의 그림</param>
        /// <param name="diameter">공의 지름</param>
        /// <param name="sortingOrder">공 바로 뒤의 순서</param>
        public void Show(Sprite sprite, float diameter, int sortingOrder)
        {
            for (int i = 0; i < layers.Length; i++)
            {
                float scale = 1f + Widths[i] * 2f / diameter;
                layers[i].transform.localScale = new Vector3(scale, scale, 1f);
                layers[i].sprite = sprite;
                layers[i].sortingOrder = sortingOrder;
            }
            gameObject.SetActive(true);
        }

        public void Hide() => gameObject.SetActive(false);
    }
}

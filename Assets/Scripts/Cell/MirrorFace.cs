using UnityEngine;

namespace MergeDrop
{
    /// <summary>청동거울에 잠깐 비치는 얼굴. 거울이 굴러도 똑바로 서고, 시간이 지나거나 거울이 없어지면 함께 없어진다.</summary>
    public class MirrorFace : MonoBehaviour
    {
        // 거울 테두리 안쪽에 들어오는 크기. 거울의 지름이 1이다.
        const float Size = 0.86f;
        const float Strength = 0.9f;

        // 떠오르고 사라지는 데 쓰는 시간의 비율.
        const float FadePart = 0.3f;

        SpriteRenderer image;
        float showTime;
        float elapsed;

        /// <summary>mirror 그림 위에 seconds초 동안 비춘다.</summary>
        public static MirrorFace Show(SpriteRenderer mirror, Sprite sprite, float seconds)
        {
            var face = new GameObject("MirrorFace").AddComponent<MirrorFace>();
            face.transform.SetParent(mirror.transform, false);
            float scale = Size / sprite.bounds.size.y;
            face.transform.localScale = new Vector3(scale, scale, 1f);

            face.image = face.gameObject.AddComponent<SpriteRenderer>();
            face.image.sprite = sprite;
            face.image.sharedMaterial = mirror.sharedMaterial;
            face.image.sortingOrder = mirror.sortingOrder + 1;
            face.image.color = Color.clear;
            face.showTime = seconds;
            return face;
        }

        // 거울이 움직인 뒤에 맞춘다.
        void LateUpdate()
        {
            elapsed += Time.deltaTime;
            if (elapsed >= showTime)
            {
                Destroy(gameObject);
                return;
            }

            transform.rotation = Quaternion.identity;
            float part = elapsed / showTime;
            float fade = Mathf.Clamp01(Mathf.Min(part, 1f - part) / FadePart);
            image.color = new Color(1f, 1f, 1f, Strength * Mathf.SmoothStep(0f, 1f, fade));
        }
    }
}

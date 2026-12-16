using UnityEngine;

namespace MergeDrop
{
    /// <summary>쓴 무구가 그 자리에서 타서 사라지는 모습. 그림만 있고 부딪히지 않으며, 다 타면 스스로 없어진다.</summary>
    public class BurnEffect : MonoBehaviour
    {
        // 다른 무구(10)와 선택 빛보다 앞.
        const int SortingOrder = 13;

        SpriteRenderer image;
        float burnTime;
        float elapsed;

        /// <summary>source와 똑같은 그림을 같은 자리에 놓고 태운다.</summary>
        public static void Play(SpriteRenderer source, Material material, float seconds)
        {
            var effect = new GameObject("Burn").AddComponent<BurnEffect>();
            effect.transform.SetPositionAndRotation(source.transform.position, source.transform.rotation);
            effect.transform.localScale = source.transform.lossyScale;

            effect.image = effect.gameObject.AddComponent<SpriteRenderer>();
            effect.image.sprite = source.sprite;
            effect.image.color = source.color;
            effect.image.sharedMaterial = material;
            effect.image.sortingOrder = SortingOrder;
            effect.burnTime = seconds;
        }

        void Update()
        {
            elapsed += Time.deltaTime;
            if (elapsed >= burnTime)
            {
                Destroy(gameObject);
                return;
            }

            // 셰이더는 투명도를 "아직 타지 않은 정도"로 읽는다.
            var color = image.color;
            color.a = 1f - elapsed / burnTime;
            image.color = color;
        }
    }
}

using UnityEngine;

namespace MergeDrop
{
    /// <summary>통 바로 뒤에서 두 손으로 벽을 붙잡고 통 안을 들여다보는 귀신. 머리는 무구 뒤에, 손은 벽 앞에 그린다.</summary>
    public class GhostPeek : MonoBehaviour
    {
        // 통 안쪽(-5)보다 앞, 벽(0)보다 뒤. 손은 벽과 바닥보다 앞, 무구(10)보다 뒤.
        const int HeadOrder = -4;
        const int HandOrder = 3;

        // 그림의 가로 크기와 중심 자리. 손가락이 통의 벽 윗부분을 감싸고, 손목이 머리 그림의 팔 끝과 만난다.
        const float HeadWidth = 10.5f;
        const float HandWidth = 4.84f;
        static readonly Vector2 HeadCenter = new Vector2(0f, 2.66f);
        static readonly Vector2 HandCenter = new Vector2(3.2f, 2.64f);

        // 나타난 뒤 통 안으로 천천히 다가든다.
        const float LeanSpeed = 0.06f;

        StreetLamps lamps;
        SpriteRenderer head;
        SpriteRenderer leftHand;
        SpriteRenderer rightHand;
        float shownAt;

        public bool IsShown => head.enabled;

        public void Init(GameConfig config, StreetLamps streetLamps)
        {
            lamps = streetLamps;
            head = Create("Head", config.BehindHead, HeadWidth, HeadCenter, HeadOrder);
            leftHand = Create("LeftHand", config.BehindLeftHand, HandWidth, new Vector2(-HandCenter.x, HandCenter.y), HandOrder);
            rightHand = Create("RightHand", config.BehindRightHand, HandWidth, HandCenter, HandOrder);
            SetShown(false);
        }

        public void SetShown(bool shown)
        {
            head.enabled = leftHand.enabled = rightHand.enabled = shown;
            shownAt = Time.time;
        }

        // 가로등이 Update에서 밝기를 정한 뒤에 받아 쓴다.
        void LateUpdate()
        {
            if (!IsShown)
                return;

            var color = StreetLamps.LightColor;
            color.a = lamps.MaxBrightness;
            head.color = leftHand.color = rightHand.color = color;

            float lean = 1f + (Time.time - shownAt) * LeanSpeed;
            transform.localScale = new Vector3(1f, lean, 1f);
            transform.position = new Vector3(0f, HeadCenter.y * (1f - lean), 0f);
        }

        SpriteRenderer Create(string partName, Sprite sprite, float width, Vector2 center, int sortingOrder)
        {
            var part = new GameObject(partName).AddComponent<SpriteRenderer>();
            part.transform.SetParent(transform, false);
            part.transform.localPosition = center;
            part.sprite = sprite;
            part.sortingOrder = sortingOrder;
            if (sprite != null)
            {
                float scale = width / sprite.bounds.size.x;
                part.transform.localScale = new Vector3(scale, scale, 1f);
            }
            return part;
        }
    }
}

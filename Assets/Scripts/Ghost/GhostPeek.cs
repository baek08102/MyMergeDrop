using UnityEngine;

namespace MergeDrop
{
    /// <summary>
    /// 통 바로 뒤에 숨어 있다가, 한 손씩 통 위로 넘기고 머리를 천천히 들어 올려 쳐다보는 귀신.
    /// 시간은 StrangeEvents가 흘려보낸다.
    /// </summary>
    public class GhostPeek : MonoBehaviour
    {
        // 머리는 통 안쪽(-5)보다 뒤라 통에 가린 부분이 어둡게 비친다. 손은 벽과 바닥보다 앞, 무구(10)보다 뒤.
        const int HeadOrder = -6;
        const int HandOrder = 3;

        // 그림의 가로 크기와, 다 올라왔을 때의 자리. 눈이 통 위로 나오고 코 아래는 통에 가린다.
        const float HeadWidth = 9.9f;
        static readonly Vector2 HeadCenter = new Vector2(0f, 3.5f);
        const float HeadRise = 4.2f;

        // 손은 윗변을 통 위 끝에 건다. 양손이 똑같아 보이지 않게 높이와 기울기를 조금 다르게 한다.
        const float HandWidth = 4.85f;
        static readonly Vector2 LeftHandTop = new Vector2(-2.44f, 3.3f);
        static readonly Vector2 RightHandTop = new Vector2(2.44f, 3.22f);
        const float LeftHandAngle = -5f;
        const float RightHandAngle = 2f;

        // 올라오는 시간을 1로 본 때. 오른손, 왼손, 머리 순서로 나온다.
        public const float SecondHandAt = 0.3f;
        const float HeadAt = 0.45f;
        const float HandPart = 0.12f;

        // 가로등이 이보다 어두우면 흐려지고, 모두 꺼지면 사라진다.
        const float VisibleBrightness = 0.3f;

        StreetLamps lamps;
        SpriteRenderer head;
        SpriteRenderer leftHand;
        SpriteRenderer rightHand;
        float headAlpha;

        public bool IsShown => head.enabled;

        public void Init(GameConfig config, StreetLamps streetLamps)
        {
            lamps = streetLamps;
            head = Create("Head", config.BehindHead, HeadWidth, HeadOrder);
            leftHand = Create("LeftHand", config.BehindLeftHand, HandWidth, HandOrder);
            rightHand = Create("RightHand", config.BehindRightHand, HandWidth, HandOrder);
            Hide();
        }

        public void Hide() => head.enabled = leftHand.enabled = rightHand.enabled = false;

        /// <summary>올라온 만큼 보여 준다.</summary>
        /// <param name="rise">0이면 막 손을 걸기 시작했고, 1이면 눈이 통 위로 다 나왔다</param>
        public void Show(float rise)
        {
            head.enabled = leftHand.enabled = rightHand.enabled = true;

            Hang(rightHand, RightHandTop, RightHandAngle, rise / HandPart);
            Hang(leftHand, LeftHandTop, LeftHandAngle, (rise - SecondHandAt) / HandPart);

            float lifted = Mathf.SmoothStep(0f, 1f, (rise - HeadAt) / (1f - HeadAt));
            head.transform.localPosition = HeadCenter + Vector2.down * (HeadRise * (1f - lifted));
            headAlpha = Mathf.Clamp01(lifted * 3f);
        }

        // 손가락이 통 뒤에서 넘어오듯, 윗변은 그대로 두고 아래로 늘어뜨린다.
        static void Hang(SpriteRenderer hand, Vector2 top, float angle, float part)
        {
            float length = Mathf.SmoothStep(0f, 1f, part);
            var scale = hand.transform.localScale;
            scale.y = scale.x * length;

            float halfHeight = hand.sprite != null ? hand.sprite.bounds.extents.y * scale.y : 0f;
            var rotation = Quaternion.Euler(0f, 0f, angle);
            hand.transform.localScale = scale;
            hand.transform.SetLocalPositionAndRotation((Vector3)top + rotation * Vector3.down * halfHeight, rotation);
        }

        // 가로등이 Update에서 밝기를 정한 뒤에 받아 쓴다.
        void LateUpdate()
        {
            if (!IsShown)
                return;

            float brightness = lamps.MaxBrightness;
            var color = StreetLamps.LightColor * Mathf.Lerp(0.5f, 1f, brightness);
            color.a = Mathf.SmoothStep(0f, 1f, brightness / VisibleBrightness);
            leftHand.color = rightHand.color = color;

            color.a *= headAlpha;
            head.color = color;
        }

        SpriteRenderer Create(string partName, Sprite sprite, float width, int sortingOrder)
        {
            var part = new GameObject(partName).AddComponent<SpriteRenderer>();
            part.transform.SetParent(transform, false);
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

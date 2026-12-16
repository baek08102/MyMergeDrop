using UnityEngine;

namespace MergeDrop
{
    /// <summary>귀신이 가까워지면 화면 전체에 찍히는 손자국과 금. 화면이 유리인 것처럼 보이는 그림일 뿐, 조각을 건드리지 않는다.</summary>
    public class GlassMarks : MonoBehaviour
    {
        // 무구(10)와 타는 무구(13)보다 앞, 붉은 빛(50)보다 뒤.
        const int SortingOrder = 15;

        const float FadeTime = 0.25f;

        // 남은 거리가 이 값 이하가 될 때마다 한 단계씩 늘어난다. 앞의 셋은 손자국, 뒤의 둘은 금이다.
        static readonly float[] ShowAt = { 0.5f, 0.4f, 0.3f, 0.2f, 0.1f };
        const int FirstCrackStage = 3;

        readonly struct Hand
        {
            public readonly int Stage;
            public readonly Vector2 Position;
            public readonly float Height;
            public readonly float Angle;
            public readonly bool IsRight;

            /// <param name="stage">몇 번째 단계에 찍히는지 (0부터)</param>
            /// <param name="x">화면 왼쪽 끝이 -1, 오른쪽 끝이 1</param>
            /// <param name="y">화면 아래 끝이 -1, 위 끝이 1</param>
            /// <param name="height">화면 높이에 대한 비율</param>
            public Hand(int stage, float x, float y, float height, float angle, bool isRight)
            {
                Stage = stage;
                Position = new Vector2(x, y);
                Height = height;
                Angle = angle;
                IsRight = isRight;
            }
        }

        // 무구를 고르는 데 방해되지 않게 통 위에는 하나만 작게 둔다.
        static readonly Hand[] Hands =
        {
            new Hand(0, -0.60f, 0.10f, 0.44f, 14f, false),
            new Hand(0, 0.52f, -0.40f, 0.36f, -20f, true),
            new Hand(1, 0.74f, 0.42f, 0.48f, -12f, true),
            new Hand(1, -0.36f, -0.58f, 0.34f, 9f, false),
            new Hand(2, -0.86f, -0.52f, 0.42f, 24f, false),
            new Hand(2, 0.30f, 0.52f, 0.36f, -7f, true),
            new Hand(2, -0.06f, -0.28f, 0.26f, 5f, false),
        };

        // 귀신이 멀리 있을 때 갑자기 찍히는 자리. 통을 가리지 않는다.
        static readonly Hand[] SurpriseHands =
        {
            new Hand(0, -0.58f, 0.22f, 0.62f, 10f, false),
            new Hand(0, 0.62f, 0.18f, 0.62f, -12f, true),
        };

        Camera cam;
        SpriteRenderer surprise;
        float surpriseTime;
        float surpriseLeft;

        SpriteRenderer[] marks = System.Array.Empty<SpriteRenderer>();
        int[] stages = System.Array.Empty<int>();
        float distance = 1f;

        public void Init(GameConfig config, Camera camera)
        {
            cam = camera;
            if (cam == null)
                return;

            surprise = CreateMark("SurpriseHand", config.HandPrint);

            int crackCount = Mathf.Min(config.GlassCracks.Length, ShowAt.Length - FirstCrackStage);
            marks = new SpriteRenderer[Hands.Length + crackCount];
            stages = new int[marks.Length];

            for (int i = 0; i < Hands.Length; i++)
            {
                marks[i] = CreateMark($"Hand{i + 1}", config.HandPrint);
                stages[i] = Hands[i].Stage;
                if (config.HandPrint != null)
                    Place(marks[i], Hands[i], cam);
            }

            for (int i = 0; i < crackCount; i++)
            {
                var crack = CreateMark($"Crack{i + 1}", config.GlassCracks[i]);
                marks[Hands.Length + i] = crack;
                stages[Hands.Length + i] = FirstCrackStage + i;
                if (crack.sprite != null)
                    CameraView.Stretch(crack, cam);
            }
        }

        static void Place(SpriteRenderer mark, Hand hand, Camera cam)
        {
            float halfHeight = cam.orthographicSize;
            float scale = hand.Height * halfHeight * 2f / mark.sprite.bounds.size.y;
            Vector2 center = cam.transform.position;
            var offset = new Vector2(hand.Position.x * halfHeight * cam.aspect, hand.Position.y * halfHeight);

            mark.flipX = hand.IsRight;
            mark.transform.localScale = new Vector3(scale, scale, 1f);
            mark.transform.SetPositionAndRotation(center + offset, Quaternion.Euler(0f, 0f, hand.Angle));
        }

        SpriteRenderer CreateMark(string markName, Sprite sprite)
        {
            var mark = new GameObject(markName).AddComponent<SpriteRenderer>();
            mark.transform.SetParent(transform, false);
            mark.sprite = sprite;
            mark.sortingOrder = SortingOrder;
            mark.color = Color.clear;
            return mark;
        }

        /// <summary>남은 거리(1이면 가장 멀고 0이면 도착)에 맞춰 보여 준다. 멀어지면 다시 사라진다.</summary>
        public void SetDistance(float ghostDistance) => distance = ghostDistance;

        /// <summary>지금 거리에서 나와야 하는 단계 수.</summary>
        public int VisibleStages
        {
            get
            {
                int count = 0;
                while (count < ShowAt.Length && distance <= ShowAt[count])
                    count++;
                return count;
            }
        }

        /// <summary>거리와 상관없이 손자국 하나를 갑자기 찍고, seconds초 동안 흐려지게 한다.</summary>
        public void Surprise(float seconds)
        {
            if (surprise == null || surprise.sprite == null)
                return;

            Place(surprise, SurpriseHands[Random.Range(0, SurpriseHands.Length)], cam);
            surpriseTime = surpriseLeft = seconds;
        }

        /// <summary>갑자기 찍은 손자국을 바로 지운다.</summary>
        public void ClearSurprise() => surpriseLeft = 0f;

        // 처음 절반은 또렷하게 남아 있다가 흐려진다.
        void FadeSurprise()
        {
            if (surprise == null)
                return;

            surpriseLeft -= Time.deltaTime;
            float alpha = surpriseLeft > 0f ? Mathf.Clamp01(surpriseLeft / surpriseTime * 2f) : 0f;
            surprise.color = new Color(1f, 1f, 1f, alpha);
        }

        void Update()
        {
            FadeSurprise();

            int visible = VisibleStages;
            for (int i = 0; i < marks.Length; i++)
            {
                float target = stages[i] < visible ? 1f : 0f;
                float alpha = Mathf.MoveTowards(marks[i].color.a, target, Time.deltaTime / FadeTime);
                marks[i].color = new Color(1f, 1f, 1f, alpha);
            }
        }
    }
}

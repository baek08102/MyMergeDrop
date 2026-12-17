using System.Collections;
using UnityEngine;

namespace MergeDrop
{
    /// <summary>
    /// 등 뒤의 소리 신호와 깜놀을 모두 맡는다. 스스로 시간을 재고, 앞을 보는지 뒤를 보는지에 따라 알아서 일으킨다.
    /// 이상 현상 하나가 코루틴 하나이고, 한 번에 하나만 나온다.
    /// </summary>
    public class Hauntings : MonoBehaviour
    {
        // 통 안쪽(-5)보다 뒤. 통에 가린 부분은 어둡게 비친다.
        const int FaceOrder = -6;

        // 어둠은 붉은 빛(51)까지 덮는다.
        const int DarkOrder = 55;

        // 얼굴 그림의 높이와 눈의 자리. 그림은 거꾸로 매달린 얼굴이라 뒤집어 세운다.
        const float FaceHeight = 17f;
        static readonly Vector2 FaceCenter = new Vector2(0f, 4f);

        // 얼굴이 나오기 직전, 불이 깜빡 켜졌다 꺼지는 시간(초)과 그때 남는 어둠.
        const float BlinkDark = 0.3f;
        const float BlinkTime = 0.06f;

        // 얼굴이 사라진 뒤 다시 깜깜한 시간(초).
        const float AfterDarkTime = 0.25f;

        GameConfig config;
        HeadTurn turn;
        Ghost ghost;
        CameraShake shake;
        GameSound sound;
        SpriteRenderer face;
        SpriteRenderer dark;
        bool isBusy;

        /// <summary>귀신과 경계선 시간을 멈춰야 하는 동안인지. 길이 비었을 때부터 얼굴이 사라질 때까지다.</summary>
        public bool IsHolding { get; private set; }

        /// <summary>트렁크에서 일이 벌어지고 있어, 다시 돌아보거나 떨어뜨릴 수 없는 동안인지.</summary>
        public bool IsInTrunk { get; private set; }

        public void Init(GameConfig gameConfig, HeadTurn headTurn, Ghost target, StageManager stage, CameraShake cameraShake, GameSound gameSound)
        {
            config = gameConfig;
            turn = headTurn;
            ghost = target;
            shake = cameraShake;
            sound = gameSound;

            // 도는 동안 넓게 찍어도 트렁크 쪽이 모두 가려지게 크게 덮는다.
            dark = new GameObject("TrunkDark").AddComponent<SpriteRenderer>();
            dark.transform.SetParent(transform, false);
            dark.transform.localScale = new Vector3(stage.RoadX, stage.ViewHeight * 2f, 1f);
            dark.sprite = ShapeFactory.Square;
            dark.sortingOrder = DarkOrder;
            Darken(0f);

            face = new GameObject("TrunkFace").AddComponent<SpriteRenderer>();
            face.transform.SetParent(transform, false);
            face.sprite = config.CaughtOpen;
            face.sortingOrder = FaceOrder;
            face.enabled = false;
            if (face.sprite != null)
            {
                float scale = FaceHeight / face.sprite.bounds.size.y;
                face.transform.localScale = new Vector3(scale, scale, 1f);
                face.transform.SetPositionAndRotation(FaceCenter, Quaternion.Euler(0f, 0f, 180f));
            }
        }

        /// <summary>퍼즐이 시작될 때 부른다. 그 뒤로는 알아서 일으킨다.</summary>
        public void Begin()
        {
            Stop();
            StartCoroutine(Signals());
            StartCoroutine(TrunkFaceAfter(Random.Range(config.TrunkFaceMinWait, config.TrunkFaceMaxWait)));
        }

        /// <summary>모두 멈추고 치운다.</summary>
        public void Stop()
        {
            StopAllCoroutines();
            Clear();
        }

        /// <summary>기다리지 않고 트렁크 안의 얼굴을 시작한다. 다음에 돌아볼 때 이어진다.</summary>
        public void StartTrunkFace()
        {
            Stop();
            StartCoroutine(Signals());
            StartCoroutine(TrunkFaceAfter(0f));
        }

        void Clear()
        {
            isBusy = IsHolding = IsInTrunk = false;
            face.enabled = false;
            ghost.IsHidden = false;
            sound.IsHushed = false;
            Darken(0f);
        }

        // 트렁크 쪽만 어둡게 덮는다. 1이면 아무것도 안 보인다.
        void Darken(float amount)
        {
            dark.enabled = amount > 0f;
            dark.color = new Color(0f, 0f, 0f, amount);
        }

        // 트렁크를 보는 동안 등 뒤에서 숨소리가 나거나 어깨를 툭툭 친다. 아직 아무 규칙도 없다.
        IEnumerator Signals()
        {
            while (true)
            {
                yield return new WaitForSeconds(Random.Range(config.SignalMinWait, config.SignalMaxWait));
                yield return new WaitUntil(IsFree);
                if (Random.value < 0.5f)
                    sound.BreatheBehind();
                else
                    sound.TapShoulder();
            }
        }

        bool IsFree() => !isBusy && turn.IsFront;

        // 등 뒤에서 숨소리가 났는데 돌아보면 아무도 없다. 차가 내려앉는 소리에 돌아오면 트렁크 안에 얼굴이 있다.
        IEnumerator TrunkFaceAfter(float wait)
        {
            yield return new WaitForSeconds(wait);
            yield return new WaitUntil(IsFree);

            isBusy = true;
            sound.BreatheBehind();
            ghost.IsHidden = true;
            yield return WatchEmptyRoad();

            sound.Scare(config.CreakSound);
            IsInTrunk = true;
            Darken(1f);
            // 소리를 듣고 스스로 돌아올 때까지 기다린다.
            yield return new WaitUntil(() => turn.IsFront);
            yield return new WaitForSeconds(config.TrunkDarkTime);

            Darken(BlinkDark);
            yield return new WaitForSeconds(BlinkTime);
            Darken(1f);
            yield return new WaitForSeconds(BlinkTime);

            face.enabled = true;
            Darken(0f);
            sound.Scare(config.ScreamSound);
            shake.Jolt();
            yield return new WaitForSeconds(config.TrunkFaceTime);

            face.enabled = false;
            Darken(1f);
            sound.CutScare();
            yield return new WaitForSeconds(AfterDarkTime);
            Clear();
        }

        // 빈 길을 충분히 볼 때까지 기다린다. 그 전에 돌아서면 다음에 돌아볼 때 다시 시작한다.
        IEnumerator WatchEmptyRoad()
        {
            float watched = 0f;
            while (watched < config.EmptyRoadTime)
            {
                yield return null;
                watched = turn.IsBack ? watched + Time.deltaTime : 0f;
                IsHolding = sound.IsHushed = turn.IsBack;
            }
        }
    }
}

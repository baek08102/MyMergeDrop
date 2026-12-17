using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace MergeDrop
{
    /// <summary>
    /// 등 뒤의 소리 신호와 귀신 장면을 모두 맡는다. 스스로 시간을 재고, 앞을 보는지 뒤를 보는지에 따라 알아서 일으킨다.
    /// 처음 얼마 동안은 먼 형체만 보이고, 그 뒤 룸미러, 그다음 촛불·트렁크·돌아보자마자 코앞 가운데 고른 장면이 간격을 두고 나온다.
    /// 장면 하나가 코루틴 하나이고, 한 번에 하나만 나온다.
    /// </summary>
    public class Hauntings : MonoBehaviour
    {
        enum Scare { CandleFace, TrunkFace, TurnFace }

        // 룸미러는 트렁크 그림(-20)과 길가(-19)보다 앞, 통 안쪽(-5)보다 뒤.
        const int MirrorOrder = -15;

        // 촛불에 드러나는 얼굴은 길의 귀신(-10)보다 앞, 초(-4)보다 뒤.
        const int CandleFaceOrder = -6;
        // 트렁크와 길 앞에 나오는 얼굴은 통, 무구, 라이터, 붉은 빛(51)보다 앞이고, 어둠(55)보다 뒤.
        const int FrontFaceOrder = 52;

        // 어둠은 붉은 빛(51)과 얼굴까지 덮는다.
        const int DarkOrder = 55;

        // 트렁크 안의 얼굴. 화면 높이가 1이고 가운데가 0이다. 눈이 화면 위쪽 3분의 1에 온다.
        const float TrunkFaceHeight = 0.9f;
        const float TrunkFaceY = 0.02f;

        // 트렁크 안의 얼굴이 나오기 전, 평소 트렁크를 보여 주는 시간과 다시 꺼지는 시간(초).
        const float TrunkGlimpseTime = 0.1f;
        const float TrunkBlackTime = 0.15f;

        // 얼굴이 사라진 뒤 다시 깜깜한 시간(초).
        const float AfterDarkTime = 0.25f;

        // 촛불에 드러나는 얼굴. 길 화면의 높이가 1이고 가운데가 0이다. 초의 오른쪽 뒤에 서고, 아래에서 촛불 빛을 받는다.
        static readonly Vector2 CandleFacePlace = new Vector2(0.2f, 0.04f);
        const float CandleFaceHeight = 0.86f;
        static readonly Color CandleFaceColor = new Color(1f, 0.82f, 0.62f);
        const float CandleFaceTime = 0.5f;
        const float FlinchTime = 0.1f;

        // 돌아보자마자 코앞의 얼굴. 길 화면 한가운데에 화면 높이만큼 크게.
        const float TurnFaceHeight = 1f;
        const float TurnFaceTime = 0.4f;
        const float TurnBlackTime = 0.2f;

        // 룸미러의 자리와 크기. 트렁크 화면의 높이가 1이고 가운데가 0이다. 떨어뜨릴 무구와 겹치지 않게 왼쪽 위에 둔다.
        static readonly Vector2 MirrorPlace = new Vector2(-0.585f, 0.4f);
        static readonly Vector2 MirrorSize = new Vector2(0.264f, 0.09f);
        const float MirrorFrame = 0.008f;
        static readonly Color MirrorFrameColor = new Color(0.11f, 0.12f, 0.12f);
        static readonly Color MirrorGlassColor = new Color(0.2f, 0.24f, 0.23f);

        // 룸미러에 비치는 눈가. 얼굴 그림에서 두 눈을 아우르는 폭과 눈 높이의 자리(위가 0, 아래가 1).
        const float EyeSpan = 0.66f;
        const float EyeLine = 0.37f;

        // 길의 소리 신호는 트렁크 쪽보다 드물게 난다.
        const float RoadSignalSlowness = 1.5f;

        // 길의 신호가 바람일 확률과, 발자국이 나오는 가장 가까운 귀신 거리.
        const float GustChance = 0.35f;
        const float SplashMinDistance = 0.4f;

        // 룸미러의 귀신이 올라오고, 한쪽 눈으로 멈추고, 옆으로 빼고, 가라앉는 시간(초).
        const float MirrorRiseTime = 1.1f;
        const float MirrorOneEyeTime = 0.35f;
        const float MirrorSlideTime = 0.45f;
        const float MirrorSinkTime = 0.7f;

        GameConfig config;
        HeadTurn turn;
        Ghost ghost;
        Candle candle;
        StageManager stage;
        GameSound sound;
        SpriteRenderer trunkDark;
        SpriteRenderer roadDark;
        SpriteRenderer trunkFace;
        SpriteRenderer roadFace;
        SpriteRenderer mirrorFrame;
        SpriteRenderer mirrorGlass;
        SpriteRenderer mirrorEyes;
        RoadSplashes splashes;
        bool gusted;
        Vector2 mirrorEyesHome;
        Vector2 mirrorSize;
        bool isBusy;
        bool turnedBack;
        int seenLitCount;

        /// <summary>귀신과 경계선 시간을 멈춰야 하는 동안인지.</summary>
        public bool IsHolding { get; private set; }

        /// <summary>트렁크에서 일이 벌어지고 있어, 다시 돌아보거나 떨어뜨릴 수 없는 동안인지.</summary>
        public bool IsInTrunk { get; private set; }

        /// <summary>길에서 일이 벌어지고 있어, Space를 떼도 뒤를 본 채로 두어야 하는 동안인지.</summary>
        public bool HoldsBack { get; private set; }

        public void Init(GameConfig gameConfig, HeadTurn headTurn, Ghost target, Candle roadCandle, StageManager stageManager,
            GameSound gameSound)
        {
            config = gameConfig;
            turn = headTurn;
            ghost = target;
            candle = roadCandle;
            stage = stageManager;
            sound = gameSound;

            float viewHeight = stage.ViewHeight;

            // 도는 동안 넓게 찍어도 트렁크 쪽이 모두 가려지게 크게 덮는다.
            trunkDark = CreatePart("TrunkDark", ShapeFactory.Square, DarkOrder);
            trunkDark.transform.localScale = new Vector3(stage.RoadX, viewHeight * 2f, 1f);
            trunkDark.color = Color.black;
            trunkDark.enabled = false;

            roadDark = CreatePart("RoadDark", ShapeFactory.Square, DarkOrder);
            roadDark.transform.position = new Vector3(stage.RoadX, 0f, 0f);
            roadDark.transform.localScale = new Vector3(stage.RoadX, viewHeight * 2f, 1f);
            roadDark.color = Color.black;
            roadDark.enabled = false;

            trunkFace = CreatePart("TrunkFace", config.GhostFaceFrown, FrontFaceOrder);
            Fit(trunkFace, new Vector2(0f, TrunkFaceY) * viewHeight, TrunkFaceHeight * viewHeight);
            trunkFace.enabled = false;

            roadFace = CreatePart("RoadFace", null, FrontFaceOrder);
            roadFace.enabled = false;

            BuildMirror(viewHeight);

            splashes = new GameObject("RoadSplashes").AddComponent<RoadSplashes>();
            splashes.transform.SetParent(transform, false);
            splashes.Init(config, stage, sound);
            turn.TurnStarted += OnTurnStarted;
        }

        /// <summary>퍼즐이 시작될 때 부른다. 그 뒤로는 알아서 일으킨다.</summary>
        public void Begin()
        {
            Stop();
            gusted = false;
            StartCoroutine(Signals());
            StartCoroutine(Director());
            StartCoroutine(RoadSignals());
        }

        /// <summary>모두 멈추고 치운다.</summary>
        public void Stop()
        {
            StopAllCoroutines();
            Clear();
        }

        /// <summary>기다리지 않고 트렁크 안의 얼굴을 시작한다. 다음에 돌아볼 때 이어진다.</summary>
        public void StartTrunkFace() => StartScene(TrunkFace());

        /// <summary>기다리지 않고 촛불에 드러나는 얼굴을 준비한다. 다음에 초에 불을 붙일 때 나온다.</summary>
        public void StartCandleFace() => StartScene(CandleFace());

        /// <summary>기다리지 않고 돌아보자마자 코앞을 준비한다. 다음에 돌아볼 때 나온다.</summary>
        public void StartTurnFace() => StartScene(TurnFace());

        /// <summary>기다리지 않고 룸미러를 시작한다.</summary>
        public void StartMirror() => StartScene(Mirror());

        void StartScene(IEnumerator scene)
        {
            Stop();
            StartCoroutine(Signals());
            StartCoroutine(scene);
        }

        void Clear()
        {
            isBusy = IsHolding = IsInTrunk = HoldsBack = false;
            trunkFace.enabled = roadFace.enabled = false;
            mirrorEyes.enabled = false;
            splashes.Hide();
            trunkDark.enabled = roadDark.enabled = false;
            ghost.IsHidden = false;
            sound.IsHushed = false;
        }

        // 트렁크 쪽만 어둡게 덮는다.
        void DarkenTrunk(bool isDark) => trunkDark.enabled = isDark;

        // 룸미러는 트렁크 그림과 함께 어두워진다.
        void LateUpdate()
        {
            if (stage.Trunk == null)
                return;

            Color light = stage.Trunk.color;
            mirrorFrame.color = Multiply(MirrorFrameColor, light);
            mirrorGlass.color = Multiply(MirrorGlassColor, light);
            var eyes = Multiply(Color.white, light);
            eyes.a = mirrorEyes.color.a;
            mirrorEyes.color = eyes;
        }

        static Color Multiply(Color color, Color light) =>
            new Color(color.r * Mathf.Min(1f, light.r), color.g * Mathf.Min(1f, light.g), color.b * Mathf.Min(1f, light.b), color.a);

        void OnTurnStarted(bool isBack)
        {
            if (isBack)
                turnedBack = true;
        }

        bool IsFree() => !isBusy && turn.IsFront;

        // 처음 얼마 동안은 조용하다가 룸미러, 그 뒤로 고른 장면들이 간격을 두고 나온다.
        IEnumerator Director()
        {
            float start = Time.time;

            float mirrorAt = start + Random.Range(config.QuietTime, Mathf.Max(config.QuietTime, config.ScareStartTime));
            yield return new WaitUntil(() => Time.time >= mirrorAt);
            yield return Mirror();

            float next = start + config.ScareStartTime + Random.Range(0f, config.ScareRandomDelay);
            foreach (var scare in PickScares())
            {
                yield return new WaitUntil(() => Time.time >= next);
                yield return Run(scare);
                next = Time.time + config.ScareGap + Random.Range(0f, config.ScareRandomDelay);
            }
        }

        // 세 장면 가운데 한 판에 나올 만큼을 겹치지 않게 고른다.
        List<Scare> PickScares()
        {
            var all = new List<Scare> { Scare.CandleFace, Scare.TrunkFace, Scare.TurnFace };
            for (int i = all.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (all[i], all[j]) = (all[j], all[i]);
            }
            return all.GetRange(0, Mathf.Clamp(config.ScareCount, 0, all.Count));
        }

        IEnumerator Run(Scare scare)
        {
            switch (scare)
            {
                case Scare.CandleFace: return CandleFace();
                case Scare.TrunkFace: return TrunkFace();
                default: return TurnFace();
            }
        }

        // 트렁크를 보는 동안 등 뒤에서 속삭임, 숨소리, 어깨 두드림 중 하나가 난다.
        IEnumerator Signals()
        {
            while (true)
            {
                yield return new WaitForSeconds(Random.Range(config.SignalMinWait, config.SignalMaxWait));
                yield return new WaitUntil(IsFree);
                if (Random.value < 0.25f && sound.TryWhisperBehind())
                    continue;

                if (Random.value < 0.5f)
                    sound.BreatheBehind();
                else
                    sound.TapShoulder();
            }
        }

        // 길을 보는 동안 가끔 빈 길에 발자국 물 튐이 다가오고, 한 판에 한 번은 바람에 촛불이 찢겨 꺼진다.
        IEnumerator RoadSignals()
        {
            while (true)
            {
                yield return new WaitForSeconds(Random.Range(config.SignalMinWait, config.SignalMaxWait) * RoadSignalSlowness);
                yield return new WaitUntil(() => !isBusy && turn.IsBack);
                if (!gusted && candle.IsLit && Random.value < GustChance)
                    yield return Gust();
                else if (ghost.Distance > SplashMinDistance)
                    yield return Footsteps();
            }
        }

        IEnumerator Footsteps()
        {
            isBusy = true;
            yield return splashes.Play();
            isBusy = false;
        }

        // 왼쪽 귀 가까이 숨을 훅 부는 소리가 나고 촛불이 오른쪽으로 찢겨 꺼진다.
        IEnumerator Gust()
        {
            gusted = true;
            sound.BreatheBehind();
            candle.Gust();
            yield return null;
        }

        /// <summary>기다리지 않고 빈 길에 발자국 물 튐을 보여 준다. 길을 볼 때 보인다.</summary>
        public void StartFootsteps() => StartScene(Footsteps());

        /// <summary>기다리지 않고 바람에 촛불을 끈다.</summary>
        public void StartGust() => StartScene(Gust());

        // 트렁크 왼쪽 위의 빈 거울에 뒷좌석에서 몸을 세운 귀신이 비친다.
        // 이마가 아래에서 올라와 한쪽 눈이 보이고, 고개를 옆으로 빼 두 눈이 들어온 뒤 아래로 가라앉는다. 돌아보면 바로 사라진다.
        IEnumerator Mirror()
        {
            yield return new WaitUntil(IsFree);
            isBusy = true;
            mirrorEyes.enabled = true;
            SetEyes(1f);
            sound.Scare(config.MirrorStingSound);

            // 눈이 거울 아래 밖에 있고, 한쪽 눈만 거울 폭 안에 들어오는 자리에서 시작한다.
            Vector2 below = new Vector2(0f, -mirrorSize.y * 1.6f);
            Vector2 aside = new Vector2(mirrorSize.x * 0.32f, 0f);
            float stay = Random.Range(config.MirrorMinTime, config.MirrorMaxTime);

            yield return MoveEyes(below + aside, aside, MirrorRiseTime);
            yield return MoveEyes(aside, aside, MirrorOneEyeTime);
            yield return MoveEyes(aside, Vector2.zero, MirrorSlideTime);
            yield return MoveEyes(Vector2.zero, Vector2.zero, stay);
            yield return MoveEyes(Vector2.zero, below, MirrorSinkTime);

            mirrorEyes.enabled = false;
            SetEyes(0f);
            mirrorEyes.transform.position = mirrorEyesHome;
            isBusy = false;
        }

        // 눈가를 from에서 to로 seconds 동안 옮긴다. 거울 가운데에서 떨어진 정도로 준다. 돌아보면 그만둔다.
        IEnumerator MoveEyes(Vector2 from, Vector2 to, float seconds)
        {
            for (float t = 0f; t < seconds && turn.IsFront; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / seconds);
                mirrorEyes.transform.position = mirrorEyesHome + Vector2.Lerp(from, to, k);
                yield return null;
            }
            mirrorEyes.transform.position = mirrorEyesHome + to;
        }

        void SetEyes(float alpha)
        {
            var color = mirrorEyes.color;
            color.a = alpha;
            mirrorEyes.color = color;
        }

        // 꺼진 초에 다시 불을 붙인 순간, 초의 오른쪽 뒤에 얼굴이 드러난다. 숨소리가 나고, 불꽃이 움찔한 뒤 다시 밝아지면 길이 비어 있다.
        IEnumerator CandleFace()
        {
            yield return new WaitUntil(IsFree);
            seenLitCount = candle.LitCount;
            yield return new WaitUntil(() => candle.LitCount > seenLitCount && turn.IsBack && !isBusy);

            isBusy = HoldsBack = IsHolding = true;
            ghost.IsHidden = true;

            roadFace.sprite = config.GhostFaceFrown;
            roadFace.sortingOrder = CandleFaceOrder;
            roadFace.color = CandleFaceColor;
            Fit(roadFace, new Vector2(stage.RoadX, 0f) + CandleFacePlace * stage.ViewHeight, CandleFaceHeight * stage.ViewHeight);
            roadFace.enabled = true;
            sound.BreatheBehind();
            yield return new WaitForSeconds(CandleFaceTime);

            candle.Flinch(FlinchTime);
            roadFace.enabled = false;
            yield return new WaitForSeconds(FlinchTime);

            HoldsBack = IsHolding = false;
            yield return LeaveRoadEmpty();
        }

        // 홱 돌아보는 움직임이 멈추는 순간, 웃는 얼굴이 이미 코앞에 있다. 쿵 소리 뒤 잠깐 깜깜했다가 빈 길이 보인다.
        IEnumerator TurnFace()
        {
            yield return new WaitUntil(IsFree);
            turnedBack = false;
            yield return new WaitUntil(() => turnedBack && !isBusy);

            isBusy = true;
            ghost.IsHidden = true;
            yield return new WaitUntil(() => turn.IsBack || turn.IsFront);
            if (turn.IsFront)
            {
                // 다 돌아보기 전에 그만두면 다음에 다시 노린다.
                isBusy = false;
                ghost.IsHidden = false;
                yield return TurnFace();
                yield break;
            }

            HoldsBack = IsHolding = true;
            roadFace.sprite = config.GhostFaceGrin;
            roadFace.sortingOrder = FrontFaceOrder;
            roadFace.color = Color.white;
            Fit(roadFace, new Vector2(stage.RoadX, 0f), TurnFaceHeight * stage.ViewHeight);
            roadFace.enabled = true;
            sound.Scare(config.ImpactSound);
            yield return new WaitForSeconds(TurnFaceTime);

            roadFace.enabled = false;
            roadDark.enabled = true;
            sound.CutScare();
            yield return new WaitForSeconds(TurnBlackTime);

            roadDark.enabled = false;
            HoldsBack = IsHolding = false;
            yield return LeaveRoadEmpty();
        }

        // 다시 트렁크를 볼 때까지 길에는 아무도 없다.
        IEnumerator LeaveRoadEmpty()
        {
            yield return new WaitUntil(() => !turn.IsBack);
            ghost.IsHidden = false;
            isBusy = false;
        }

        // 등 뒤에서 숨소리가 났는데 돌아보면 아무도 없다. 차가 내려앉는 소리에 돌아오면,
        // 깜깜하고 조용한 트렁크가 잠깐 평소대로 보였다가 다시 꺼지고, 통과 무구 앞에 얼굴이 있다.
        IEnumerator TrunkFace()
        {
            yield return new WaitUntil(IsFree);

            isBusy = true;
            sound.BreatheBehind();
            ghost.IsHidden = true;
            yield return WatchEmptyRoad();

            sound.Scare(config.CarSettleSound.Clip != null ? config.CarSettleSound : config.CreakSound);
            IsInTrunk = true;
            DarkenTrunk(true);
            // 소리를 듣고 스스로 돌아올 때까지 기다린다.
            yield return new WaitUntil(() => turn.IsFront);

            sound.IsHushed = true;
            yield return new WaitForSeconds(config.TrunkDarkTime);

            DarkenTrunk(false);
            yield return new WaitForSeconds(TrunkGlimpseTime);

            DarkenTrunk(true);
            yield return new WaitForSeconds(TrunkBlackTime);

            trunkFace.enabled = true;
            DarkenTrunk(false);
            sound.Scare(config.ScreamSound);
            yield return new WaitForSeconds(config.TrunkFaceTime);

            trunkFace.enabled = false;
            DarkenTrunk(true);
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

        // 테두리, 유리, 유리 안에서만 보이는 눈가.
        void BuildMirror(float viewHeight)
        {
            Vector2 center = MirrorPlace * viewHeight;
            Vector2 size = MirrorSize * viewHeight;
            mirrorSize = size;

            mirrorFrame = CreatePart("MirrorFrame", ShapeFactory.Square, MirrorOrder);
            mirrorFrame.transform.position = center;
            mirrorFrame.transform.localScale = (Vector3)(size + Vector2.one * (MirrorFrame * 2f * viewHeight)) + Vector3.forward;

            mirrorGlass = CreatePart("MirrorGlass", ShapeFactory.Square, MirrorOrder + 1);
            mirrorGlass.transform.position = center;
            mirrorGlass.transform.localScale = (Vector3)size + Vector3.forward;

            var mask = new GameObject("MirrorMask").AddComponent<SpriteMask>();
            mask.transform.SetParent(transform, false);
            mask.transform.position = center;
            mask.transform.localScale = (Vector3)size + Vector3.forward;
            mask.sprite = ShapeFactory.Square;

            mirrorEyes = CreatePart("MirrorEyes", config.GhostFaceGrin, MirrorOrder + 2);
            mirrorEyes.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
            // 거울에 비친 모습이라 좌우를 뒤집는다.
            mirrorEyes.flipX = true;
            mirrorEyes.color = new Color(1f, 1f, 1f, 0f);
            mirrorEyes.enabled = false;
            if (mirrorEyes.sprite == null)
                return;

            // 두 눈이 거울 폭에 맞고, 눈 높이가 거울 가운데에 오게 한다.
            Vector2 bounds = mirrorEyes.sprite.bounds.size;
            float faceWidth = size.x * 0.95f / EyeSpan;
            float scale = faceWidth / bounds.x;
            float faceHeight = bounds.y * scale;
            mirrorEyes.transform.localScale = new Vector3(scale, scale, 1f);
            mirrorEyes.transform.position = center - new Vector2(0f, (0.5f - EyeLine) * faceHeight);
            mirrorEyesHome = mirrorEyes.transform.position;
        }

        SpriteRenderer CreatePart(string partName, Sprite sprite, int sortingOrder)
        {
            var part = new GameObject(partName).AddComponent<SpriteRenderer>();
            part.transform.SetParent(transform, false);
            part.sprite = sprite;
            part.sortingOrder = sortingOrder;
            return part;
        }

        // 그림의 비율을 지키며 높이를 맞추고 한가운데를 center에 둔다.
        static void Fit(SpriteRenderer part, Vector2 center, float height)
        {
            part.transform.position = center;
            if (part.sprite == null)
                return;

            float scale = height / part.sprite.bounds.size.y;
            part.transform.localScale = new Vector3(scale, scale, 1f);
        }
    }
}

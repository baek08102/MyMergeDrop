using System;
using UnityEngine;

namespace MergeDrop
{
    /// <summary>
    /// 테스트하며 조정하는 값과 단계별 데이터를 모은 설정 에셋. 단계는 1부터 시작한다.
    /// 플레이 중 인스펙터에서 바꾸면 이미 나온 공에도 바로 반영된다.
    /// </summary>
    [CreateAssetMenu(fileName = "GameConfig", menuName = "Merge Drop/Game Config")]
    public class GameConfig : ScriptableObject
    {
        /// <summary>소리 파일 하나와 그 크기. 파일이 비어 있으면 소리가 나지 않는다.</summary>
        [Serializable]
        public class Sound
        {
            [SerializeField] AudioClip clip;
            [SerializeField, Range(0f, 1f)] float volume;

            public Sound(float volume) => this.volume = volume;

            public AudioClip Clip => clip;
            public float Volume => volume;
        }

        /// <summary>주문 글자 하나와 그 글자를 그린 그림.</summary>
        [Serializable]
        public class SpellLetter
        {
            public string letter;
            public Texture2D image;
        }

        [Serializable]
        public class Level
        {
            public string name;
            [Min(0.01f)] public float radius = 0.5f;
            public Color color = UnityEngine.Color.white;

            [Tooltip("지름 1 크기의 그림. 비워 두면 색 원으로 그린다.")]
            public Sprite sprite;

            [Tooltip("켜면 원 대신 그림의 윤곽대로 부딪힌다")]
            public bool outlineCollider;

            [Tooltip("무구를 쓰면 귀신이 물러나는 정도. 1이면 처음 자리까지. 0이면 쓸 수 없는 단계")]
            [Range(0f, 1f)] public float ghostPush;
        }

        [Header("단계 (위에서부터 1단계)")]
        [SerializeField] Level[] levels = Array.Empty<Level>();

        [Tooltip("드로퍼가 랜덤으로 내놓는 최고 단계")]
        [SerializeField, Min(1)] int maxDropLevel = 5;

        [Header("드롭")]
        [SerializeField, Min(0f)] float dropCooldown = 0.5f;

        [Header("게임오버")]
        [SerializeField] float lineY = 2.6f;

        [Tooltip("경계선 위에 이만큼(초) 머물면 게임오버")]
        [SerializeField, Min(0.01f)] float overLimit = 2f;

        [Tooltip("새 공은 이 시간(초) 동안 게임오버 판정에서 뺀다")]
        [SerializeField, Min(0f)] float spawnGrace = 1f;

        [Tooltip("게임오버 뒤 이 시간(초) 동안은 클릭해도 재시작하지 않는다")]
        [SerializeField, Min(0f)] float restartDelay = 0.5f;

        [Header("배경")]
        [Tooltip("화면 전체에 까는 그림. 비워 두면 단색")]
        [SerializeField] Sprite background;

        [Tooltip("가로등 한 쌍씩의 불빛. 먼 것부터. 배경 그림과 크기가 같아야 한다")]
        [SerializeField] Sprite[] lampGlows = Array.Empty<Sprite>();

        [Tooltip("불빛을 배경에 더해 그리는 머티리얼")]
        [SerializeField] Material lampGlowMaterial;

        [Header("돌아보기")]
        [Tooltip("앞쪽의 트렁크 그림")]
        [SerializeField] Sprite trunkBackground;

        [Tooltip("트렁크와 도로 사이에 스쳐 가는 길가 그림")]
        [SerializeField] Sprite roadsideBackground;

        [SerializeField] Shader headTurnShader;

        [SerializeField] HeadTurn.Style headTurnStyle = new HeadTurn.Style
        {
            name = "홱 돌아보기", turnTime = 0.22f, streak = 1.5f, blur = 1f, tilt = 1.8f, settle = 2.4f,
        };

        [Header("촛불")]
        [Tooltip("초 그림. 심지까지 들어 있다")]
        [SerializeField] Sprite candleSprite;

        [SerializeField] Sprite candleFlameSprite;

        [Tooltip("꺼진 심지에서 오르는 연기. 아래 끝이 심지 자리")]
        [SerializeField] Sprite candleSmokeSprite;

        [Tooltip("발자국처럼 물이 튀는 그림")]
        [SerializeField] Sprite waterSplashSprite;

        [Tooltip("물 튐 뒤에 퍼지는 납작한 물결")]
        [SerializeField] Sprite waterRippleSprite;

        [SerializeField] Sprite lighterSprite;

        [SerializeField] Sprite lighterFlameSprite;

        [Tooltip("꺼진 초나 약해진 초에 라이터를 대고 있어야 다시 환하게 붙는 시간(초)")]
        [SerializeField, Min(0.1f)] float candleRelightTime = 1f;

        [Tooltip("처음 붙인 불이 꺼질 때까지의 시간(초). 이 동안은 귀신이 움직이지 않는다")]
        [SerializeField, Min(1f)] float candleFirstTime = 15f;

        [Tooltip("그다음부터 불이 꺼질 때까지의 시간(초)")]
        [SerializeField, Min(1f)] float candleStartTime = 22f;

        [Tooltip("오래 버텼을 때 불이 꺼질 때까지의 시간(초)")]
        [SerializeField, Min(1f)] float candleEndTime = 12f;

        [Tooltip("불이 켜져 있던 시간이 모두 이만큼(초) 되면 가장 빨리 꺼진다")]
        [SerializeField, Min(1f)] float candleHasteTime = 180f;

        [Tooltip("촛불이 환할 때 무구와 통이 받는 빛의 세기")]
        [SerializeField, Range(0f, 5f)] float candleLightStrength = 2.6f;

        [Tooltip("촛불을 받는 면과 그늘진 면의 차이. 1이면 약하고, 클수록 차이가 크다")]
        [SerializeField, Range(1f, 8f)] float candleContrast = 3f;

        [Tooltip("촛불이 꺼졌을 때 무구에 남는 밝기. 1이면 그림 원래 밝기")]
        [SerializeField, Range(0f, 1f)] float candleDarkBrightness = 0.3f;

        [Header("통과 가로등 빛")]
        [Tooltip("무구와 통이 가로등 빛을 받게 그리는 머티리얼. 비워 두면 늘 같은 밝기")]
        [SerializeField] Material lampLitMaterial;

        [Tooltip("통의 왼쪽 벽, 오른쪽 벽, 바닥 그림. 비워 두면 단색")]
        [SerializeField] Sprite boxLeft;
        [SerializeField] Sprite boxRight;
        [SerializeField] Sprite boxFloor;

        [Tooltip("가로등이 모두 켜졌을 때 무구와 통이 받는 빛의 세기")]
        [SerializeField, Range(0f, 5f)] float lampLightStrength = 4f;

        [Tooltip("빛을 받는 면과 그늘진 면의 차이. 1이면 약하고, 클수록 밝은 곳은 더 밝고 어두운 곳은 더 어둡다")]
        [SerializeField, Range(1f, 8f)] float lampContrast = 6f;

        [Tooltip("빛이 오는 방향을 플레이어 쪽으로 당기는 거리. 작을수록 위와 옆에서 비스듬히 비춘다")]
        [SerializeField, Range(1f, 30f)] float lampFrontPull = 5f;

        [Tooltip("가로등이 모두 꺼졌을 때 남는 밝기. 1이면 그림 원래 밝기")]
        [SerializeField, Range(0f, 1f)] float lampMinBrightness = 0.4f;

        [Tooltip("불이 모두 꺼진 직후, 가장 가까운 가로등이 되살아나는 간격(초)")]
        [SerializeField, Min(0.7f)] float lampReviveFirst = 8f;

        [Tooltip("귀신이 도착하기 직전의 되살아나는 간격(초). 그 사이는 거리에 따라 점점 빨라진다")]
        [SerializeField, Min(0.7f)] float lampReviveLast = 1.5f;

        [Header("향")]
        [Tooltip("타들어 가는 향. 남은 길이가 귀신의 남은 거리다. 비워 두면 향이 나오지 않는다")]
        [SerializeField] Sprite incenseStick;

        [Tooltip("향을 꽂은 향로")]
        [SerializeField] Sprite incenseBurner;

        [Tooltip("가로등이 모두 꺼지는 자리와 거의 다 온 자리에 묶는 붉은 실")]
        [SerializeField] Sprite incenseThread;

        [Tooltip("불씨와 연기에 쓰는 번진 빛. 검은 바탕이어야 한다")]
        [SerializeField] Sprite incenseGlow;

        [Header("귀신")]
        [Tooltip("걷는 그림. 앞 절반이 한 걸음, 뒤 절반이 반대 발 한 걸음. 높이 1 크기에 기준점은 발끝")]
        [SerializeField] Sprite[] ghostWalkFrames = Array.Empty<Sprite>();

        [Tooltip("멀리 서 있는 뒷모습 전신. 높이 1 크기에 기준점은 발끝")]
        [SerializeField] Sprite ghostBodyBack;

        [Tooltip("중간 거리에서 이쪽을 보는 정면 전신. 높이 1 크기에 기준점은 발끝")]
        [SerializeField] Sprite ghostBodyFront;

        [Tooltip("얼굴 A. 깊게 처진 다문 입. 코앞, 촛불, 트렁크, 게임오버 시작에 쓴다")]
        [SerializeField] Sprite ghostFaceFrown;

        [Tooltip("얼굴 B. 비뚤어진 웃는 얼굴. 돌아보자마자 코앞과 룸미러에 쓴다")]
        [SerializeField] Sprite ghostFaceGrin;

        [Tooltip("얼굴 C. 입과 턱이 길게 늘어진 얼굴. 게임오버에 달려들 때 쓴다")]
        [SerializeField] Sprite ghostFaceJaw;

        [Tooltip("남은 거리가 이보다 가까우면 뒷모습 대신 정면 전신으로 서 있다")]
        [SerializeField, Range(0f, 1f)] float ghostFrontDistance = 0.55f;

        [Tooltip("남은 거리가 이보다 가까우면 전신 대신 코앞의 얼굴이 보인다")]
        [SerializeField, Range(0f, 1f)] float ghostFaceDistance = 0.2f;

        [Tooltip("촛불이 꺼졌을 때 귀신이 가장 먼 곳에서 도착할 때까지 걸리는 시간(초). 도착하면 게임오버")]
        [SerializeField, Min(1f)] float ghostArriveTime = 25f;

        [Tooltip("촛불이 이보다 어두우면 귀신이 절반 빠르기로 다가온다")]
        [SerializeField, Range(0f, 1f)] float ghostWeakLight = 0.3f;

        [Tooltip("촛불이 밝을 때 귀신을 쳐다보고 있으면, 바로 앞에서 처음 자리까지 밀려나는 시간(초)")]
        [SerializeField, Min(1f)] float ghostPushTime = 60f;

        [Tooltip("밀려나는 귀신이 한 걸음씩 뒷걸음질하는 간격(초)")]
        [SerializeField, Min(0.1f)] float ghostPushStep = 0.5f;

        [Tooltip("퍼즐 중 처음 꺼진 촛불을 다시 붙일 때, 귀신이 이보다 멀면 이 거리까지 당겨 둔다")]
        [SerializeField, Range(0f, 1f)] float ghostFirstPullDistance = 0.55f;

        [Tooltip("그때 Space를 떼도 뒤를 본 채로 두는 시간(초)")]
        [SerializeField, Min(0f)] float ghostFirstHoldTime = 1.5f;

        [Tooltip("그동안 귀신이 밀려나는 빠르기 배수")]
        [SerializeField, Min(1f)] float ghostFirstPushBoost = 2f;

        [Tooltip("직접 밀어낸 거리가 합쳐서 이보다 적은데 귀신이 가까이 오면 혼잣말이 나온다")]
        [SerializeField, Range(0f, 1f)] float mutterPushedLimit = 0.1f;

        [Tooltip("혼잣말이 나오는 귀신의 남은 거리")]
        [SerializeField, Range(0f, 1f)] float mutterDistance = 0.4f;

        [Tooltip("혼잣말 글씨가 보이는 시간(초). 마지막 1초 동안 흐려진다")]
        [SerializeField, Min(0.5f)] float mutterShowTime = 3f;

        [Header("여의주 마지막 장면")]
        [Tooltip("여의주가 완성된 뒤 퇴마 주문을 다 채워야 하는 제한 시간(초). 넘기면 귀신이 덮친다")]
        [SerializeField, Min(1f)] float riteTime = 5f;

        [Tooltip("퇴마 주문. 여의주를 한 번 클릭할 때마다 한 글자씩 뜬다. 클릭 횟수가 더 많으면 처음부터 되풀이한다")]
        [SerializeField] string riteSpell = "急急如律令";

        [Tooltip("주문을 다 채우는 데 필요한 클릭 횟수")]
        [SerializeField, Min(1)] int riteClicks = 10;

        [Tooltip("주문 글자를 그린 그림. 기본 폰트에는 한자 모양이 없어 그림으로 그린다. 그림이 없는 글자는 폰트로 쓴다")]
        [SerializeField] SpellLetter[] spellLetters = Array.Empty<SpellLetter>();

        [Header("촛불을 방해하는 일")]
        [Tooltip("두 번째부터 촛불을 붙일 때, 라이터 불씨만 튀고 붙지 않을 확률. 두 번 연달아 안 붙지는 않는다")]
        [SerializeField, Range(0f, 1f)] float candleFizzleChance = 0.4f;

        [Tooltip("바람이 불어 촛불이 꺼지는 가장 짧은 간격(초). 퍼즐 중 두 번째 촛불부터, 어디를 보고 있든 분다")]
        [SerializeField, Min(1f)] float gustMinWait = 30f;

        [Tooltip("바람이 불어 촛불이 꺼지는 가장 긴 간격(초)")]
        [SerializeField, Min(1f)] float gustMaxWait = 60f;

        [Header("등 뒤의 신호와 이상 현상")]
        [Tooltip("숨소리나 어깨를 치는 소리가 나는 가장 짧은 간격(초)")]
        [SerializeField, Min(1f)] float signalMinWait = 25f;

        [Tooltip("숨소리나 어깨를 치는 소리가 나는 가장 긴 간격(초)")]
        [SerializeField, Min(1f)] float signalMaxWait = 45f;

        [Tooltip("이 시간(초)까지는 먼 형체만 보이고 귀신 장면이 나오지 않는다. 그 뒤 룸미러가 나온다")]
        [SerializeField, Min(0f)] float quietTime = 60f;

        [Tooltip("이 시간(초)부터 촛불, 트렁크, 돌아보자마자 코앞 가운데 한 판에 고른 장면이 나온다")]
        [SerializeField, Min(0f)] float scareStartTime = 90f;

        [Tooltip("촛불, 트렁크, 돌아보자마자 코앞 가운데 한 판에 나오는 수")]
        [SerializeField, Range(0, 3)] int scareCount = 3;

        [Tooltip("귀신 장면 사이의 가장 짧은 간격(초)")]
        [SerializeField, Min(0f)] float scareGap = 60f;

        [Tooltip("장면이 나올 차례가 된 뒤 더 기다리는 가장 긴 시간(초). 0부터 이 사이에서 무작위로 고른다")]
        [SerializeField, Min(0f)] float scareRandomDelay = 20f;

        [Tooltip("룸미러에 눈가가 비친 채 있는 가장 짧은 시간(초)")]
        [SerializeField, Min(0.1f)] float mirrorMinTime = 2f;

        [Tooltip("룸미러에 눈가가 비친 채 있는 가장 긴 시간(초)")]
        [SerializeField, Min(0.1f)] float mirrorMaxTime = 3f;

        [Tooltip("텅 빈 길을 보고 나서 차가 내려앉는 소리가 날 때까지의 시간(초)")]
        [SerializeField, Min(0f)] float emptyRoadTime = 0.8f;

        [Tooltip("트렁크로 돌아온 뒤 얼굴이 나올 때까지 깜깜한 시간(초)")]
        [SerializeField, Min(0f)] float trunkDarkTime = 0.4f;

        [Tooltip("얼굴이 쳐다보는 시간(초)")]
        [SerializeField, Min(0.1f)] float trunkFaceTime = 0.7f;

        [Tooltip("귀신이 한 걸음 걷는 데 걸리는 시간(초). 길수록 느리고 무겁게 걷는다. 도착 시간은 바뀌지 않는다")]
        [SerializeField, Min(0.1f)] float ghostStepTime = 1.1f;

        [Header("숨죽이기")]
        [Tooltip("시작하고 나서 귀신이 처음 귀를 기울일 때까지의 시간(초)")]
        [SerializeField, Min(0f)] float listenFirstWait = 25f;

        [Tooltip("귀를 기울인 뒤 다시 기울일 때까지의 가장 짧은 시간(초)")]
        [SerializeField, Min(0f)] float listenMinWait = 20f;

        [Tooltip("귀를 기울인 뒤 다시 기울일 때까지의 가장 긴 시간(초)")]
        [SerializeField, Min(0f)] float listenMaxWait = 35f;

        [Tooltip("귀를 기울이는 가장 짧은 시간(초)")]
        [SerializeField, Min(0.1f)] float listenMinTime = 2.5f;

        [Tooltip("귀를 기울이는 가장 긴 시간(초)")]
        [SerializeField, Min(0.1f)] float listenMaxTime = 4f;

        [Tooltip("글씨가 뜬 직후, 떨어뜨려도 봐주는 시간(초)")]
        [SerializeField, Min(0f)] float listenGrace = 0.6f;

        [Tooltip("들켰을 때 귀신이 달려드는 거리. 처음 자리까지가 1")]
        [SerializeField, Range(0f, 0.19f)] float caughtRush = 0.15f;

        [Tooltip("들켰을 때 화면이 흔들리는 세기. 세로 1080 화면의 픽셀 수")]
        [SerializeField, Range(0f, 60f)] float caughtShake = 24f;

        [Header("들켰을 때 장면")]
        [Tooltip("거꾸로 매달린 얼굴. 입을 다문 그림")]
        [SerializeField] Sprite caughtClosed;

        [Tooltip("거꾸로 매달린 얼굴. 입을 벌린 그림. 위 그림과 크기와 얼굴 자리가 같아야 한다")]
        [SerializeField] Sprite caughtOpen;

        [Tooltip("떨어뜨린 뒤 아무 일도 없는 가장 짧은 시간(초)")]
        [SerializeField, Min(0f)] float caughtMinSilence = 0.1f;

        [Tooltip("떨어뜨린 뒤 아무 일도 없는 가장 긴 시간(초)")]
        [SerializeField, Min(0f)] float caughtMaxSilence = 0.35f;

        [Tooltip("얼굴이 떨어져 눈앞에 멈춰 있는 시간(초)")]
        [SerializeField, Min(0.08f)] float caughtDropTime = 0.2f;

        [Tooltip("입을 벌리고 화면을 덮친 시간(초)")]
        [SerializeField, Min(0.1f)] float caughtScreamTime = 0.5f;

        [Tooltip("그 뒤 깜깜한 시간(초). 이때 귀신이 가까이 온다")]
        [SerializeField, Min(0f)] float caughtDarkTime = 0.35f;

        [Header("게임오버 장면")]
        [Tooltip("화면 전체를 덮으며 차례로 재생하는 그림. 비워 두면 장면 없이 문구만 나온다")]
        [SerializeField] Sprite[] jumpScareFrames = Array.Empty<Sprite>();

        [Tooltip("1초에 넘기는 그림 수")]
        [SerializeField, Min(1f)] float jumpScareFps = 24f;

        [Header("무구 사용")]
        [Tooltip("쓸 수 있는 무구의 윤곽 빛을 그리는 머티리얼")]
        [SerializeField] Material glowMaterial;

        [Tooltip("쓴 무구가 타는 모습을 그리는 머티리얼")]
        [SerializeField] Material burnMaterial;

        [Tooltip("쓴 무구가 다 타서 사라질 때까지 걸리는 시간(초)")]
        [SerializeField, Min(0.05f)] float burnTime = 0.5f;

        [Tooltip("무구를 쓴 뒤 화면이 번쩍일 때까지의 시간(초). 번쩍이는 순간 귀신이 물러난다")]
        [SerializeField, Min(0f)] float flashDelay = 0.35f;

        [Tooltip("번쩍인 빛이 가라앉는 시간(초)")]
        [SerializeField, Min(0.05f)] float flashFadeTime = 0.3f;

        [Tooltip("가장 밝을 때의 세기. 1이면 화면이 완전히 하얘진다")]
        [SerializeField, Range(0f, 1f)] float flashStrength = 0.8f;

        [Header("귀신이 가까울 때")]
        [Tooltip("화면에 찍히는 손자국")]
        [SerializeField] Sprite handPrint;

        [Tooltip("화면 전체에 가는 금. 차례로 겹쳐진다. 화면 크기로 늘려서 쓴다")]
        [SerializeField] Sprite[] glassCracks = Array.Empty<Sprite>();

        [Tooltip("중간 거리에서 카메라가 떨리는 최대 세기. 세로 1080 화면의 픽셀 수")]
        [SerializeField, Range(0f, 30f)] float middleShake = 3f;

        [Tooltip("코앞에서 카메라가 떨리는 최대 세기. 세로 1080 화면의 픽셀 수")]
        [SerializeField, Range(0f, 30f)] float closeShake = 8f;

        [Tooltip("코앞에서 화면 가장자리에 도는 붉은 빛의 최대 세기")]
        [SerializeField, Range(0f, 1f)] float dangerRedStrength = 0.4f;

        [Tooltip("코앞에서 화면이 어두워지는 최대 정도. 0.35면 밝기가 35% 줄어든다")]
        [SerializeField, Range(0f, 1f)] float dangerDimAmount = 0.35f;

        [Header("눈 깜빡임")]
        [Tooltip("화면 전체를 덮으며 차례로 재생하는 그림. 비워 두면 깜빡이지 않는다")]
        [SerializeField] Sprite[] blinkFrames = Array.Empty<Sprite>();

        [Tooltip("한 번 깜빡이는 시간(초)")]
        [SerializeField, Min(0.1f)] float blinkTime = 1f;

        [Tooltip("한 번 깜빡인 뒤 반드시 쉬는 시간(초)")]
        [SerializeField, Min(0f)] float blinkCooldown = 10f;

        [Tooltip("쉬고 나서 0초부터 이 시간(초) 사이에 무작위로 다시 깜빡인다")]
        [SerializeField, Min(0f)] float blinkRandomDelay = 10f;

        [Header("눈속임")]
        [Tooltip("눈을 깜빡일 때 귀신이 사라져 있을 확률")]
        [SerializeField, Range(0f, 1f)] float trickChance = 0.3f;

        [Tooltip("속인 뒤 다시 깜빡여 제자리로 돌아올 때까지의 가장 짧은 시간(초)")]
        [SerializeField, Min(0.1f)] float trickMinTime = 2.5f;

        [Tooltip("속인 뒤 다시 깜빡여 제자리로 돌아올 때까지의 가장 긴 시간(초)")]
        [SerializeField, Min(0.1f)] float trickMaxTime = 4f;

        [Header("이상 현상")]
        [Tooltip("한 판에 나오는 가장 많은 횟수")]
        [SerializeField, Range(0, 3)] int strangeMaxCount = 2;

        [Tooltip("시작하고 첫 번째가 나올 때까지의 가장 짧은 시간(초)")]
        [SerializeField, Min(0f)] float strangeFirstMin = 40f;

        [Tooltip("시작하고 첫 번째가 나올 때까지의 가장 긴 시간(초)")]
        [SerializeField, Min(0f)] float strangeFirstMax = 70f;

        [Tooltip("그다음이 나올 때까지의 가장 짧은 시간(초)")]
        [SerializeField, Min(0f)] float strangeNextMin = 50f;

        [Tooltip("그다음이 나올 때까지의 가장 긴 시간(초)")]
        [SerializeField, Min(0f)] float strangeNextMax = 90f;

        [Tooltip("청동거울에 비치는 얼굴")]
        [SerializeField] Sprite mirrorFace;

        [Tooltip("얼굴이 비치는 무구의 단계")]
        [SerializeField, Min(1)] int mirrorLevel = 7;

        [Tooltip("첫 번째 이상 현상이 아무 일 없는 정전이 아니라 바로 뒤일 확률")]
        [SerializeField, Range(0f, 1f)] float behindChance = 0.75f;

        [Tooltip("정전 때 가로등이 한 쌍씩 꺼지는 간격(초)")]
        [SerializeField, Min(0.05f)] float blackoutStepTime = 0.5f;

        [Tooltip("모두 꺼진 뒤 깜깜한 가장 짧은 시간(초)")]
        [SerializeField, Min(0.1f)] float blackoutMinTime = 0.5f;

        [Tooltip("모두 꺼진 뒤 깜깜한 가장 긴 시간(초)")]
        [SerializeField, Min(0.1f)] float blackoutMaxTime = 1f;

        [Tooltip("바로 뒤에서 손을 걸고 머리를 다 들어 올릴 때까지의 시간(초)")]
        [SerializeField, Min(0.1f)] float behindRiseTime = 1.8f;

        [Tooltip("다 올라온 뒤 가만히 쳐다보는 시간(초)")]
        [SerializeField, Min(0.1f)] float behindTime = 1f;

        [Tooltip("통 바로 뒤에서 올라오는 귀신의 머리")]
        [SerializeField] Sprite behindHead;

        [Tooltip("통 위로 넘어온 왼쪽과 오른쪽 손가락")]
        [SerializeField] Sprite behindLeftHand;
        [SerializeField] Sprite behindRightHand;

        [Header("소리")]
        [Tooltip("계속 깔리는 빗소리와 바람. 앞뒤가 이어져야 한다")]
        [SerializeField] Sound rainSound = new Sound(1f);

        [SerializeField] Sound darkDroneSound = new Sound(0.28f);

        [SerializeField] Sound ghostWhisperSound = new Sound(0.65f);

        [Tooltip("조각을 떨어뜨릴 때")]
        [SerializeField] Sound dropSound = new Sound(1f);

        [Tooltip("합쳐질 때. 단계가 오를수록 낮고 길게 튼다")]
        [SerializeField] Sound mergeSound = new Sound(1f);

        [Tooltip("쓴 무구가 탈 때")]
        [SerializeField] Sound burnSound = new Sound(1f);

        [Tooltip("화면이 번쩍이며 귀신이 물러날 때")]
        [SerializeField] Sound gongSound = new Sound(1f);

        [Tooltip("경계선을 넘은 동안 되풀이되는 경고")]
        [SerializeField] Sound creakSound = new Sound(1f);

        [Tooltip("귀신의 발소리. 코앞일 때의 크기이고, 멀수록 작아진다")]
        [SerializeField] Sound footstepSound = new Sound(1f);

        [Tooltip("중간 거리부터 나는 숨소리")]
        [SerializeField] Sound breathSound = new Sound(1f);

        [Tooltip("코앞에서 유리를 두드리는 소리")]
        [SerializeField] Sound glassKnockSound = new Sound(1f);

        [Tooltip("가로등이 꺼질 때. 가장 가까운 가로등의 크기이고, 멀수록 작아진다")]
        [SerializeField] Sound lampOutSound = new Sound(1f);

        [Tooltip("들켰을 때와 바로 뒤에서 얼굴이 나타날 때. 트렁크 얼굴과 돌아보자마자 코앞은 제 칸이 비었을 때만")]
        [SerializeField] Sound impactSound = new Sound(1f);

        [Tooltip("들켰을 때의 비명")]
        [SerializeField] Sound screamSound = new Sound(1f);

        [Tooltip("바로 뒤에서 손이 통에 걸릴 때")]
        [SerializeField] Sound scratchSound = new Sound(1f);

        [Tooltip("여의주를 만들었을 때")]
        [SerializeField] Sound clearSound = new Sound(1f);

        [Tooltip("게임오버 장면. 입을 벌린 얼굴이 달려드는 순간에 난다")]
        [SerializeField] Sound gameOverSound = new Sound(1f);

        [Tooltip("트렁크를 보는 동안 깔리는 빗소리. 돌아보면 길의 빗소리로 바뀐다. 앞뒤가 이어져야 한다")]
        [SerializeField] Sound trunkRainSound = new Sound(1f);

        [Tooltip("돌아보기 시작할 때와 트렁크로 돌아오기 시작할 때")]
        [SerializeField] Sound headTurnSound = new Sound(0.7f);

        [Tooltip("라이터가 켜지는 순간")]
        [SerializeField] Sound lighterIgniteSound = new Sound(1f);

        [Tooltip("라이터를 켜고 있는 동안 되풀이된다. 앞뒤가 이어져야 한다")]
        [SerializeField] Sound lighterLoopSound = new Sound(0.6f);

        [Tooltip("꺼져 있던 심지에 불이 붙는 순간")]
        [SerializeField] Sound candleLightSound = new Sound(1f);

        [Tooltip("촛불이 완전히 꺼지는 순간")]
        [SerializeField] Sound candleOutSound = new Sound(1f);

        [Tooltip("촛불이 약할 때 가끔 심지가 튀는 소리")]
        [SerializeField] Sound candleSputterSound = new Sound(0.7f);

        [Tooltip("등 뒤에서 어깨를 툭툭 치는 소리")]
        [SerializeField] Sound shoulderTapSound = new Sound(1f);

        [Tooltip("트렁크 안의 얼굴 직전, 차가 무게에 눌려 내려앉는 소리")]
        [SerializeField] Sound carSettleSound = new Sound(1f);

        [Tooltip("룸미러에 귀신의 눈가가 비치는 순간")]
        [SerializeField] Sound mirrorStingSound = new Sound(1f);

        [Tooltip("트렁크 안의 얼굴이 거꾸로 내려올 때 목이 꺾이는 소리. 비워 두면 소리 없이 내려온다")]
        [SerializeField] Sound trunkFaceCrackSound = new Sound(1f);

        [Tooltip("트렁크 안의 얼굴이 홱 올라갈 때 철판을 치는 소리. 비워 두면 Impact Sound")]
        [SerializeField] Sound trunkFaceSlamSound = new Sound(1f);

        [Tooltip("돌아보자마자 코앞에 얼굴이 붙는 소리. 비워 두면 Impact Sound")]
        [SerializeField] Sound turnFaceSound = new Sound(1f);

        [Header("글자")]
        [Tooltip("게임의 모든 글자에 쓰는 폰트. 비워 두면 유니티 기본 폰트")]
        [SerializeField] Font font;

        [Tooltip("화면 글자(TextMeshPro)에 쓰는 폰트 에셋. 쓰는 글자를 그때그때 채우는 동적 에셋이다")]
        [SerializeField] TMPro.TMP_FontAsset textFont;

        [Header("물리")]
        [SerializeField, Min(0f)] float friction = 0.3f;
        [SerializeField, Range(0f, 1f)] float bounciness = 0.05f;

        static readonly Level EmptyLevel = new Level();

        public int MaxLevel => levels.Length;
        public int MaxDropLevel => Mathf.Clamp(maxDropLevel, 1, Mathf.Max(1, MaxLevel));
        public float DropCooldown => dropCooldown;
        public float LineY => lineY;
        public float OverLimit => overLimit;
        public float SpawnGrace => spawnGrace;
        public float RestartDelay => restartDelay;
        public Sprite Background => background;
        public Sprite[] LampGlows => lampGlows;
        public Material LampGlowMaterial => lampGlowMaterial;
        public Sprite TrunkBackground => trunkBackground;
        public Sprite RoadsideBackground => roadsideBackground;
        public Shader HeadTurnShader => headTurnShader;
        public HeadTurn.Style HeadTurnStyle => headTurnStyle;
        public Sprite CandleSprite => candleSprite;
        public Sprite CandleFlameSprite => candleFlameSprite;
        public Sprite CandleSmokeSprite => candleSmokeSprite;
        public Sprite WaterSplashSprite => waterSplashSprite;
        public Sprite WaterRippleSprite => waterRippleSprite;
        public Sprite LighterSprite => lighterSprite;
        public Sprite LighterFlameSprite => lighterFlameSprite;
        public float CandleRelightTime => candleRelightTime;
        public float CandleFirstTime => candleFirstTime;
        public float CandleStartTime => candleStartTime;
        public float CandleEndTime => candleEndTime;
        public float CandleHasteTime => candleHasteTime;
        public float CandleLightStrength => candleLightStrength;
        public float CandleContrast => candleContrast;
        public float CandleDarkBrightness => candleDarkBrightness;
        public Material LampLitMaterial => lampLitMaterial;
        public Sprite BoxLeft => boxLeft;
        public Sprite BoxRight => boxRight;
        public Sprite BoxFloor => boxFloor;
        public float LampLightStrength => lampLightStrength;
        public float LampContrast => lampContrast;
        public float LampFrontPull => lampFrontPull;
        public float LampMinBrightness => lampMinBrightness;
        public float LampReviveFirst => lampReviveFirst;
        public float LampReviveLast => lampReviveLast;
        public Sprite IncenseStick => incenseStick;
        public Sprite IncenseBurner => incenseBurner;
        public Sprite IncenseThread => incenseThread;
        public Sprite IncenseGlow => incenseGlow;
        public Sprite[] GhostWalkFrames => ghostWalkFrames;
        public Sprite GhostBodyBack => ghostBodyBack;
        public Sprite GhostBodyFront => ghostBodyFront;
        public Sprite GhostFaceFrown => ghostFaceFrown;
        public Sprite GhostFaceGrin => ghostFaceGrin;
        public Sprite GhostFaceJaw => ghostFaceJaw;
        public float GhostFrontDistance => ghostFrontDistance;
        public float GhostFaceDistance => ghostFaceDistance;
        public float GhostArriveTime => ghostArriveTime;
        public float GhostWeakLight => ghostWeakLight;
        public float GhostPushTime => ghostPushTime;
        public float RiteTime => riteTime;
        public string RiteSpell => riteSpell;
        public int RiteClicks => riteClicks;

        /// <summary>letter 글자의 그림. 없으면 null</summary>
        public Texture2D SpellImage(char letter)
        {
            foreach (var entry in spellLetters)
                if (entry != null && entry.image != null && !string.IsNullOrEmpty(entry.letter) && entry.letter[0] == letter)
                    return entry.image;
            return null;
        }
        public float CandleFizzleChance => candleFizzleChance;
        public float GustMinWait => gustMinWait;
        public float GustMaxWait => gustMaxWait;
        public float GhostPushStep => ghostPushStep;
        public float GhostFirstPullDistance => ghostFirstPullDistance;
        public float GhostFirstHoldTime => ghostFirstHoldTime;
        public float GhostFirstPushBoost => ghostFirstPushBoost;
        public float MutterPushedLimit => mutterPushedLimit;
        public float MutterDistance => mutterDistance;
        public float MutterShowTime => mutterShowTime;
        public float SignalMinWait => signalMinWait;
        public float SignalMaxWait => signalMaxWait;
        public float QuietTime => quietTime;
        public float ScareStartTime => scareStartTime;
        public int ScareCount => scareCount;
        public float ScareGap => scareGap;
        public float ScareRandomDelay => scareRandomDelay;
        public float MirrorMinTime => mirrorMinTime;
        public float MirrorMaxTime => mirrorMaxTime;
        public float EmptyRoadTime => emptyRoadTime;
        public float TrunkDarkTime => trunkDarkTime;
        public float TrunkFaceTime => trunkFaceTime;
        public float GhostStepTime => ghostStepTime;
        public float ListenFirstWait => listenFirstWait;
        public float ListenMinWait => listenMinWait;
        public float ListenMaxWait => listenMaxWait;
        public float ListenMinTime => listenMinTime;
        public float ListenMaxTime => listenMaxTime;
        public float ListenGrace => listenGrace;
        public float CaughtRush => caughtRush;
        public float CaughtShake => caughtShake;
        public Sprite CaughtClosed => caughtClosed;
        public Sprite CaughtOpen => caughtOpen;
        public float CaughtMinSilence => caughtMinSilence;
        public float CaughtMaxSilence => caughtMaxSilence;
        public float CaughtDropTime => caughtDropTime;
        public float CaughtScreamTime => caughtScreamTime;
        public float CaughtDarkTime => caughtDarkTime;
        public Sprite[] JumpScareFrames => jumpScareFrames;
        public float JumpScareFps => jumpScareFps;
        public Material GlowMaterial => glowMaterial;
        public Material BurnMaterial => burnMaterial;
        public float BurnTime => burnTime;
        public float FlashDelay => flashDelay;
        public float FlashFadeTime => flashFadeTime;
        public float FlashStrength => flashStrength;
        public Sprite HandPrint => handPrint;
        public Sprite[] GlassCracks => glassCracks;
        public float MiddleShake => middleShake;
        public float CloseShake => closeShake;
        public float DangerRedStrength => dangerRedStrength;
        public float DangerDimAmount => dangerDimAmount;
        public Sprite[] BlinkFrames => blinkFrames;
        public float BlinkTime => blinkTime;
        public float BlinkCooldown => blinkCooldown;
        public float BlinkRandomDelay => blinkRandomDelay;
        public float TrickChance => trickChance;
        public float TrickMinTime => trickMinTime;
        public float TrickMaxTime => trickMaxTime;
        public int StrangeMaxCount => strangeMaxCount;
        public float StrangeFirstMin => strangeFirstMin;
        public float StrangeFirstMax => strangeFirstMax;
        public float StrangeNextMin => strangeNextMin;
        public float StrangeNextMax => strangeNextMax;
        public Sprite MirrorFace => mirrorFace;
        public int MirrorLevel => mirrorLevel;
        public float BehindChance => behindChance;
        public float BlackoutStepTime => blackoutStepTime;
        public float BlackoutMinTime => blackoutMinTime;
        public float BlackoutMaxTime => blackoutMaxTime;
        public float BehindRiseTime => behindRiseTime;
        public float BehindTime => behindTime;
        public Sprite BehindHead => behindHead;
        public Sprite BehindLeftHand => behindLeftHand;
        public Sprite BehindRightHand => behindRightHand;
        public Sound RainSound => rainSound;
        public Sound DarkDroneSound => darkDroneSound;
        public Sound GhostWhisperSound => ghostWhisperSound;
        public Sound DropSound => dropSound;
        public Sound MergeSound => mergeSound;
        public Sound BurnSound => burnSound;
        public Sound GongSound => gongSound;
        public Sound CreakSound => creakSound;
        public Sound FootstepSound => footstepSound;
        public Sound BreathSound => breathSound;
        public Sound GlassKnockSound => glassKnockSound;
        public Sound LampOutSound => lampOutSound;
        public Sound ImpactSound => impactSound;
        public Sound ScreamSound => screamSound;
        public Sound ScratchSound => scratchSound;
        public Sound ClearSound => clearSound;
        public Sound GameOverSound => gameOverSound;
        public Sound TrunkRainSound => trunkRainSound;
        public Sound HeadTurnSound => headTurnSound;
        public Sound LighterIgniteSound => lighterIgniteSound;
        public Sound LighterLoopSound => lighterLoopSound;
        public Sound CandleLightSound => candleLightSound;
        public Sound CandleOutSound => candleOutSound;
        public Sound CandleSputterSound => candleSputterSound;
        public Sound ShoulderTapSound => shoulderTapSound;
        public Sound CarSettleSound => carSettleSound;
        public Sound MirrorStingSound => mirrorStingSound;
        public Sound TrunkFaceCrackSound => trunkFaceCrackSound;
        public Sound TrunkFaceSlamSound => trunkFaceSlamSound;
        public Sound TurnFaceSound => turnFaceSound;
        public Font Font => font;
        public TMPro.TMP_FontAsset TextFont => textFont;
        public float Friction => friction;
        public float Bounciness => bounciness;

        /// <summary>인스펙터에서 값이 바뀔 때마다 올라간다.</summary>
        public int Version { get; private set; }

        public string Name(int level) => LevelAt(level).name;

        public float Radius(int level) => LevelAt(level).radius;

        public Color Color(int level) => LevelAt(level).color;

        public float GhostPush(int level) => LevelAt(level).ghostPush;

        public bool UsesOutline(int level) => LevelAt(level).outlineCollider;

        public Sprite Sprite(int level)
        {
            var sprite = LevelAt(level).sprite;
            return sprite != null ? sprite : ShapeFactory.Circle;
        }

        // 플레이 중 단계 수를 줄이면 이미 나온 공의 단계가 범위를 넘을 수 있어, 마지막 단계 값으로 보여 준다.
        Level LevelAt(int level) =>
            levels.Length == 0 ? EmptyLevel : levels[Mathf.Clamp(level, 1, levels.Length) - 1];

        void OnValidate()
        {
            Version++;
            if (levels.Length == 0)
                Debug.LogWarning("GameConfig에 단계가 하나도 없습니다.", this);
        }
    }
}

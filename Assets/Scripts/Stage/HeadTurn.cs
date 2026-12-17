using System;
using UnityEngine;

namespace MergeDrop
{
    /// <summary>
    /// 앞과 뒤를 옆으로 나란히 두고, 카메라를 빠르게 옮겨 고개를 돌린 것처럼 보이게 한다.
    /// 도는 동안만 화면보다 넓게 찍어 가로로 늘이고, 멈춰 있을 때는 카메라가 화면에 바로 그린다.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public class HeadTurn : MonoBehaviour
    {
        /// <summary>돌아보는 방식 하나.</summary>
        [Serializable]
        public class Style
        {
            public string name;

            [Tooltip("끝까지 돌아보는 데 걸리는 시간(초)")]
            [Range(0.1f, 1f)] public float turnTime = 0.22f;

            [Tooltip("가로줄의 세기")]
            [Range(0f, 2f)] public float streak = 1f;

            [Tooltip("가로로 늘어나는 정도")]
            [Range(0f, 1.2f)] public float blur = 1f;

            [Tooltip("도는 동안 고개가 기울고 내려가는 정도")]
            [Range(0f, 3f)] public float tilt = 1f;

            [Tooltip("멈춘 뒤 흔들리는 정도")]
            [Range(0f, 4f)] public float settle = 1f;

            [Header("뒤를 볼 때의 자세")]
            [Tooltip("고개가 기운 각도")]
            [Range(-60f, 60f)] public float backRoll;

            [Tooltip("눈높이가 내려간 정도")]
            [Range(0f, 3f)] public float backDrop;

            [Tooltip("보이는 범위. 작을수록 가까이 본다")]
            [Range(0.4f, 1f)] public float backView = 1f;

            [Header("시야를 가리는 것")]
            [Tooltip("비워 두면 가리지 않는다")]
            public Sprite cover;

            [Tooltip("앞을 볼 때의 자리. 화면 높이가 1")]
            public Vector2 coverFront;

            [Tooltip("뒤를 볼 때의 자리. 화면 높이가 1")]
            public Vector2 coverBack;

            [Tooltip("앞을 볼 때도 가리는지. 끄면 돌아보는 동안 나타난다")]
            public bool coversFront;

            [Tooltip("도는 동안 고개보다 늦게 따라오는 정도. 화면 높이가 1")]
            [Range(0f, 1f)] public float coverLag;
        }

        // 가로로 늘일 때 화면 밖에서 끌어오는 너비. 화면 너비가 1이다.
        const float Padding = 0.7f;
        const int MaxTextureWidth = 8192;

        // 홱 돌기 시작해 끝에서 느려진다. 앞쪽 40%의 시간에 42%를 돈다.
        const float SpeedUpTime = 0.4f;
        const float SpeedUpPart = 0.42f;
        const float SpeedUpPower = 2.4f;
        const float SlowDownPower = 2.7f;

        // 가장 빠를 때 늘어나는 길이와 기울기, 내려가는 정도.
        const float FullBlur = 0.5f;
        const float TopSpeed = 2.6f;
        const float FullRoll = 0.045f;
        const float FullDip = 0.028f;

        // 멈춘 뒤의 흔들림.
        const float SettleTime = 0.5f;
        const float SettleSize = 0.012f;
        const float SettleTilt = 0.6f;
        const float SettleFade = 11f;
        const float SettleSpeed = 30f;

        // 시야를 가리는 그림. 움직여도 가장자리가 비지 않게 화면보다 크고, 숨을 쉬는 만큼 오르내린다.
        const float CoverScale = 1.6f;
        const float CoverFrom = 0.35f;
        const float CoverFollow = 14f;
        const float BreathSpeed = 2.2f;
        const float BreathSize = 0.006f;

        // 넓게 찍은 그림을 보여 주는 판은 다른 카메라에 안 잡히게 멀리 둔다.
        static readonly Vector3 ScreenPlace = new Vector3(0f, -1000f, 0f);

        static readonly int PaddingId = Shader.PropertyToID("_Padding");
        static readonly int AspectId = Shader.PropertyToID("_Aspect");
        static readonly int BlurId = Shader.PropertyToID("_Blur");
        static readonly int StreakId = Shader.PropertyToID("_Streak");
        static readonly int RollId = Shader.PropertyToID("_Roll");
        static readonly int DipId = Shader.PropertyToID("_Dip");
        static readonly int SeedId = Shader.PropertyToID("_Seed");

        [SerializeField] Shader shader;

        Camera cam;
        CameraShake shake;
        Camera screenCam;
        SpriteRenderer cover;
        Style style = new Style();
        float lag;
        float size;
        Transform screenQuad;
        Material material;
        RenderTexture wideView;
        Vector3 front;
        float distance;
        float progress;
        float direction = 1f;
        float settled = SettleTime;

        // 카메라를 한 점으로 당겨 확대하는 정도. 0이면 평소, 1이면 다 당겼다.
        Vector2 focusPoint;
        float focusZoom = 1f;
        float focusAmount;
        float focusTarget;
        float focusSpeed = 1f;

        /// <summary>
        /// 앞을 보는 카메라를 point로 당겨 seconds 동안 확대한다. zoom은 보이는 높이의 비율(1보다 작을수록 크게 보인다)이다.
        /// 확대한 화면은 원래 화면 밖으로 나가지 않는다. 다시 불러 따라가게 할 수 있다.
        /// </summary>
        public void Focus(Vector2 point, float zoom, float seconds)
        {
            focusPoint = point;
            focusZoom = Mathf.Clamp(zoom, 0.05f, 1f);
            focusTarget = 1f;
            focusSpeed = 1f / Mathf.Max(0.01f, seconds);
        }

        /// <summary>seconds 동안 평소 화면으로 돌아간다.</summary>
        public void Unfocus(float seconds)
        {
            focusTarget = 0f;
            focusSpeed = 1f / Mathf.Max(0.01f, seconds);
        }

        /// <summary>뒤를 보려는지. 도는 중에 바꾸면 그 자리에서 바로 되돌아간다.</summary>
        public bool WantsBack { get; set; }

        /// <summary>고개를 돌리는 중인지.</summary>
        public bool IsTurning => progress > 0f && progress < 1f;

        /// <summary>완전히 앞을 보고 있는지.</summary>
        public bool IsFront => progress <= 0f;

        /// <summary>완전히 뒤를 보고 있는지.</summary>
        public bool IsBack => progress >= 1f;

        /// <summary>뒤를 본 정도. 앞이 0, 뒤가 1이다.</summary>
        public float Progress => progress;

        /// <summary>돌아보는 방식을 바꾼다.</summary>
        public void Use(Style next)
        {
            style = next;
            lag = 0f;
            cover.sprite = style.cover;
        }

        /// <summary>끝까지 돌아 멈춘 순간. 뒤를 보게 됐으면 true.</summary>
        public event Action<bool> Turned;

        /// <summary>고개를 돌리기 시작한 순간. 뒤로 돌기 시작했으면 true. 도는 중에 방향을 바꿔도 불린다.</summary>
        public event Action<bool> TurnStarted;

        /// <param name="camera">앞을 보고 있는 카메라</param>
        /// <param name="distanceToBack">앞에서 뒤까지 오른쪽으로 떨어진 거리</param>
        /// <param name="turnShader">비워 두면 인스펙터에 넣은 것을 쓴다</param>
        /// <param name="cameraShake">돌아보는 중에도 카메라에 더할 떨림</param>
        public void Init(Camera camera, float distanceToBack, Shader turnShader = null, CameraShake cameraShake = null)
        {
            cam = camera;
            shake = cameraShake;
            if (turnShader != null)
                shader = turnShader;
            front = cam.transform.position;
            size = cam.orthographicSize;
            distance = distanceToBack;

            material = new Material(shader);
            CreateScreen();
        }

        /// <summary>돌지 않고 바로 앞이나 뒤를 본다. 어느 쪽인지는 WantsBack을 따른다.</summary>
        public void Snap()
        {
            progress = WantsBack ? 1f : 0f;
            settled = SettleTime;
            lag = 0f;
            Show();
        }

        void CreateScreen()
        {
            screenCam = new GameObject("TurnCamera").AddComponent<Camera>();
            screenCam.transform.SetParent(transform, false);
            screenCam.transform.position = ScreenPlace + Vector3.back;
            screenCam.orthographic = true;
            screenCam.orthographicSize = 0.5f;
            screenCam.farClipPlane = 2f;
            screenCam.clearFlags = CameraClearFlags.SolidColor;
            screenCam.backgroundColor = Color.black;
            screenCam.depth = cam.depth + 1f;
            screenCam.enabled = false;

            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "WideView";
            Destroy(quad.GetComponent<Collider>());
            quad.GetComponent<MeshRenderer>().sharedMaterial = material;
            screenQuad = quad.transform;
            screenQuad.SetParent(transform, false);
            screenQuad.position = ScreenPlace;

            cover = new GameObject("Cover").AddComponent<SpriteRenderer>();
            cover.transform.SetParent(transform, false);
            cover.sortingOrder = 10;
        }

        // 카메라를 옮기는 일은 장면이 다 움직인 뒤에 한다.
        void LateUpdate()
        {
            if (cam == null)
                return;

            settled += Time.deltaTime;
            focusAmount = Mathf.MoveTowards(focusAmount, focusTarget, Time.deltaTime * focusSpeed);
            float target = WantsBack ? 1f : 0f;
            if (progress != target)
            {
                float next = Mathf.Sign(target - progress);
                if (next != direction || progress == 1f - target)
                    TurnStarted?.Invoke(WantsBack);
                direction = next;
                progress = Mathf.MoveTowards(progress, target, Time.deltaTime / style.turnTime);
                if (progress == target)
                {
                    settled = 0f;
                    Turned?.Invoke(WantsBack);
                }
            }

            Show();
        }

        void Show()
        {
            float eased = Ease(progress);
            float wobble = settled < SettleTime
                ? direction * style.settle * Mathf.Exp(-settled * SettleFade) * Mathf.Sin(settled * SettleSpeed)
                : 0f;

            // 확대는 처음에 확 당기고 끝에서 천천히 멈춘다.
            float focus = 1f - Mathf.Pow(1f - focusAmount, 3f);
            float zoom = Mathf.Lerp(1f, focusZoom, focus);
            cam.orthographicSize = size * Mathf.Lerp(1f, style.backView, eased) * zoom;
            float viewWidth = cam.orthographicSize * 2f * ScreenAspect;
            cam.transform.SetPositionAndRotation(
                front + FocusOffset(zoom) * focus + new Vector3(distance * eased + viewWidth * wobble * SettleSize, -style.backDrop * eased, 0f) + ShakeOffset,
                Quaternion.Euler(0f, 0f, style.backRoll * eased + wobble * SettleTilt));

            ShowCover(eased);
            if (IsTurning || cover.enabled)
                ShowWide();
            else
                ShowDirectly();
        }

        Vector3 ShakeOffset => shake != null ? (Vector3)shake.Offset : Vector3.zero;

        // 당길 점까지의 거리. 확대한 화면이 원래 화면 밖을 보이지 않게 줄인다.
        Vector3 FocusOffset(float zoom)
        {
            float spare = 1f - zoom;
            var offset = focusPoint - (Vector2)front;
            offset.x = Mathf.Clamp(offset.x, -size * ScreenAspect * spare, size * ScreenAspect * spare);
            offset.y = Mathf.Clamp(offset.y, -size * spare, size * spare);
            return offset;
        }

        // 가리는 것은 흐려지지 않게 넓게 찍은 화면 위에 따로 얹는다.
        void ShowCover(float eased)
        {
            float speed = IsTurning ? direction * Speed(progress) / TopSpeed : 0f;
            lag = Mathf.Lerp(lag, speed * style.coverLag, 1f - Mathf.Exp(-Time.deltaTime * CoverFollow));

            float shown = style.coversFront ? 1f : Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(CoverFrom, 1f, progress));
            cover.enabled = style.cover != null && shown > 0f;
            if (!cover.enabled)
                return;

            float breath = Mathf.Sin(Time.time * BreathSpeed) * BreathSize;
            Vector2 place = Vector2.Lerp(style.coverFront, style.coverBack, style.coversFront ? eased : shown);
            cover.color = new Color(1f, 1f, 1f, shown);
            cover.transform.position = ScreenPlace + new Vector3(place.x + lag, place.y + breath, -0.5f);

            Vector2 bounds = cover.sprite.bounds.size;
            cover.transform.localScale = new Vector3(CoverScale * ScreenAspect / bounds.x, CoverScale / bounds.y, 1f);
        }

        void ShowWide()
        {
            FitWideView();
            cam.targetTexture = wideView;
            screenCam.enabled = true;
            screenQuad.localScale = new Vector3(ScreenAspect, 1f, 1f);

            float arc = Mathf.Sin(Mathf.PI * progress) * style.tilt;
            float speed = IsTurning ? Speed(progress) / TopSpeed : 0f;
            material.mainTexture = wideView;
            material.SetFloat(PaddingId, Padding);
            material.SetFloat(AspectId, ScreenAspect);
            material.SetFloat(BlurId, speed * FullBlur * style.blur);
            material.SetFloat(StreakId, style.streak);
            material.SetFloat(RollId, direction * arc * FullRoll);
            material.SetFloat(DipId, arc * FullDip);
            material.SetFloat(SeedId, Mathf.Floor(Time.time * 30f) % 50f);
        }

        void ShowDirectly()
        {
            cam.targetTexture = null;
            screenCam.enabled = false;
        }

        // 화면 크기가 바뀌면 다시 만든다.
        void FitWideView()
        {
            int width = Mathf.Min(MaxTextureWidth, Mathf.RoundToInt(Screen.width * (1f + 2f * Padding)));
            if (wideView != null && wideView.width == width && wideView.height == Screen.height)
                return;

            ReleaseWideView();
            wideView = new RenderTexture(width, Screen.height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
            {
                name = "HeadTurnWideView",
                wrapMode = TextureWrapMode.Clamp,
            };
        }

        void ReleaseWideView()
        {
            if (wideView == null)
                return;

            cam.targetTexture = null;
            wideView.Release();
            Destroy(wideView);
            wideView = null;
        }

        void OnDestroy()
        {
            if (cam != null)
                ReleaseWideView();
            Destroy(material);
        }

        static float ScreenAspect => (float)Screen.width / Screen.height;

        static float Ease(float t) => t < SpeedUpTime
            ? Mathf.Pow(t / SpeedUpTime, SpeedUpPower) * SpeedUpPart
            : 1f - Mathf.Pow((1f - t) / (1f - SpeedUpTime), SlowDownPower) * (1f - SpeedUpPart);

        static float Speed(float t)
        {
            const float Step = 0.01f;
            return (Ease(Mathf.Min(1f, t + Step)) - Ease(Mathf.Max(0f, t - Step))) / (2f * Step);
        }
    }
}

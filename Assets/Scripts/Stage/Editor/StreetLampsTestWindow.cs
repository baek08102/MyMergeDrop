using UnityEditor;
using UnityEngine;

namespace MergeDrop.Editor
{
    /// <summary>플레이 중에 게임을 배속하고, 촛불을 끄고, 무구를 떨어뜨리고, 귀신을 옮기고, 가로등을 깜빡여 보는 창. 메뉴: Merge Drop > 연출 테스트</summary>
    public class StreetLampsTestWindow : EditorWindow
    {
        float flickerSeconds = 2f;
        float blackoutSeconds = 0.2f;

        [MenuItem("Merge Drop/연출 테스트")]
        static void Open() => GetWindow<StreetLampsTestWindow>("연출 테스트");

        void OnEnable() => EditorApplication.playModeStateChanged += OnPlayModeChanged;

        void OnDisable() => EditorApplication.playModeStateChanged -= OnPlayModeChanged;

        static void OnPlayModeChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.ExitingPlayMode)
                Time.timeScale = 1f;
        }

        void OnInspectorUpdate()
        {
            // 게임이 끝나면 게임오버 연출은 제 속도로 보이게 배속을 푼다.
            if (Application.isPlaying && Time.timeScale > 1f)
            {
                var game = FindFirstObjectByType<GameManager>();
                if (game != null && game.State != GameState.Playing)
                    Time.timeScale = 1f;
            }

            // 켜짐·꺼짐과 거리 표시를 계속 새로 그린다.
            Repaint();
        }

        static void DrawGameControls()
        {
            var game = FindFirstObjectByType<GameManager>();
            if (game == null)
                return;

            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label($"게임 속도 {Time.timeScale:0.#}배", GUILayout.Width(100));
                foreach (float speed in new[] { 1f, 5f, 10f, 20f })
                {
                    if (GUILayout.Button($"{speed}배"))
                        Time.timeScale = speed;
                }
            }

            if (GUILayout.Button("게임오버 바로 보기"))
                game.EndGame(GameState.GameOver);

            var candle = FindFirstObjectByType<Candle>();
            var hauntings = FindFirstObjectByType<Hauntings>();
            if (candle != null && hauntings != null && game.State == GameState.Playing)
            {
                GUILayout.Label($"촛불 {candle.Strength * 100f:0}%");
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("촛불 끄기"))
                        candle.PutOut();
                    if (GUILayout.Button("룸미러"))
                        hauntings.StartMirror();
                }
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("촛불 얼굴 (누르고 초에 불 붙이기)"))
                        hauntings.StartCandleFace();
                    if (GUILayout.Button("트렁크 얼굴 (누르고 뒤돌아보기)"))
                        hauntings.StartTrunkFace();
                    if (GUILayout.Button("코앞 얼굴 (누르고 뒤돌아보기)"))
                        hauntings.StartTurnFace();
                }
            }

            var spawner = FindFirstObjectByType<CellSpawner>();
            var stage = FindFirstObjectByType<StageManager>();
            if (spawner != null && stage != null && game.State == GameState.Playing)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Label("무구 떨어뜨리기", GUILayout.Width(100));
                    for (int level = 6; level <= 9; level++)
                    {
                        if (GUILayout.Button($"{level}단계"))
                            spawner.Spawn(level, new Vector2(0f, stage.DropY));
                    }
                }
            }

            EditorGUILayout.Space();
        }

        void OnGUI()
        {
            var lamps = Application.isPlaying ? FindFirstObjectByType<StreetLamps>() : null;
            if (lamps == null || lamps.Count == 0)
            {
                EditorGUILayout.HelpBox("플레이를 시작하면 버튼이 나옵니다.", MessageType.Info);
                return;
            }

            DrawGameControls();

            flickerSeconds = EditorGUILayout.Slider("깜빡이는 시간(초)", flickerSeconds, 0f, 10f);
            blackoutSeconds = EditorGUILayout.Slider("정전 시간(초)", blackoutSeconds, 0.05f, 3f);

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("전체 깜빡이기"))
                    lamps.FlickerAll(flickerSeconds);
                if (GUILayout.Button("정전"))
                    lamps.Blackout(blackoutSeconds);
                if (GUILayout.Button("모두 켜기"))
                    lamps.ResetAll();
            }

            var ghost = FindFirstObjectByType<Ghost>();
            if (ghost != null)
            {
                // 0(도착)까지 내리면 게임오버가 되므로 바로 앞에서 멈춘다.
                EditorGUI.BeginChangeCheck();
                float distance = EditorGUILayout.Slider("귀신과의 거리", ghost.Distance, 0.01f, 1f);
                if (EditorGUI.EndChangeCheck())
                    ghost.SetDistance(distance);
            }

            EditorGUILayout.Space();
            for (int number = 1; number <= lamps.Count; number++)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    string place = number == 1 ? " (가장 멂)" : number == lamps.Count ? " (가장 가까움)" : "";
                    GUILayout.Label($"{number}번{place} {(lamps.IsLit(number) ? "켜짐" : "꺼짐")}", GUILayout.Width(150));
                    if (GUILayout.Button("깜빡이기"))
                        lamps.Flicker(number, flickerSeconds);
                    if (GUILayout.Button("깜빡이다 끄기"))
                        lamps.TurnOff(number, flickerSeconds);
                    if (GUILayout.Button("깜빡이다 켜기"))
                        lamps.TurnOn(number, flickerSeconds);
                }
            }
        }
    }
}

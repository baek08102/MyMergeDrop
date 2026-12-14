using UnityEngine;

namespace MergeDrop
{
    /// <summary>
    /// 단계별 데이터(반지름, 색, 점수). 단계는 1부터 시작한다.
    /// 테마를 입힐 때는 이 파일만 바꾸면 된다.
    /// </summary>
    public static class LevelTable
    {
        public const int MaxLevel = 11;

        /// <summary>드로퍼가 랜덤으로 내놓는 최고 단계.</summary>
        public const int MaxDropLevel = 5;

        static readonly float[] Radii =
        {
            0.25f, 0.34f, 0.44f, 0.55f, 0.67f, 0.80f, 0.95f, 1.12f, 1.30f, 1.50f, 1.72f
        };

        static readonly Color[] Colors =
        {
            new Color32(0xF2, 0x5F, 0x5C, 0xFF),
            new Color32(0xFF, 0xA6, 0x2B, 0xFF),
            new Color32(0xFF, 0xE0, 0x66, 0xFF),
            new Color32(0x9B, 0xE5, 0x64, 0xFF),
            new Color32(0x3D, 0xC1, 0x8F, 0xFF),
            new Color32(0x4E, 0xC5, 0xE8, 0xFF),
            new Color32(0x24, 0x7B, 0xA0, 0xFF),
            new Color32(0x70, 0x63, 0xD9, 0xFF),
            new Color32(0xB5, 0x6C, 0xE0, 0xFF),
            new Color32(0xF0, 0x7C, 0xC4, 0xFF),
            new Color32(0xF5, 0xF0, 0xE6, 0xFF),
        };

        public static float Radius(int level) => Radii[level - 1];

        public static Color Color(int level) => Colors[level - 1];

        /// <summary>합쳐서 이 단계가 생겼을 때 얻는 점수: n × (n + 1) / 2.</summary>
        public static int Score(int level) => level * (level + 1) / 2;
    }
}

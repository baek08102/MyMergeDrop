using System.Collections.Generic;
using UnityEngine;

namespace MergeDrop
{
    /// <summary>
    /// 그림의 윤곽을 오목한 곳이 없고 꼭짓점이 적은 모양으로 줄인다.
    /// 물리 엔진은 오목하거나 꼭짓점이 8개를 넘는 윤곽을 여러 조각으로 나누는데,
    /// 깊이 겹친 무구가 조각마다 다른 쪽으로 밀리면 빠져나오지 못하고 떤다.
    /// </summary>
    public static class ConvexOutline
    {
        /// <summary>물리 엔진이 한 조각으로 다룰 수 있는 가장 많은 꼭짓점 수.</summary>
        public const int MaxPoints = 8;

        static readonly List<Vector2> hull = new List<Vector2>();

        /// <summary>points를 줄인 윤곽으로 바꾼다.</summary>
        public static void Simplify(List<Vector2> points)
        {
            if (points.Count < 3)
                return;

            BuildHull(points);
            while (hull.Count > MaxPoints)
                hull.RemoveAt(FindFlattestCorner());

            points.Clear();
            points.AddRange(hull);
        }

        // 점들을 고무줄로 감싼 모양을 만든다. 왼쪽에서 오른쪽으로 아래쪽을, 되돌아오며 위쪽을 잇는다.
        static void BuildHull(List<Vector2> points)
        {
            points.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));

            hull.Clear();
            for (int i = 0; i < points.Count; i++)
                AddToHull(points[i], 2);

            int upperStart = hull.Count + 1;
            for (int i = points.Count - 2; i >= 0; i--)
                AddToHull(points[i], upperStart);

            hull.RemoveAt(hull.Count - 1);
        }

        static void AddToHull(Vector2 point, int minCount)
        {
            while (hull.Count >= minCount && Cross(hull[hull.Count - 2], hull[hull.Count - 1], point) <= 0f)
                hull.RemoveAt(hull.Count - 1);
            hull.Add(point);
        }

        // 빼도 모양이 가장 적게 바뀌는 꼭짓점.
        static int FindFlattestCorner()
        {
            int flattest = 0;
            float smallest = float.MaxValue;
            for (int i = 0; i < hull.Count; i++)
            {
                var previous = hull[(i + hull.Count - 1) % hull.Count];
                var next = hull[(i + 1) % hull.Count];
                float area = Cross(previous, hull[i], next);
                if (area < smallest)
                {
                    smallest = area;
                    flattest = i;
                }
            }
            return flattest;
        }

        // 세 점이 만드는 삼각형 넓이의 두 배. 왼쪽으로 꺾이면 양수다.
        static float Cross(Vector2 a, Vector2 b, Vector2 c) =>
            (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
    }
}

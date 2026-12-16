using UnityEngine;

namespace MergeDrop
{
    /// <summary>그림을 카메라 화면에 맞추는 계산.</summary>
    public static class CameraView
    {
        // 카메라가 떨려도 가장자리가 비지 않도록 화면보다 조금 크게 덮는다.
        const float ShakeMargin = 1.04f;

        /// <summary>비율은 무시하고 화면 전체를 덮는다. 단색이나 흐린 그림에 쓴다.</summary>
        public static void Stretch(SpriteRenderer target, Camera cam)
        {
            if (cam == null)
                return;

            float viewHeight = cam.orthographicSize * 2f * ShakeMargin;
            Vector2 size = target.sprite.bounds.size;
            target.transform.localScale = new Vector3(viewHeight * cam.aspect / size.x, viewHeight / size.y, 1f);
            target.transform.position = new Vector3(cam.transform.position.x, cam.transform.position.y, 0f);
        }
    }
}

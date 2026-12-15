using UnityEngine;
using UnityEngine.InputSystem;

namespace MergeDrop
{
    /// <summary>
    /// 포인터와 클릭을 읽어 드로퍼나 게임에 전한다. 클릭 한 번은 동작 하나로만 이어진다.
    /// 쿨다운은 드로퍼가, 재시작 대기는 GameManager가 판단한다.
    /// 입력은 프로젝트 Input Action의 UI/Point, UI/Click을 쓴다.
    /// </summary>
    public class PlayerController : MonoBehaviour
    {
        GameManager game;
        Dropper dropper;
        Camera cam;
        InputAction pointAction;
        InputAction clickAction;

        public void Init(GameManager owner, Dropper drop, Camera camera)
        {
            game = owner;
            dropper = drop;
            cam = camera;

            pointAction = InputSystem.actions.FindAction("UI/Point", true);
            clickAction = InputSystem.actions.FindAction("UI/Click", true);
            pointAction.Enable();
            clickAction.Enable();
        }

        void Update()
        {
            if (game.State == GameState.Playing)
                dropper.MoveTo(PointerWorldPosition().x);

            if (clickAction.WasPressedThisFrame())
                HandleClick();
        }

        void HandleClick()
        {
            if (game.State == GameState.Playing)
                dropper.TryDrop();
            else
                game.TryRestart();
        }

        Vector2 PointerWorldPosition()
        {
            Vector2 screen = pointAction.ReadValue<Vector2>();
            return cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -cam.transform.position.z));
        }
    }
}

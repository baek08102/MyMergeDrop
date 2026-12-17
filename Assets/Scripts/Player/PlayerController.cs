using UnityEngine;
using UnityEngine.InputSystem;

namespace MergeDrop
{
    /// <summary>
    /// 포인터와 클릭을 읽어 드로퍼나 게임에 전한다. 클릭 한 번은 동작 하나로만 이어진다.
    /// 그냥 클릭하면 드롭이고, 왼쪽 Ctrl을 누른 채 클릭하면 무구를 쓴다.
    /// 게임이 끝난 뒤에 클릭하면 타이틀로 돌아간다. 쿨다운은 드로퍼가, 결과를 보여 주는 시간은 GameManager가 판단한다.
    /// 입력은 프로젝트 Input Action의 UI/Point, UI/Click을 쓴다.
    /// </summary>
    public class PlayerController : MonoBehaviour
    {
        GameManager game;
        Dropper dropper;
        Camera cam;
        CameraShake shake;
        InputAction pointAction;
        InputAction clickAction;
        Cell hovered;
        bool isChoosing;

        public void Init(GameManager owner, Dropper drop, Camera camera, CameraShake cameraShake)
        {
            game = owner;
            dropper = drop;
            cam = camera;
            shake = cameraShake;

            pointAction = InputSystem.actions.FindAction("UI/Point", true);
            clickAction = InputSystem.actions.FindAction("UI/Click", true);
            pointAction.Enable();
            clickAction.Enable();
        }

        void Update()
        {
            Vector2 pointer = PointerWorldPosition();
            if (game.State == GameState.Playing)
                dropper.MoveTo(pointer.x);

            // Ctrl을 누르는 동안은 무구를 고르는 중이라, 빗나가게 클릭해도 떨어뜨리지 않는다.
            isChoosing = Keyboard.current != null && Keyboard.current.leftCtrlKey.isPressed;
            dropper.IsPreviewHidden = isChoosing;
            Hover(isChoosing ? game.FindUsable(pointer) : null);

            if (clickAction.WasPressedThisFrame())
                HandleClick();
        }

        // 누르기 전에 무엇을 쓰게 될지 보이도록 커서 밑의 무구를 빛나게 한다.
        void Hover(Cell cell)
        {
            if (cell == hovered)
                return;

            if (hovered != null)
                hovered.SetHighlight(false);
            if (cell != null)
                cell.SetHighlight(true);
            hovered = cell;
        }

        void HandleClick()
        {
            if (game.State != GameState.Playing)
                LeaveResult();
            else if (!isChoosing)
                dropper.TryDrop();
            else if (hovered != null)
                game.Use(hovered);
        }

        void LeaveResult()
        {
            if (game.CanRestart)
                SceneFlow.GoToTitle();
        }

        // 카메라가 떨려도 떨어지는 자리는 흔들리지 않게, 떨리기 전 카메라를 기준으로 잰다.
        Vector2 PointerWorldPosition()
        {
            Vector2 screen = pointAction.ReadValue<Vector2>();
            Vector2 world = cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -cam.transform.position.z));
            return world - shake.Offset;
        }
    }
}

using UnityEngine;
using UnityEngine.InputSystem;

namespace MergeDrop
{
    /// <summary>
    /// 포인터와 클릭, Space를 읽어 드로퍼나 게임에 전한다. 클릭하면 떨어뜨리고, Space를 누르는 동안 뒤를 본다.
    /// 뒤를 볼 때는 마우스로 라이터를 움직이고, 누르는 동안 켠다.
    /// 게임이 끝난 뒤에 클릭하면 타이틀로 돌아간다. 떨어뜨려도 되는지와 결과를 보여 주는 시간은 GameManager와 드로퍼가 판단한다.
    /// 포인터와 클릭은 프로젝트 Input Action의 UI/Point, UI/Click을 쓴다.
    /// </summary>
    public class PlayerController : MonoBehaviour
    {
        GameManager game;
        Dropper dropper;
        Lighter lighter;
        Camera cam;
        CameraShake shake;
        InputAction pointAction;
        InputAction clickAction;

        public void Init(GameManager owner, Dropper drop, Lighter handLighter, Camera camera, CameraShake cameraShake)
        {
            game = owner;
            dropper = drop;
            lighter = handLighter;
            cam = camera;
            shake = cameraShake;

            pointAction = InputSystem.actions.FindAction("UI/Point", true);
            clickAction = InputSystem.actions.FindAction("UI/Click", true);
            pointAction.Enable();
            clickAction.Enable();
        }

        void Update()
        {
            // 멈춘 동안 메뉴 버튼을 누르는 클릭이 떨어뜨리기나 라이터로 새지 않게 한다.
            if (game.IsPaused)
                return;

            game.IsLookingBack = Keyboard.current != null && Keyboard.current.spaceKey.isPressed;
            if (game.IsAtTrunk)
                dropper.MoveTo(PointerWorldPosition().x);
            else if (game.IsAtRoad)
                lighter.Hold(PointerWorldPosition(), clickAction.IsPressed());

            if (clickAction.WasPressedThisFrame() && !EventTestMenu.IsPointerOver)
                HandleClick();
        }

        void HandleClick()
        {
            if (game.IsAtTrunk)
                dropper.TryDrop();
            else if (game.IsInRite)
                game.StrikeRite(PointerWorldPosition());
            else if (game.CanRestart)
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

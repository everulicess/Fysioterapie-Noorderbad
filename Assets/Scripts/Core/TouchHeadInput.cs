using UnityEngine;
using UnityEngine.InputSystem;

public class TouchHeadInput : HeadInput
{
    [Tooltip("Degrees at the left/right edge of the screen.")]
    public float maxDegrees = 80f;

    [Tooltip("Degrees per second when using the arrow keys.")]
    public float keySpeed = 40f;

    float value;

    protected override bool ReadDegrees(out float degrees)
    {
        float? x = PointerX();
        if (x.HasValue && Screen.width > 0)
            value = (x.Value / Screen.width * 2f - 1f) * maxDegrees;

        value += KeyAxis() * keySpeed * Time.deltaTime;
        value = Mathf.Clamp(value, -maxDegrees, maxDegrees);

        degrees = value;
        return true;   // always 'tracking'
    }

    static float? PointerX()
    {
#if ENABLE_INPUT_SYSTEM
        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed)
            return Touchscreen.current.primaryTouch.position.ReadValue().x;
        if (Mouse.current != null && Mouse.current.leftButton.isPressed)
            return Mouse.current.position.ReadValue().x;
        return null;
#else
        if (Input.touchCount > 0) return Input.GetTouch(0).position.x;
        if (Input.GetMouseButton(0)) return Input.mousePosition.x;
        return null;
#endif
    }

    static float KeyAxis()
    {
#if ENABLE_INPUT_SYSTEM
        var k = Keyboard.current;
        if (k == null) return 0f;
        return (k.rightArrowKey.isPressed ? 1f : 0f) - (k.leftArrowKey.isPressed ? 1f : 0f);
#else
        return Input.GetAxisRaw("Horizontal");
#endif
    }
}

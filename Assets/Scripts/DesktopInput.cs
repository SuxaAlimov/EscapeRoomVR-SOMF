using UnityEngine;
using UnityEngine.InputSystem;

// Desktop fallback shares the Input System required by Android OpenXR.
public static class DesktopInput
{
    public static Vector2 LookDelta => Mouse.current!=null ? Mouse.current.delta.ReadValue()*.1f : Vector2.zero;
    public static bool Clicked => Mouse.current!=null && Mouse.current.leftButton.wasPressedThisFrame;
    public static Vector2 Move
    {
        get
        {
            Keyboard k=Keyboard.current;if(k==null)return Vector2.zero;
            return new Vector2((k.dKey.isPressed||k.rightArrowKey.isPressed?1:0)-(k.aKey.isPressed||k.leftArrowKey.isPressed?1:0),
                (k.wKey.isPressed||k.upArrowKey.isPressed?1:0)-(k.sKey.isPressed||k.downArrowKey.isPressed?1:0));
        }
    }
    public static bool Pressed(KeyCode code)
    {
        Keyboard k=Keyboard.current;if(k==null)return false;
        if(code==KeyCode.Return)return k.enterKey.wasPressedThisFrame;
        if(code==KeyCode.Space)return k.spaceKey.wasPressedThisFrame;
        if(System.Enum.TryParse(code.ToString(),out Key key) && key!=Key.None)return k[key].wasPressedThisFrame;
        return false;
    }
}

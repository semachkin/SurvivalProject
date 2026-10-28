using UnityEngine;
using UnityEngine.InputSystem;

public class CursorWrapper : MonoBehaviour
{
    public static bool Enabled = false;

    void Update()
    {
        if (!CursorWrapper.Enabled || Mouse.current == null) return;

        Vector2 mousePos = Mouse.current.position.ReadValue();

        float width = Screen.width;
        float height = Screen.height;

        bool positionChanged = false;

        if (mousePos.x < 0)
        {
            mousePos.x = width - 1;
            positionChanged = true;
        }
        else if (mousePos.x >= width)
        {
            mousePos.x = 0;
            positionChanged = true;
        }

        if (mousePos.y < 0)
        {
            mousePos.y = height - 1;
            positionChanged = true;
        }
        else if (mousePos.y >= height)
        {
            mousePos.y = 0;
            positionChanged = true;
        }

        if (positionChanged)
        {
            Mouse.current.WarpCursorPosition(mousePos);
        }
    }
}

using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Seule commande du jeu : glisser vers le haut ou le bas (flèches au clavier).</summary>
public static class LaneInput
{
    static Vector2 start;
    static bool tracking, wasHeld;   // wasHeld : détection manuelle du début d'appui, fiable aussi quand l'état « cette image » ne l'est pas

    /// <summary>Oublie le geste en cours (changement de scène, tests).</summary>
    public static void Reset() { tracking = false; wasHeld = false; }

    /// <summary>-1 = voie du dessus, +1 = voie du dessous, 0 = rien.</summary>
    public static int Read()
    {
        int direction = 0;
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (keyboard.upArrowKey.wasPressedThisFrame) direction = -1;
            if (keyboard.downArrowKey.wasPressedThisFrame) direction = 1;
        }

        bool held = false, pressed = false;
        Vector2 position = Vector2.zero;
        Touchscreen touch = Touchscreen.current;
        Mouse mouse = Mouse.current;
        if (touch != null && touch.primaryTouch.press.isPressed)
        {
            held = true;
            position = touch.primaryTouch.position.ReadValue();
        }
        else if (mouse != null && mouse.leftButton.isPressed)
        {
            held = true;
            position = mouse.position.ReadValue();
        }

        pressed = held && !wasHeld;
        wasHeld = held;
        if (pressed) { start = position; tracking = true; }
        else if (!held) tracking = false;
        else if (tracking)
        {
            int swipe = Swipe(position - start, Screen.dpi);
            if (swipe != 0)
            {
                direction = swipe;
                start = position;   // deux voies possibles dans un même geste
            }
        }
        return direction;
    }

    /// <summary>Traduit un déplacement du doigt (pixels) en changement de voie.</summary>
    public static int Swipe(Vector2 delta, float dpi)
    {
        float minimum = Mathf.Max(30f, dpi > 0f ? dpi * 0.12f : 40f);   // environ 3 mm
        if (Mathf.Abs(delta.y) < minimum || Mathf.Abs(delta.y) <= Mathf.Abs(delta.x)) return 0;
        return delta.y > 0f ? -1 : 1;
    }
}

using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

/// <summary>LaneInput.Read lit un vrai glisser (souris et doigt) et les flèches, comme dans la partie.</summary>
public class LaneInputTests : InputTestFixture
{
    static IEnumerator Swipe(System.Action<Vector2> begin, System.Action<Vector2> move, System.Action end, float dy, System.Action<int> result)
    {
        // une partie restée chargée par un test précédent lirait elle aussi le geste : on la met en veille
        foreach (GameManager g in Object.FindObjectsByType<GameManager>(FindObjectsInactive.Include)) g.enabled = false;
        LaneInput.Reset();
        var start = new Vector2(400f, 300f);
        begin(start);
        for (int frame = 0; frame < 3; frame++)
        {
            yield return null;
            LaneInput.Read();                   // appui : début du geste (l'entrée simulée arrive avec une image de retard)
        }
        move(start + new Vector2(0f, dy));
        int direction = 0;                      // déplacement : changement de voie (quelques images de marge pour l'entrée simulée)
        for (int frame = 0; frame < 4 && direction == 0; frame++)
        {
            yield return null;
            direction = LaneInput.Read();
        }
        end();
        yield return null;
        LaneInput.Read();
        result(direction);
    }

    [UnityTest] public IEnumerator GlisserVersLeHautALaSouris_VoieDuDessus()
    {
        Mouse mouse = InputSystem.AddDevice<Mouse>();
        int got = 99;
        yield return Swipe(p => { Set(mouse.position, p); Press(mouse.leftButton); }, p => Set(mouse.position, p),
                           () => Release(mouse.leftButton), 200f, d => got = d);
        Assert.AreEqual(-1, got);
    }

    [UnityTest] public IEnumerator GlisserVersLeBasAuDoigt_VoieDuDessous()
    {
        Touchscreen screen = InputSystem.AddDevice<Touchscreen>();
        int got = 99;
        yield return Swipe(p => BeginTouch(1, p), p => MoveTouch(1, p), () => EndTouch(1, Vector2.zero), -200f, d => got = d);
        Assert.AreEqual(1, got);
    }

    [UnityTest] public IEnumerator PetitGeste_NeChangePasDeVoie()
    {
        Mouse mouse = InputSystem.AddDevice<Mouse>();
        int got = 99;
        yield return Swipe(p => { Set(mouse.position, p); Press(mouse.leftButton); }, p => Set(mouse.position, p),
                           () => Release(mouse.leftButton), 5f, d => got = d);
        Assert.AreEqual(0, got);
    }

    [UnityTest] public IEnumerator FlechesDuClavier()
    {
        foreach (GameManager g in Object.FindObjectsByType<GameManager>(FindObjectsInactive.Include)) g.enabled = false;
        Keyboard keyboard = InputSystem.AddDevice<Keyboard>();
        Press(keyboard.upArrowKey);
        yield return null;
        Assert.AreEqual(-1, LaneInput.Read());
        Release(keyboard.upArrowKey);
        yield return null;
        LaneInput.Read();
        Press(keyboard.downArrowKey);
        yield return null;
        Assert.AreEqual(1, LaneInput.Read());
    }
}

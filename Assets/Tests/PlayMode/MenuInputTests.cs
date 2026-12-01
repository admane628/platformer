using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>Le menu réagit à la souris et au doigt sur les boutons, jamais sur le fond.</summary>
public class MenuInputTests : InputTestFixture
{
    BoutonMenu play;
    Camera cam;

    IEnumerator OpenMenu()
    {
        SceneManager.LoadScene("menu");
        yield return null;
        yield return null;
        foreach (BoutonMenu b in Object.FindObjectsByType<BoutonMenu>(FindObjectsInactive.Include)) if (!b.IsQuit) play = b;
        Assert.IsNotNull(play, "bouton Jouer absent");
        cam = Camera.main;
    }

    Vector2 ScreenOf(Vector3 world) { return cam.WorldToScreenPoint(world); }

    [UnityTest] public IEnumerator SourisSurLeBoutonJouer_LanceLaPartie()
    {
        Mouse mouse = InputSystem.AddDevice<Mouse>();
        yield return OpenMenu();
        Set(mouse.position, ScreenOf(play.transform.position));
        Press(mouse.leftButton);
        yield return null;
        Release(mouse.leftButton);
        yield return new WaitForSecondsRealtime(1.5f);
        Assert.AreEqual("Level", SceneManager.GetActiveScene().name);
    }

    [UnityTest] public IEnumerator DoigtSurLeBoutonJouer_LanceLaPartie()
    {
        Touchscreen screen = InputSystem.AddDevice<Touchscreen>();
        yield return OpenMenu();
        BeginTouch(1, ScreenOf(play.transform.position));
        yield return null;
        EndTouch(1, ScreenOf(play.transform.position));
        yield return new WaitForSecondsRealtime(1.5f);
        Assert.AreEqual("Level", SceneManager.GetActiveScene().name);
    }

    [UnityTest] public IEnumerator ToucherLeFondNeFaitRien()
    {
        Mouse mouse = InputSystem.AddDevice<Mouse>();
        Touchscreen screen = InputSystem.AddDevice<Touchscreen>();
        yield return OpenMenu();
        var corner = new Vector2(8f, 8f);   // coin du décor, loin des boutons
        Set(mouse.position, corner);
        Press(mouse.leftButton);
        yield return null;
        Release(mouse.leftButton);
        BeginTouch(1, corner);
        yield return null;
        EndTouch(1, corner);
        yield return new WaitForSecondsRealtime(1f);
        Assert.AreEqual("menu", SceneManager.GetActiveScene().name);
    }
}

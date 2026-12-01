using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>Bouton de l'interface : affiche Play quand la partie est en pause, Pause quand elle tourne.</summary>
public class BoutonPlayPause : MonoBehaviour
{
    [SerializeField] private Sprite spritePlay;
    [SerializeField] private Sprite spritePause;
    [SerializeField] private bool toucheEspace = true;

    private Image image;

    public void Init(Sprite play, Sprite pause)
    {
        spritePlay = play;
        spritePause = pause;
    }

    void Awake()
    {
        image = GetComponent<Image>();
        Button button = GetComponent<Button>();
        if (button != null) button.onClick.AddListener(Basculer);
    }

    void Update()
    {
        if (GameManager.Instance == null) return;
        if (toucheEspace && Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame) Basculer();
        Sprite sprite = GameManager.Instance.Paused ? spritePlay : spritePause;
        if (sprite != null && image.sprite != sprite) image.sprite = sprite;
    }

    public void Basculer()
    {
        if (GameManager.Instance != null) GameManager.Instance.TogglePause();
    }
}

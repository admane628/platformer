using UnityEngine;
using UnityEngine.UI;

/// <summary>Fait défiler le décor en déplaçant les coordonnées de texture (la texture doit être en mode Repeat à l'import).</summary>
public class BackgroundScroller : MonoBehaviour
{
    public float scrollSpeed = 15f;   // vitesse de base, en centièmes d'image par seconde

    private RawImage rawImage;
    private float override_ = -1f;

    void Start()
    {
        rawImage = GetComponent<RawImage>();
    }

    /// <summary>Synchronise le décor avec la vitesse du jeu (0 = arrêt).</summary>
    public void SetWorldSpeed(float unitsPerSecond, float viewWidth)
    {
        override_ = viewWidth > 0f ? unitsPerSecond / viewWidth * 100f : 0f;
    }

    void Update()
    {
        if (rawImage == null) return;
        float speed = override_ >= 0f ? override_ * rawImage.uvRect.width : scrollSpeed;
        Rect uv = rawImage.uvRect;
        uv.x = Mathf.Repeat(uv.x + speed / 100f * Time.deltaTime, 1f);
        rawImage.uvRect = uv;
    }
}

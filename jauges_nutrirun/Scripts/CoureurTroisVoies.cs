using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
public class CoureurTroisVoies : MonoBehaviour
{
    [SerializeField] private float vitesse = 3f;
    [SerializeField] private float[] voiesY = { 1f, 0f, -1f }; // haut, milieu, bas
    [SerializeField] private int voieDepart = 1;
    [SerializeField] private float vitesseChangement = 8f;

    private Rigidbody2D rb;
    private EnergieJoueur energie;
    private int voie;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        energie = GetComponent<EnergieJoueur>();
        voie = voieDepart;
    }

    void Update()
    {
        if (Keyboard.current == null) return;
        if (Keyboard.current.upArrowKey.wasPressedThisFrame) voie = Mathf.Max(voie - 1, 0);
        if (Keyboard.current.downArrowKey.wasPressedThisFrame) voie = Mathf.Min(voie + 1, voiesY.Length - 1);
    }

    void FixedUpdate()
    {
        float m = energie != null ? energie.Multiplicateur : 1f;
        float y = Mathf.MoveTowards(rb.position.y, voiesY[voie], vitesseChangement * Time.fixedDeltaTime);
        rb.MovePosition(new Vector2(rb.position.x + vitesse * m * Time.fixedDeltaTime, y));
    }
}

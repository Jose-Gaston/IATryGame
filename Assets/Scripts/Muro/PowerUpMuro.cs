using UnityEngine;  // MonoBehaviour, Vector3, Mathf...

// El icono de doble bola. Sale de un ladrillo con power-up y cae recto.
// Si lo coges con la pala, el muro te da una bola más. Si se te escapa,
// desaparece por abajo.

public class PowerUpMuro : MonoBehaviour
{
    // Lo que hace al cogerlo. En la historia solo sale la doble bola; en el
    // modo minijuegos salen todos. "Pequena" es malo (la pala encoge).
    public enum Tipo { Doble, Disparar, Escudo, Velocidad, Ralentizar, Grande, Pequena }

    public Tipo Cual { get; private set; }

    // Cambia lo que es. Los dibujos están en Resources/PowerUps (la doble
    // bola usa el suyo de siempre).
    public void Poner(Tipo t)
    {
        Cual = t;
        if (t != Tipo.Doble)
        {
            GetComponent<SpriteRenderer>().sprite = Resources.Load<Sprite>("PowerUps/" + t);
        }
    }

    [Tooltip("Píxeles por segundo a los que cae.")]
    [SerializeField] private float velocidad = 80f;

    [Tooltip("Medio ancho y medio alto del icono (mide 16 x 10).")]
    [SerializeField] private Vector2 medio = new Vector2(8f, 5f);

    [Tooltip("Medio ancho y medio alto de la pala (mide 40 x 8).")]
    [SerializeField] private Vector2 mediaPala = new Vector2(20f, 4f);

    [Tooltip("Si baja de aquí, se ha perdido.")]
    [SerializeField] private float suelo = -145f;

    private Transform pala;
    private Muro muro;
    private float y;   // Altura exacta, con decimales.

    // El muro lo llama justo después de crearlo, para decirle con quién hablar.
    public void Preparar(Transform nuevaPala, Muro nuevoMuro)
    {
        pala = nuevaPala;
        muro = nuevoMuro;
        y = transform.position.y;
    }

    private void Update()
    {
        y -= velocidad * Time.deltaTime;

        // Redondeamos para que el icono caiga de píxel en píxel.
        transform.position = new Vector3(transform.position.x, Mathf.Round(y), 0f);

        // ¿Toca la pala? Se tocan si están más cerca que la suma de sus medidas.
        Vector2 p = pala.position;
        // La pala puede estar agrandada o encogida (localScale.x).
        bool toca = Mathf.Abs(transform.position.x - p.x) <= medio.x + mediaPala.x * pala.localScale.x
                 && Mathf.Abs(y - p.y) <= medio.y + mediaPala.y;

        if (toca)
        {
            muro.PowerUpCogido(this);
        }
        else if (y < suelo)
        {
            muro.PowerUpPerdido(this);
        }
    }
}

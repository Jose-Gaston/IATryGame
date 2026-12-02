using UnityEngine;  // Lo básico de Unity

// Una bala. Puede ser tuya (sube), de un enemigo (baja) o una pelota de
// Rebote que lanzan los bichos con el fallo: esa rebota en los lados.
// La bala solo se mueve; si choca con algo lo comprueba Enjambre, que
// conoce a todos los enemigos y a la nave.

public class Bala : MonoBehaviour
{
    public Vector2 Posicion { get; private set; }
    public Vector2 Velocidad { get; private set; }
    public Vector2 Tam { get; private set; }
    public bool DelJugador { get; private set; }

    // Dónde estaba en el fotograma anterior. Si el juego va a saltos (un
    // móvil lento), la bala puede avanzar más de lo que mide un bicho de un
    // fotograma a otro y "saltárselo". Por eso no miramos solo dónde está,
    // sino todo el tramo que ha recorrido: una caja que va de donde estaba
    // a donde está.
    public Vector2 Anterior { get; private set; }
    public Vector2 CentroRecorrido => (Anterior + Posicion) / 2f;
    public Vector2 TamRecorrido => Tam + new Vector2(Mathf.Abs(Posicion.x - Anterior.x), Mathf.Abs(Posicion.y - Anterior.y));

    // Píxeles que arranca a una protección cuando le da.
    public float Mordisco { get; private set; } = 3f;

    // Si es una bola de energía, la dibujamos latiendo entre estos dibujos.
    private Sprite[] fotogramas;
    private SpriteRenderer dibujo;

    private bool rebota;

    // Se sale por arriba o por abajo: ya no la vemos y hay que borrarla.
    public bool Fuera => Posicion.y > 145f || Posicion.y < -145f;

    public void Preparar(Vector2 desde, Vector2 velocidad, Vector2 tam, bool delJugador, bool rebotaEnLosLados)
    {
        Posicion = desde;
        Anterior = desde;
        Velocidad = velocidad;
        Tam = tam;
        DelJugador = delJugador;
        rebota = rebotaEnLosLados;
        transform.position = Piezas.Ajustar(Posicion, Tam);
    }

    // Para las bolas de energía: muerden más y laten entre varios dibujos.
    public void Animar(Sprite[] dibujos, float mordisco)
    {
        fotogramas = dibujos;
        dibujo = GetComponent<SpriteRenderer>();
        Mordisco = mordisco;
    }

    private void Update()
    {
        Anterior = Posicion;
        Vector2 p = Posicion + Velocidad * Time.deltaTime;

        // Las pelotas rebotan en los bordes de la pantalla como en Rebote:
        // si se pasan del borde, las devolvemos dentro y cambiamos el signo
        // de la velocidad en x.
        float borde = 240f - Tam.x / 2f;
        if (rebota && Mathf.Abs(p.x) > borde)
        {
            p.x = Mathf.Sign(p.x) * borde;
            Velocidad = new Vector2(-Velocidad.x, Velocidad.y);
        }

        Posicion = p;
        transform.position = Piezas.Ajustar(Posicion, Tam);

        // Cambia de dibujo 10 veces por segundo.
        if (fotogramas != null && fotogramas.Length > 0)
        {
            dibujo.sprite = fotogramas[(int)(Time.time * 10f) % fotogramas.Length];
        }
    }
}

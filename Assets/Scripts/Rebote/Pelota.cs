using UnityEngine;  // MonoBehaviour, Vector2, Mathf...

// La pelota de Rebote. No usamos la física de Unity: la movemos nosotros con
// cuentas sencillas. Así sabemos exactamente qué pasa en cada choque y
// el movimiento encaja con los píxeles.

public class Pelota : MonoBehaviour
{
    [Header("Campo")]
    [Tooltip("Altura del borde interior de las líneas de arriba y abajo.")]
    [SerializeField] private float techo = 119f;

    [Tooltip("Si la pelota pasa de esta distancia al centro, es punto.")]
    [SerializeField] private float fondo = 248f;

    [Tooltip("Radio de la pelota en píxeles (mide 9, así que 4,5).")]
    [SerializeField] private float radio = 4.5f;

    [Header("Palas")]
    [SerializeField] private Transform palaJugador;

    [Tooltip("Monedas que ganas cada vez que devuelves la pelota con tu pala.")]
    [SerializeField] private int monedasPorToque = 5;
    [SerializeField] private Transform palaRival;

    [Tooltip("Medio ancho y medio alto de las palas (miden 8 x 40).")]
    [SerializeField] private Vector2 mediaPala = new Vector2(4f, 20f);

    [Tooltip("Ángulo máximo al rebotar en la punta de una pala, en grados.")]
    [SerializeField] private float anguloMaximo = 55f;

    [Tooltip("Cuánto más rápida va cada vez que toca una pala (la tuya o la del rival).")]
    [SerializeField] private float aumentoPorToque = 8f;

    [Header("Partido")]
    [SerializeField] private Partido partido;

    private Vector2 posicion;   // Dónde está, con decimales.
    private Vector2 direccion;  // Hacia dónde va. Siempre mide 1.
    private float velocidad;    // Píxeles por segundo.
    private bool enJuego;       // ¿Se está moviendo?

    // La usa el rival para saber si tiene que ir a por ella.
    public bool VieneHaciaLaDerecha => enJuego && direccion.x > 0f;

    // La coloca en el centro, quieta. La llama el partido antes de cada saque.
    public void Colocar()
    {
        enJuego = false;
        posicion = Vector2.zero;
        Dibujar();
    }

    // Saca hacia un lado (1 = derecha, -1 = izquierda) con cierta velocidad.
    public void Sacar(float lado, float nuevaVelocidad)
    {
        velocidad = nuevaVelocidad;

        // Sale un poco inclinada, hacia arriba o hacia abajo al azar.
        float angulo = Random.Range(-30f, 30f) * Mathf.Deg2Rad;
        direccion = new Vector2(Mathf.Cos(angulo) * lado, Mathf.Sin(angulo));
        enJuego = true;
    }

    private void Update()
    {
        if (!enJuego)
        {
            return;
        }

        // Dividimos el movimiento en trozos de como mucho 2 píxeles. Si avanzara
        // mucho de golpe, una pelota rápida podría atravesar la pala sin tocarla.
        float distancia = velocidad * Time.deltaTime;
        int trozos = Mathf.Max(1, Mathf.CeilToInt(distancia / 2f));

        for (int i = 0; i < trozos && enJuego; i++)
        {
            Avanzar(distancia / trozos);
        }

        Dibujar();
    }

    // Mueve la pelota un poco y comprueba todos los choques.
    private void Avanzar(float paso)
    {
        posicion += direccion * paso;

        // Techo y suelo: invertimos la dirección vertical, como un espejo.
        // Mathf.Abs quita el signo: siempre da un número positivo.
        if (posicion.y + radio > techo)
        {
            posicion.y = techo - radio;
            direccion.y = -Mathf.Abs(direccion.y);
        }
        else if (posicion.y - radio < -techo)
        {
            posicion.y = -techo + radio;
            direccion.y = Mathf.Abs(direccion.y);
        }

        // Solo puede chocar con la pala hacia la que va.
        if (direccion.x < 0f)
        {
            ComprobarPala(palaJugador, 1f);
        }
        else
        {
            ComprobarPala(palaRival, -1f);
        }

        // ¿Se ha ido por un lado? Entonces es punto.
        if (posicion.x < -fondo)
        {
            enJuego = false;
            partido.PuntoRival();
        }
        else if (posicion.x > fondo)
        {
            enJuego = false;
            partido.PuntoJugador();
        }
    }

    // Mira si la pelota toca la pala y, si es así, la devuelve.
    // "salida" es hacia dónde sale después: 1 a la derecha, -1 a la izquierda.
    private void ComprobarPala(Transform pala, float salida)
    {
        Vector2 centro = pala.position;

        // Distancia entre el centro de la pelota y el de la pala, en cada eje.
        float dx = Mathf.Abs(posicion.x - centro.x);
        float dy = posicion.y - centro.y;

        // Se tocan si están más cerca que la suma de sus medidas.
        bool toca = dx <= mediaPala.x + radio && Mathf.Abs(dy) <= mediaPala.y + radio;

        if (!toca)
        {
            return;
        }

        // Cuánto de lejos del centro de la pala ha dado: 0 en el centro,
        // 1 en la punta de arriba y -1 en la de abajo.
        float donde = Mathf.Clamp(dy / (mediaPala.y + radio), -1f, 1f);

        // Cuanto más cerca de la punta, más inclinada sale.
        float angulo = donde * anguloMaximo * Mathf.Deg2Rad;
        direccion = new Vector2(Mathf.Cos(angulo) * salida, Mathf.Sin(angulo));

        // La sacamos de la pala para que no choque otra vez en el siguiente trozo.
        posicion.x = centro.x + salida * (mediaPala.x + radio);

        // Cada toque la acelera un poco. Al marcar alguien, el saque la deja
        // otra vez a la velocidad de salida.
        velocidad += aumentoPorToque;
        Sonido.Efecto("Pala");
        Sonido.Avanzar();   // La música nace de los toques.

        // Cada vez que la devuelves tú, +5 monedas (en los retos del jefe, no).
        if (pala == palaJugador && Progreso.DaMonedas)
        {
            Progreso.Ganar(monedasPorToque);
        }
        if (pala == palaJugador)
        {
            Minijuegos.Sumar();   // En el modo minijuegos, cada toque es un punto.
        }
    }

    // Pone el dibujo donde está la pelota, redondeado a la mitad de píxel,
    // porque la pelota mide 9 píxeles y su centro cae entre dos.
    private void Dibujar()
    {
        transform.position = new Vector3(Mathf.Floor(posicion.x) + 0.5f, Mathf.Floor(posicion.y) + 0.5f, 0f);
    }
}

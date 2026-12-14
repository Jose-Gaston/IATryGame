using System.Collections.Generic;  // List, una lista que puede crecer
using UnityEngine;                 // MonoBehaviour, Vector2, Mathf...

// La pelota del Muro. Como en Rebote, no usamos la física de Unity: la movemos
// con cuentas sencillas, en trozos pequeños, y comprobamos los choques a mano.
// Rebota en las paredes, en el techo, en tu pala y en los ladrillos.
// Si cae por debajo de la pala, se pierde y vuelve a tu pala.

public class PelotaMuro : MonoBehaviour
{
    [Header("Marco")]
    [Tooltip("Borde interior de las paredes de los lados (a cada lado del centro).")]
    [SerializeField] private float pared = 234f;

    [Tooltip("Borde interior de la pared de arriba.")]
    [SerializeField] private float techo = 111f;

    [Tooltip("Si la pelota baja de aquí, se ha perdido.")]
    [SerializeField] private float suelo = -145f;

    [Tooltip("Radio de la pelota en píxeles (mide 9, así que 4,5).")]
    [SerializeField] private float radio = 4.5f;

    [Header("Pala")]
    [SerializeField] private Transform pala;

    [Tooltip("Medio ancho y medio alto de la pala (mide 40 x 8).")]
    [SerializeField] private Vector2 mediaPala = new Vector2(20f, 4f);

    [Tooltip("Ángulo máximo al rebotar en la punta de la pala, contado desde la vertical.")]
    [SerializeField] private float anguloMaximo = 60f;

    [Header("Ladrillos")]
    [Tooltip("Medio ancho y medio alto de cada ladrillo (miden 40 x 12).")]
    [SerializeField] private Vector2 medioLadrillo = new Vector2(20f, 6f);

    [SerializeField] private Muro muro;

    private Vector2 posicion;   // Dónde está, con decimales.
    private Vector2 direccion;  // Hacia dónde va. Siempre mide 1.
    private bool enJuego;       // ¿Se está moviendo?
    private bool pegada;        // ¿Está esperando encima de tu pala?

    // La velocidad la cambia el muro cada vez que rompes un ladrillo.
    // "{ get; set; }" es una propiedad: se lee y se escribe como una variable.
    public float Velocidad { get; set; }

    // Los power-ups de velocidad y ralentizar cambian esto para todas las
    // bolas a la vez (1 = normal). "static": es el mismo para todas.
    public static float Multiplicador = 1f;

    // El medio tamaño de un ladrillo (lo usan también las balas).
    public Vector2 MedioLadrillo => medioLadrillo;

    // Has cogido el power-up: la próxima vez que toque tu pala, se parte en dos.
    public bool PorDividir { get; set; }

    // Para que el muro sepa si ya se está moviendo.
    public bool EnJuego => enJuego;

    // La pega encima de tu pala, quieta. Mientras está pegada, va con la pala.
    public void Pegar()
    {
        enJuego = false;
        pegada = true;
        SeguirPala();
        Dibujar();
    }

    // La deja quieta donde esté. La usa el muro al romper el último ladrillo.
    public void Parar()
    {
        enJuego = false;
        pegada = false;
    }

    // La lanza hacia arriba, un poco inclinada al azar.
    public void Lanzar()
    {
        float angulo = Random.Range(-25f, 25f) * Mathf.Deg2Rad;

        // Seno para el lado y coseno para arriba: con 0 grados sale recta hacia arriba.
        direccion = new Vector2(Mathf.Sin(angulo), Mathf.Cos(angulo));
        enJuego = true;
        pegada = false;
    }

    // Parte esta pelota en dos: "copia" aparece justo aquí y sale hacia un
    // lado, y esta se tuerce hacia el otro. Lo usa el power-up.
    public void Dividir(PelotaMuro copia, float grados)
    {
        // Si está esperando en la pala, la lanzamos antes: así las dos salen.
        if (pegada)
        {
            Lanzar();
        }

        // Una pelota puede leer los datos privados de otra de su misma clase.
        copia.posicion = posicion;
        copia.Velocidad = Velocidad;
        copia.direccion = Girar(direccion, grados);
        copia.enJuego = enJuego;
        copia.pegada = false;
        copia.PorDividir = false;
        copia.Dibujar();

        direccion = Girar(direccion, -grados);
    }

    // Gira una dirección unos grados. Si queda casi horizontal, la enderezamos
    // un poco: una pelota que va de lado a lado sin subir ni bajar es un rollo.
    private static Vector2 Girar(Vector2 d, float grados)
    {
        // Quaternion.Euler(0, 0, g) es un giro de g grados en el plano de la pantalla.
        Vector2 g = Quaternion.Euler(0f, 0f, grados) * d;

        if (Mathf.Abs(g.y) < 0.3f)
        {
            g.y = g.y < 0f ? -0.3f : 0.3f;
        }

        // normalized deja la flecha con largo 1 sin cambiar hacia dónde apunta.
        return g.normalized;
    }

    private void Update()
    {
        if (pegada)
        {
            // Pegada: sigue a la pala hasta que el muro la lance.
            SeguirPala();
            Dibujar();
            return;
        }

        if (!enJuego)
        {
            return;
        }

        // Trozos de como mucho 2 píxeles, para no atravesar nada si va rápida.
        float distancia = Velocidad * Multiplicador * Time.deltaTime;
        int trozos = Mathf.Max(1, Mathf.CeilToInt(distancia / 2f));

        for (int i = 0; i < trozos && enJuego; i++)
        {
            Avanzar(distancia / trozos);
        }

        Dibujar();
    }

    // Coloca la pelota justo encima del centro de la pala.
    private void SeguirPala()
    {
        posicion = new Vector2(pala.position.x, pala.position.y + mediaPala.y + 1f + radio);
    }

    // Mueve la pelota un poco y comprueba todos los choques.
    private void Avanzar(float paso)
    {
        posicion += direccion * paso;

        // Paredes de los lados: invertimos la dirección horizontal, como un espejo.
        if (posicion.x - radio < -pared)
        {
            posicion.x = -pared + radio;
            direccion.x = Mathf.Abs(direccion.x);
        }
        else if (posicion.x + radio > pared)
        {
            posicion.x = pared - radio;
            direccion.x = -Mathf.Abs(direccion.x);
        }

        // Techo: invertimos la vertical.
        if (posicion.y + radio > techo)
        {
            posicion.y = techo - radio;
            direccion.y = -Mathf.Abs(direccion.y);
        }

        // Solo puede chocar con la pala cuando baja.
        if (direccion.y < 0f)
        {
            ComprobarPala();
        }

        ComprobarLadrillos();

        // ¿Hay escudo debajo de la pala? Rebota en él y el escudo se gasta.
        if (muro.Escudo && direccion.y < 0f && posicion.y - radio < muro.AlturaEscudo)
        {
            posicion.y = muro.AlturaEscudo + radio;
            direccion.y = Mathf.Abs(direccion.y);
            muro.GastarEscudo();
        }

        // ¿Se ha caído por abajo? Se la devolvemos al muro, que decide qué hacer.
        if (posicion.y < suelo)
        {
            enJuego = false;
            muro.PelotaPerdida(this);
        }
    }

    // Mira si la pelota toca la pala y, si es así, la devuelve hacia arriba.
    private void ComprobarPala()
    {
        Vector2 centro = pala.position;
        float dx = posicion.x - centro.x;
        float dy = posicion.y - centro.y;
        float anchoPala = mediaPala.x * muro.TamanoPala;   // Agrandada o encogida.

        // La pelota es redonda: buscamos el punto de la pala que le queda más
        // cerca. Si está más lejos que su radio, no se tocan.
        float fueraX = Mathf.Max(0f, Mathf.Abs(dx) - anchoPala);
        float fueraY = Mathf.Max(0f, Mathf.Abs(dy) - mediaPala.y);
        if (fueraX * fueraX + fueraY * fueraY > radio * radio)
        {
            return;
        }

        // Si su centro ya está más abajo que el borde de arriba de la pala, ha
        // llegado tarde: ha dado en el costado. No la salvamos; la apartamos
        // hacia fuera y sigue cayendo.
        if (dy < mediaPala.y)
        {
            direccion.x = Mathf.Sign(dx) * Mathf.Abs(direccion.x);
            return;
        }

        // 0 en el centro de la pala, 1 en la punta derecha, -1 en la izquierda.
        float donde = Mathf.Clamp(dx / (anchoPala + radio), -1f, 1f);

        // Cuanto más cerca de la punta, más inclinada sale. Así tú decides hacia dónde va.
        float angulo = donde * anguloMaximo * Mathf.Deg2Rad;
        direccion = new Vector2(Mathf.Sin(angulo), Mathf.Cos(angulo));

        // La subimos encima de la pala para que no vuelva a chocar enseguida.
        posicion.y = centro.y + mediaPala.y + radio;
        Sonido.Efecto("Pala");
        Sonido.Avanzar();   // El primer toque arranca la música.

        // ¿Tenía el power-up pendiente? Se parte aquí, saliendo de tu pala.
        if (PorDividir)
        {
            PorDividir = false;
            muro.DividirEnPala(this);
        }
    }

    // Mira si la pelota toca algún ladrillo. Si toca uno, rebota y lo rompe.
    private void ComprobarLadrillos()
    {
        List<Transform> ladrillos = muro.LadrillosEnPie;

        for (int i = 0; i < ladrillos.Count; i++)
        {
            Vector2 centro = ladrillos[i].position;
            float dx = posicion.x - centro.x;
            float dy = posicion.y - centro.y;

            // Cuánto se meten uno en el otro en cada eje. Si alguno es negativo,
            // no se tocan.
            float dentroX = medioLadrillo.x + radio - Mathf.Abs(dx);
            float dentroY = medioLadrillo.y + radio - Mathf.Abs(dy);

            if (dentroX <= 0f || dentroY <= 0f)
            {
                continue;  // "continue" salta al siguiente ladrillo.
            }

            // Por el lado en que menos se ha metido es por donde ha entrado.
            // Si ha entrado por un lado, rebota de lado; si no, de arriba o abajo.
            // Mathf.Sign devuelve 1 o -1 según el signo: hacia fuera del ladrillo.
            if (dentroX < dentroY)
            {
                direccion.x = Mathf.Sign(dx) * Mathf.Abs(direccion.x);
                posicion.x += Mathf.Sign(dx) * dentroX;
            }
            else
            {
                direccion.y = Mathf.Sign(dy) * Mathf.Abs(direccion.y);
                posicion.y += Mathf.Sign(dy) * dentroY;
            }

            muro.Romper(ladrillos[i], this);

            // Un ladrillo por trozo de movimiento: con eso basta y evita
            // rebotes raros al tocar dos a la vez. (Además, Romper quita el
            // ladrillo de la lista, así que no podemos seguir recorriéndola.)
            return;
        }
    }

    // Pone el dibujo donde está la pelota, redondeado a la mitad de píxel,
    // porque la pelota mide 9 píxeles y su centro cae entre dos.
    private void Dibujar()
    {
        transform.position = new Vector3(Mathf.Floor(posicion.x) + 0.5f, Mathf.Floor(posicion.y) + 0.5f, 0f);
    }
}

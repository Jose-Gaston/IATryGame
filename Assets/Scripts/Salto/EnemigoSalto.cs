using UnityEngine;  // Lo básico de Unity

// Un enemigo de Salto. Todos comparten este script; lo que cambia es su
// "Forma" (cómo se mueve) y sus dibujos:
//   Andante:  anda de lado a lado y se da la vuelta en las paredes y en los
//             bordes (gominola, escarabajo, patito).
//   Saltarin: va a saltitos (calcetin.png).
//   Pincho:   anda despacio y pincha si lo tocas de lado; desde arriba se
//             pisa como los demás (cactus.png).
//   Tirador:  se queda en su sitio, se gira hacia ti y dispara en horizontal
//             (caracol cañón, grapadora.png).
//   Brincador: se queda quieto hasta que te acercas; entonces se agacha y
//             salta hacia donde estás (el bichito azul de las islas).
//   Volador:  vuela hacia ti atravesando todo. Si lo pisas, desaparece un
//             rato y vuelve, porque es un error (avion.png, el bug del nivel 2).
//
// Si caes encima de uno que se puede pisar, lo aplastas y rebotas. Si lo
// tocas de otra forma, te hace daño.

public class EnemigoSalto : MonoBehaviour
{
    public enum Forma { Andante, Saltarin, Pincho, Tirador, Volador, Brincador }

    private static readonly Color Verde = new Color32(72, 181, 111, 255);

    private NivelSalto nivel;
    private Forma forma;
    private Sprite[] dibujos;
    private Sprite bala;
    private SpriteRenderer dibujo;
    private bool miraDerechaDibujo;   // Hacia dónde mira el dibujo sin girar.
    private Vector2 posicion;
    private Vector2 vel;
    private Vector2 tamDibujo;
    private int direccion = -1;       // -1 izquierda, 1 derecha.
    private float reloj;              // Para la animación, los saltos y los disparos.
    private float espera;             // Volador: segundos escondido.
    private bool enSuelo;

    public Vector2 Posicion => posicion;
    public Forma Tipo => forma;   // Cómo se mueve (para saber qué bicho es).
    // La caja con la que choca: un poco más pequeña que el dibujo, para ser justos.
    public Vector2 Tam { get; private set; }
    // Todos se pueden pisar (también el cactus).
    public bool SePisa => true;
    // Hasta dónde puede andar (izquierda y derecha). Sin poner, hasta los
    // bordes del suelo. El Salto infinito lo usa para que ningún enemigo
    // llegue al sitio donde caes después de saltar un hueco.
    public float LimiteIzquierdo { get; set; } = float.NegativeInfinity;
    public float LimiteDerecho { get; set; } = float.PositiveInfinity;

    // De qué color son los trocitos cuando lo aplastas.
    public Color ColorTrozos { get; set; } = Color.white;

    // Su color en el modo minijuegos (MonstruosColor): 0 normal ... 5 dorado.
    //   - Pisotones: Normal, Blanco y Verde 1; Azul y Lila 2; Dorado 3.
    //   - Verde: el que anda da saltitos de vez en cuando.
    //   - Azul: anda más deprisa (y el brincador se prepara antes).
    //   - Lila: el caracol dispara dos bolitas seguidas.
    //   - Dorado: suelta 3 monedas al aplastarlo.
    public int Nivel { get; private set; }
    private int pisotones = 1;        // Los que le quedan por aguantar.
    private float destello;           // Parpadea tras un pisotón que no lo mata.
    private float saltito;            // Verde: segundos hasta el siguiente saltito.
    private float segundaBala = -1f;  // Lila: segundos hasta la segunda bolita.

    // Le pone un color (y los dibujos de ese color, los de Quest).
    public void PonerColor(int nivel, Sprite[] dibujosColor)
    {
        Nivel = nivel;
        if (dibujosColor != null && dibujosColor.Length > 0 && dibujosColor[0] != null)
        {
            dibujos = dibujosColor;
        }
        pisotones = nivel == MonstruosColor.Dorado ? 3 : (nivel >= 3 ? 2 : 1);
        ColorTrozos = MonstruosColor.ColorDe(nivel);
        saltito = Random.Range(1.2f, 2.4f);
    }

    private float Rapidez => Nivel == 3 ? 1.5f : 1f;

    public void Preparar(NivelSalto n, Forma f, Sprite[] d, Vector2 pie, bool miraDerecha, Sprite proyectil)
    {
        nivel = n;
        forma = f;
        dibujos = d;
        bala = proyectil;
        miraDerechaDibujo = miraDerecha;
        dibujo = gameObject.AddComponent<SpriteRenderer>();
        dibujo.sortingOrder = 3;
        tamDibujo = d[0].rect.size;
        Tam = tamDibujo - new Vector2(4f, 3f);
        // Los PNG tienen un borde de cuadritos: la caja es solo el objeto de dentro.
        if (tamDibujo.x >= 16f) Tam = new Vector2(11f, 10f);
        posicion = pie + new Vector2(0f, Tam.y / 2f);
        reloj = Random.value * 2f;
        Dibujar();
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        if (!nivel.CercaDeLaPantalla(posicion))
        {
            return;   // Lejos de la pantalla se queda quieto: así no se cae a ningún sitio.
        }
        reloj += dt;

        if (forma == Forma.Volador && espera > 0f)
        {
            espera -= dt;
            dibujo.enabled = false;
            if (espera <= 0f)
            {
                // Vuelve a aparecer a un lado de la pantalla, fallando en verde.
                posicion = new Vector2(nivel.CamaraX + (Random.value < 0.5f ? -230f : 230f), 40f);
                nivel.Trocitos(posicion, Verde, 6);
            }
            return;
        }

        switch (forma)
        {
            case Forma.Andante: Andar(dt, 34f * Rapidez); break;
            case Forma.Pincho: Andar(dt, 20f); break;
            case Forma.Saltarin: Saltitos(dt); break;
            case Forma.Tirador: Disparar(dt); break;
            case Forma.Volador: Volar(dt); break;
            case Forma.Brincador: Brincar(dt); break;
        }

        Tocar();
        Dibujar();
    }

    private void Andar(float dt, float rapidez)
    {
        // Si delante hay pared o se acaba el suelo, media vuelta.
        Vector2 delante = posicion + new Vector2(direccion * (Tam.x / 2f + 1f), 0f);
        Vector2 pieDelante = posicion + new Vector2(direccion * (Tam.x / 2f + 1f), -Tam.y / 2f - 2f);
        bool fueraDeSuZona = (direccion < 0 && posicion.x <= LimiteIzquierdo) || (direccion > 0 && posicion.x >= LimiteDerecho);
        if (enSuelo && (fueraDeSuZona || nivel.Choca(delante, new Vector2(1f, Tam.y - 2f)) || !nivel.Choca(pieDelante, Vector2.one)))
        {
            direccion = -direccion;
        }
        vel.x = direccion * rapidez;

        // El verde da un saltito de vez en cuando.
        if (Nivel == 2 && enSuelo)
        {
            saltito -= dt;
            if (saltito <= 0f)
            {
                vel.y = 170f;
                saltito = Random.Range(1.4f, 2.6f);
            }
        }
        Caer(dt);
    }

    private void Saltitos(float dt)
    {
        if (enSuelo)
        {
            vel.x = 0f;
            if (reloj > 1f)
            {
                reloj = 0f;
                // Antes de saltar mira si al otro lado hay suelo; si no, se gira.
                Vector2 aterriza = posicion + new Vector2(direccion * 30f, -Tam.y / 2f - 2f);
                if (!nivel.Choca(aterriza, new Vector2(4f, 2f)))
                {
                    direccion = -direccion;
                }
                vel = new Vector2(direccion * 55f, 190f);
            }
        }
        Caer(dt);
        if (!enSuelo && nivel.Choca(posicion + new Vector2(direccion * (Tam.x / 2f + 1f), 0f), new Vector2(1f, Tam.y - 2f)))
        {
            direccion = -direccion;
        }
    }

    // El brincador. "agachado" cuenta el tiempo que lleva preparando el salto:
    // ese momento es el aviso para que te dé tiempo a apartarte.
    private float agachado = -1f;

    private void Brincar(float dt)
    {
        Vector2 aTi = nivel.Jugador.Posicion - posicion;
        if (enSuelo)
        {
            vel.x = 0f;
            bool cerca = Mathf.Abs(aTi.x) < 120f && Mathf.Abs(aTi.y) < 70f;
            if (agachado < 0f && cerca && reloj > (Nivel == 3 ? 0.7f : 1.2f))
            {
                agachado = 0f;   // Empieza a agacharse.
                direccion = aTi.x < 0f ? -1 : 1;
            }
            if (agachado >= 0f)
            {
                agachado += dt;
                if (agachado > 0.4f)
                {
                    // ¡Salta! Calcula la velocidad de lado para caer más o menos
                    // donde estás: el salto dura unos 0,6 s (2 x 270 / 900).
                    float lado = Mathf.Clamp(aTi.x / 0.6f, -120f, 120f);
                    vel = new Vector2(lado, 270f);
                    agachado = -1f;
                    reloj = 0f;
                }
            }
        }
        Caer(dt);
    }

    private void Disparar(float dt)
    {
        // Siempre mira hacia ti.
        direccion = nivel.Jugador.Posicion.x < posicion.x ? -1 : 1;
        Caer(dt);
        bool aTiro = Mathf.Abs(nivel.Jugador.Posicion.x - posicion.x) < 220f
                  && Mathf.Abs(nivel.Jugador.Posicion.y - posicion.y) < 60f;
        if (reloj > 2.2f && aTiro)
        {
            reloj = 0f;
            Bolita();
            if (Nivel == 4)
            {
                segundaBala = 0.3f;   // El lila dispara otra enseguida.
            }
        }
        if (segundaBala > 0f)
        {
            segundaBala -= dt;
            if (segundaBala <= 0f)
            {
                Bolita();
            }
        }
    }

    private void Bolita()
    {
        Proyectil p = new GameObject("Bala").AddComponent<Proyectil>();
        p.transform.SetParent(nivel.transform, false);
        p.Lanzar(nivel, bala, posicion + new Vector2(direccion * (Tam.x / 2f + 2f), 1f), direccion * 110f);
    }

    private void Volar(float dt)
    {
        // Va hacia ti despacio, con un vaivén arriba y abajo.
        Vector2 hacia = nivel.Jugador.Posicion + new Vector2(0f, 26f + Mathf.Sin(reloj * 2f) * 10f) - posicion;
        Vector2 deseada = hacia.normalized * 64f;   // Algo más lento que tú (92): si te paras, te alcanza.
        vel = Vector2.MoveTowards(vel, deseada, 120f * dt);
        posicion += vel * dt;
        direccion = vel.x < 0f ? -1 : 1;
    }

    private void Caer(float dt)
    {
        vel.y = Mathf.Max(vel.y - 900f * dt, -400f);
        posicion = nivel.Mover(posicion, Tam, ref vel, dt, out enSuelo, out bool pared);
        if (pared && forma != Forma.Tirador)
        {
            direccion = -direccion;
        }
        if (posicion.y < -200f)
        {
            Destroy(gameObject);   // Se ha caído por un agujero.
        }
    }

    // ¿Te toca? Si caes encima y se puede pisar, lo aplastas; si no, te hace daño.
    private void Tocar()
    {
        CuboSalto j = nivel.Jugador;
        if (!Piezas.Choca(j.Posicion, j.Tam, posicion, Tam))
        {
            return;
        }
        bool desdeArriba = j.Velocidad.y < 0f && j.Posicion.y - j.Tam.y / 2f > posicion.y;
        if (desdeArriba && SePisa)
        {
            j.Rebotar(230f);
            pisotones--;
            if (pisotones > 0)
            {
                // Aguanta: parpadea y suelta unos trocitos.
                destello = 0.35f;
                nivel.Trocitos(posicion, ColorTrozos, 3);
                Sonido.Efecto("Golpe", 0.6f, 1.2f);
                return;
            }
            Aplastar();
        }
        else
        {
            j.Golpe(posicion);
        }
    }

    public void Aplastar()
    {
        nivel.Trocitos(posicion, ColorTrozos, 8);
        // En el modo minijuegos: 10 puntos x su color, y el dorado suelta monedas.
        Minijuegos.Sumar(MonstruosColor.Puntos(10, Nivel));
        if (Nivel == MonstruosColor.Dorado)
        {
            nivel.SoltarMonedas(posicion, 3);
        }
        if (forma == Forma.Volador)
        {
            espera = 4f;   // El error vuelve dentro de un rato.
            return;
        }
        Destroy(gameObject);
    }

    private void Dibujar()
    {
        // Tras un pisotón que aguanta, parpadea un momento.
        if (destello > 0f)
        {
            destello -= Time.deltaTime;
        }
        dibujo.enabled = destello <= 0f || (int)(destello * 20f) % 2 == 0;
        int fotograma = (int)(reloj * 4f) % dibujos.Length;
        if (forma == Forma.Saltarin) fotograma = enSuelo ? 0 : 1;
        if (forma == Forma.Brincador) fotograma = enSuelo ? 0 : 1;
        dibujo.sprite = dibujos[fotograma];
        dibujo.flipX = (direccion > 0) != miraDerechaDibujo;
        // El dibujo se apoya por abajo en la caja de choque.
        Vector2 centro = posicion + new Vector2(0f, (tamDibujo.y - Tam.y) / 2f - (tamDibujo.x >= 16f ? 2f : 0f));
        // El brincador tiembla mientras se agacha: es el aviso de que va a saltar.
        if (forma == Forma.Brincador && agachado >= 0f)
        {
            centro.x += (int)(agachado / 0.08f) % 2 == 0 ? -1f : 1f;
        }
        transform.position = Piezas.Ajustar(centro, tamDibujo);
    }
}

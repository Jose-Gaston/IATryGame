using System.Collections;  // IEnumerator
using UnityEngine;         // Lo básico de Unity

// Un enemigo de Reino visto desde arriba. Se reciclan dibujos de otros mundos:
// las gominolas, escarabajos y caracoles de Salto, los Error del Laberinto y
// las polillas y escarabajos de Enjambre.
//
// No van siempre a por ti: pasean al azar y solo te persiguen si estás cerca
// o si Reino los "elige" (cuando ninguno te persigue, uno al azar va a por ti).
//
// Tipos:
//   Andante  - pasea y, si te persigue, va derecho hacia ti.
//   Volador  - igual, pero más rápido y haciendo eses.
//   Tirador  - guarda las distancias y te dispara perlas.
//   Cargador - (Reino por oleadas) el caballito troyano: se para, tiembla
//              y embiste en línea recta.
//   Saltador - (oleadas) el brincador: se agacha y salta hacia donde estás.
//   Seta     - (oleadas) no se mueve: se hincha, se pone rosa y suelta un
//              círculo de esporas.
//
// En el modo por oleadas (Oleadas != null) todos van siempre a por ti, tienen
// un "nivel" de color (0 normal, 1 blanco ... 5 dorado) y el daño de cada tajo
// puede ser mayor que 1 (la mejora Filo).
//
// Los "falsos" son las copias del bug de la cueva: medio transparentes y
// verdes; no hacen daño y se rompen al tocarlos.

public class EnemigoReino : MonoBehaviour
{
    public enum Tipo { Andante, Volador, Tirador, Cargador, Saltador, Seta }

    private const float Vision = 70f;          // Si estás más cerca que esto, te persigue.
    private static readonly Color Verde = new Color32(72, 181, 111, 255);

    private Reino reino;
    private SpriteRenderer dibujo;
    private SpriteRenderer sombra;
    private Sprite perla;
    private Vector2 posicion;
    private Vector2 paseo;                     // Dirección del paseo (cero = quieto).
    private float cambiarPaseo;
    private float elegido;                     // Segundos que le quedan yendo a por ti porque lo eligieron.
    private Vector2 empujon;
    private float tiempoEmpujon;
    private float destello;
    private float reloj;
    private float disparo = 1.5f;
    private float vidaFalso = 4f;
    private int vida;
    private int ultimoGolpe = -1;
    private bool dibujoMiraIzquierda;

    // ---- Lo del modo por oleadas
    private float fase;                        // Reloj del ataque del cargador, el saltador y la seta.
    private int estado;                        // 0 normal, 1 avisando, 2 atacando, 3 descansando.
    private Vector2 dirAtaque;                 // Hacia dónde embiste o salta.
    private Vector2 origenSalto, destinoSalto;
    private SpriteRenderer marcaSalto;         // La sombra que dice dónde va a caer el brincador.

    // Lo que ralentiza a todos los enemigos (el reloj de las oleadas). 1 = normal.
    public static float Lento = 1f;

    public Tipo TipoEnemigo { get; private set; }
    public Sprite[] Dibujos { get; private set; }
    public float Velocidad { get; private set; }
    public Color ColorTrozos { get; private set; }
    public bool Falso { get; private set; }
    public bool Saltando { get; private set; }
    public int Nivel { get; set; }             // Color: 0 normal, 1 blanco, 2 verde, 3 azul, 4 lila, 5 dorado.
    public string Clase { get; set; }          // "Slime", "Gominola"... (para partirse, los puntos, etc.)
    public bool Pequeno { get; set; }          // Un slime pequeño (ya no se parte).
    public float Ritmo { get; set; } = 1f;     // >1: dispara y ataca más seguido.
    public Oleadas Oleadas { get; set; }       // null en la historia.
    public Sprite Bala { get; set; }           // Lo que dispara (perla o espora).
    public Vector2 Posicion => posicion;
    public Vector2 Tam { get; } = new Vector2(10f, 6f);
    // ¿Va a por ti ahora mismo?
    public bool Persigue => !Saltando && (Oleadas != null || elegido > 0f || Vector2.Distance(posicion, reino.Jugador.Posicion) < Vision);

    public void Preparar(Reino r, Tipo tipo, Sprite[] dibujos, Vector2 pos, int vidas, float vel, Color color, bool falso, Sprite bala)
    {
        reino = r;
        TipoEnemigo = tipo;
        Dibujos = dibujos;
        posicion = pos;
        vida = vidas;
        Velocidad = vel;
        ColorTrozos = color;
        Falso = falso;
        perla = bala;
        // El caracol de Salto mira a la izquierda en su dibujo; los demás, a la derecha.
        dibujoMiraIzquierda = tipo == Tipo.Tirador;
        Bala = bala;
        reloj = Random.value;

        sombra = Piezas.Crear(reino.Cuadrado, new Color(0.08f, 0.06f, 0.12f, 0.3f), 0, transform, "Sombra");
        dibujo = Piezas.Crear(dibujos[0], Color.white, 0, transform, "Dibujo");
        if (falso)
        {
            dibujo.color = new Color(0.55f, 1f, 0.7f, 0.5f);
            elegido = 99f;   // Las copias van directas a por ti.
        }
        Dibujar();
    }

    // Reino lo elige para ir a por ti un rato.
    public void Elegir()
    {
        elegido = 6f;
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        reloj += dt;
        if (destello > 0f) destello -= dt;
        if (elegido > 0f && !Falso) elegido -= dt;

        if (reino.Jugando && !Saltando)
        {
            Mover(dt);
            Tocar();
        }
        if (Falso)
        {
            vidaFalso -= dt;
            if (vidaFalso <= 0f)
            {
                reino.EnemigoVencido(this);
                return;
            }
        }
        Dibujar();
    }

    private void Mover(float dt)
    {
        Vector2 yo = reino.Jugador.Posicion;
        Vector2 hacia = yo - posicion;
        float distancia = hacia.magnitude;
        Vector2 dir = distancia > 0.01f ? hacia / distancia : Vector2.zero;
        Vector2 vel;

        if (tiempoEmpujon > 0f)
        {
            tiempoEmpujon -= dt;
            vel = empujon;
        }
        else if (TipoEnemigo == Tipo.Cargador || TipoEnemigo == Tipo.Saltador || TipoEnemigo == Tipo.Seta)
        {
            vel = AtaqueEspecial(dt, dir, distancia);
        }
        else if (Persigue)
        {
            if (TipoEnemigo == Tipo.Tirador)
            {
                // Se aleja si estás muy cerca, se acerca si estás lejos, y dispara.
                if (distancia < 55f) vel = -dir * Velocidad;
                else if (distancia > 95f) vel = dir * Velocidad;
                else vel = new Vector2(-dir.y, dir.x) * Velocidad * 0.4f * Mathf.Sign(Mathf.Sin(reloj));
                disparo -= dt * Ritmo;
                if (disparo <= 0f)
                {
                    disparo = 1.8f;
                    reino.Disparar(posicion + new Vector2(0f, 5f), dir * 90f, Bala);
                }
            }
            else if (TipoEnemigo == Tipo.Volador)
            {
                // Hace eses: a la dirección hacia ti le suma un poco de lado a lado.
                Vector2 lado = new Vector2(-dir.y, dir.x) * Mathf.Sin(reloj * 6f) * 0.8f;
                vel = (dir + lado).normalized * Velocidad;
            }
            else
            {
                vel = dir * Velocidad;
            }
        }
        else
        {
            // Pasea: cada poco cambia de dirección o se para.
            cambiarPaseo -= dt;
            if (cambiarPaseo <= 0f)
            {
                cambiarPaseo = Random.Range(1f, 2.5f);
                paseo = Random.value < 0.3f ? Vector2.zero : Random.insideUnitCircle.normalized;
            }
            vel = paseo * Velocidad * 0.5f;
        }

        posicion = reino.Mover(posicion, Tam, vel * Lento * dt, out bool choco);
        if (choco && TipoEnemigo == Tipo.Cargador && estado == 2)
        {
            // La embestida acaba contra la pared.
            estado = 3;
            fase = 0f;
            reino.Temblar(0.08f);
        }
        if (choco)
        {
            // Si se choca paseando, busca otra dirección.
            cambiarPaseo = 0f;
        }
        if (Mathf.Abs(vel.x) > 1f)
        {
            dibujo.flipX = (vel.x < 0f) != dibujoMiraIzquierda;
        }
    }

    // ¿Te está tocando?
    private void Tocar()
    {
        CuboReino j = reino.Jugador;
        if (TipoEnemigo == Tipo.Saltador && estado == 2)
        {
            return;   // En el aire no te toca: te da al caer.
        }
        if (!Piezas.Choca(posicion, Tam + new Vector2(2f, 4f), j.Posicion, j.Tam))
        {
            return;
        }
        if (Falso)
        {
            // Las copias falsas se rompen sin hacer daño.
            reino.EnemigoVencido(this);
            return;
        }
        if (!j.Inmune)
        {
            j.Golpe(posicion);
            elegido = 0f;   // Ya te ha dado: deja que otro te elija.
        }
    }

    // Le ha dado un tajo. "golpe" evita que el mismo tajo le dé dos veces.
    public void Herir(Vector2 desde, int golpe, int dano = 1)
    {
        if (golpe == ultimoGolpe || Saltando)
        {
            return;
        }
        ultimoGolpe = golpe;
        if (Falso)
        {
            reino.EnemigoVencido(this);
            return;
        }
        vida -= dano;
        destello = 0.2f;
        Vector2 lejos = posicion - desde;
        // La seta no se mueve, y al cargador lanzado no lo paras de un tajo.
        if (TipoEnemigo != Tipo.Seta && !(TipoEnemigo == Tipo.Cargador && estado == 2))
        {
            empujon = (lejos.sqrMagnitude > 0.01f ? lejos.normalized : Vector2.up) * (Nivel >= 4 ? 90f : 160f);
            tiempoEmpujon = 0.14f;
        }
        if (vida <= 0)
        {
            reino.EnemigoVencido(this);
        }
    }

    // El bug de la cueva: parpadea en verde, un cuadrado marca dónde va a
    // aparecer y, al segundo, salta allí.
    public void SaltarA(Vector2 destino, Sprite aviso)
    {
        StartCoroutine(Saltar(destino, aviso));
    }

    private IEnumerator Saltar(Vector2 destino, Sprite aviso)
    {
        Saltando = true;
        SpriteRenderer marca = Piezas.Crear(aviso, Color.white, 40, transform.parent, "Aviso");
        marca.transform.position = Piezas.Ajustar(destino + new Vector2(0f, 4f), new Vector2(16f, 16f));
        for (float t = 0f; t < 1f; t += Time.deltaTime)
        {
            bool verde = (int)(t * 10f) % 2 == 0;
            dibujo.color = verde ? Verde : Color.white;
            marca.enabled = verde;
            yield return null;
        }
        reino.Trocitos(posicion + new Vector2(0f, 5f), Verde, 6);
        posicion = destino;
        dibujo.color = Color.white;
        Destroy(marca.gameObject);
        reino.Trocitos(posicion + new Vector2(0f, 5f), Verde, 6);
        Saltando = false;
    }

    // ------------------------------------------------------------ ataques de las oleadas

    // El cargador, el saltador y la seta: cada uno con su aviso antes de atacar.
    // Devuelve la velocidad de este fotograma.
    private Vector2 AtaqueEspecial(float dt, Vector2 dir, float distancia)
    {
        fase += dt * (estado == 0 ? Ritmo : 1f);
        switch (TipoEnemigo)
        {
            case Tipo.Cargador:
                if (estado == 0)
                {
                    // Se acerca despacio; cerca y tras un rato, avisa.
                    if (distancia < 130f && fase > 1.2f) { estado = 1; fase = 0f; dirAtaque = dir; }
                    return dir * Velocidad * 0.6f;
                }
                if (estado == 1)
                {
                    dirAtaque = dir;   // Apunta mientras tiembla...
                    if (fase > 0.55f) { estado = 2; fase = 0f; }
                    return Vector2.zero;
                }
                if (estado == 2)
                {
                    if (fase > 0.7f) { estado = 3; fase = 0f; }
                    return dirAtaque * Velocidad * 6f;   // ...y sale disparado en línea recta.
                }
                if (fase > 0.8f) { estado = 0; fase = 0f; }
                return Vector2.zero;

            case Tipo.Saltador:
                if (estado == 0)
                {
                    if (distancia < 110f && fase > 1f) { estado = 1; fase = 0f; }
                    return dir * Velocidad * 0.7f;
                }
                if (estado == 1)
                {
                    if (fase > 0.45f)
                    {
                        // Salta a donde estás ahora; una sombra marca dónde caerá.
                        estado = 2; fase = 0f;
                        origenSalto = posicion;
                        destinoSalto = reino.Jugador.Posicion;
                        marcaSalto = Piezas.Crear(reino.Cuadrado, new Color(0.9f, 0.3f, 0.25f, 0.5f), 32, transform.parent, "Sombra salto");
                        Piezas.Rectangulo(marcaSalto, destinoSalto, new Vector2(14f, 4f));
                    }
                    return Vector2.zero;
                }
                if (estado == 2)
                {
                    float k = Mathf.Clamp01(fase / 0.5f);
                    Vector2 nueva = Vector2.Lerp(origenSalto, destinoSalto, k);
                    posicion = reino.Mover(posicion, Tam, nueva - posicion, out _);
                    if (k >= 1f)
                    {
                        estado = 3; fase = 0f;
                        if (marcaSalto != null) Destroy(marcaSalto.gameObject);
                        reino.Trocitos(posicion, ColorTrozos, 4);
                        CuboReino j = reino.Jugador;
                        if (Piezas.Choca(posicion, new Vector2(18f, 10f), j.Posicion, j.Tam))
                        {
                            j.Golpe(posicion);
                        }
                    }
                    return Vector2.zero;
                }
                if (fase > 0.6f) { estado = 0; fase = 0f; }
                return Vector2.zero;

            default:   // La seta
                if (estado == 0 && fase > 2.2f) { estado = 1; fase = 0f; }
                else if (estado == 1 && fase > 0.8f)
                {
                    // ¡Pum! Un círculo de esporas (más cuanto más fuerte es).
                    estado = 2; fase = 0f;
                    int n = 8 + Nivel * 2;
                    float giro = Random.value * Mathf.PI;
                    for (int k = 0; k < n; k++)
                    {
                        float a = giro + k * Mathf.PI * 2f / n;
                        reino.Disparar(posicion + new Vector2(0f, 6f), new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 62f, Bala);
                    }
                    Sonido.Efecto("Disparo", 0.6f, 0.7f);
                }
                else if (estado == 2 && fase > 0.3f) { estado = 0; fase = Random.value * 0.6f; }
                return Vector2.zero;
        }
    }

    private void OnDestroy()
    {
        if (marcaSalto != null)
        {
            Destroy(marcaSalto.gameObject);
        }
    }

    private void Dibujar()
    {
        int fotograma = (int)(reloj / 0.2f) % Mathf.Min(2, Dibujos.Length);
        if (TipoEnemigo == Tipo.Seta)
        {
            // 0 normal, 1 hinchada y rosa (aviso), 2 soltando esporas.
            fotograma = estado == 1 ? 1 : (estado == 2 ? Mathf.Min(2, Dibujos.Length - 1) : 0);
        }
        else if (TipoEnemigo == Tipo.Saltador && estado == 1)
        {
            fotograma = 1;   // Agachado antes de saltar.
        }
        dibujo.sprite = Dibujos[fotograma];
        Vector2 tam = dibujo.sprite.rect.size;

        // Los voladores van un poco por encima de su sombra.
        float altura = TipoEnemigo == Tipo.Volador ? 6f + Mathf.Round(Mathf.Sin(reloj * 4f) * 2f) : 0f;
        if (TipoEnemigo == Tipo.Saltador && estado == 2)
        {
            altura = Mathf.Round(Mathf.Sin(Mathf.Clamp01(fase / 0.5f) * Mathf.PI) * 26f);
        }
        // El cargador tiembla mientras avisa.
        Vector2 temblor = TipoEnemigo == Tipo.Cargador && estado == 1 ? new Vector2((int)(reloj * 30f) % 2 == 0 ? -1f : 1f, 0f) : Vector2.zero;
        dibujo.transform.position = Piezas.Ajustar(posicion + temblor + new Vector2(0f, -3f + tam.y / 2f + altura), tam);
        Piezas.Rectangulo(sombra, posicion + new Vector2(0f, -2f), new Vector2(tam.x - 2f, 2f));

        int orden = Reino.Orden(posicion.y);
        dibujo.sortingOrder = orden;
        sombra.sortingOrder = 30;

        if (!Falso && !Saltando)
        {
            bool aviso = TipoEnemigo == Tipo.Cargador && estado == 1 && (int)(reloj * 12f) % 2 == 0;
            dibujo.color = (destello > 0f && (int)(destello * 20f) % 2 == 0) || aviso ? new Color(1f, 0.45f, 0.45f) : Color.white;
        }
    }
}

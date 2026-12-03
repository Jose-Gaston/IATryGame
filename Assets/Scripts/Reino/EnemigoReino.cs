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
//
// Los "falsos" son las copias del bug de la cueva: medio transparentes y
// verdes; no hacen daño y se rompen al tocarlos.

public class EnemigoReino : MonoBehaviour
{
    public enum Tipo { Andante, Volador, Tirador }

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

    public Tipo TipoEnemigo { get; private set; }
    public Sprite[] Dibujos { get; private set; }
    public float Velocidad { get; private set; }
    public Color ColorTrozos { get; private set; }
    public bool Falso { get; private set; }
    public bool Saltando { get; private set; }
    public Vector2 Posicion => posicion;
    public Vector2 Tam { get; } = new Vector2(10f, 6f);
    // ¿Va a por ti ahora mismo?
    public bool Persigue => !Saltando && (elegido > 0f || Vector2.Distance(posicion, reino.Jugador.Posicion) < Vision);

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
        else if (Persigue)
        {
            if (TipoEnemigo == Tipo.Tirador)
            {
                // Se aleja si estás muy cerca, se acerca si estás lejos, y dispara.
                if (distancia < 55f) vel = -dir * Velocidad;
                else if (distancia > 95f) vel = dir * Velocidad;
                else vel = new Vector2(-dir.y, dir.x) * Velocidad * 0.4f * Mathf.Sign(Mathf.Sin(reloj));
                disparo -= dt;
                if (disparo <= 0f)
                {
                    disparo = 1.8f;
                    reino.Disparar(posicion + new Vector2(0f, 5f), dir * 90f);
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

        posicion = reino.Mover(posicion, Tam, vel * dt, out bool choco);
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
    public void Herir(Vector2 desde, int golpe)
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
        vida--;
        destello = 0.2f;
        Vector2 lejos = posicion - desde;
        empujon = (lejos.sqrMagnitude > 0.01f ? lejos.normalized : Vector2.up) * 160f;
        tiempoEmpujon = 0.14f;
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

    private void Dibujar()
    {
        int fotograma = (int)(reloj / 0.2f) % Dibujos.Length;
        dibujo.sprite = Dibujos[fotograma];
        Vector2 tam = dibujo.sprite.rect.size;

        // Los voladores van un poco por encima de su sombra.
        float altura = TipoEnemigo == Tipo.Volador ? 6f + Mathf.Round(Mathf.Sin(reloj * 4f) * 2f) : 0f;
        dibujo.transform.position = Piezas.Ajustar(posicion + new Vector2(0f, -3f + tam.y / 2f + altura), tam);
        Piezas.Rectangulo(sombra, posicion + new Vector2(0f, -2f), new Vector2(tam.x - 2f, 2f));

        int orden = Reino.Orden(posicion.y);
        dibujo.sortingOrder = orden;
        sombra.sortingOrder = 30;

        if (!Falso && !Saltando)
        {
            dibujo.color = destello > 0f && (int)(destello * 20f) % 2 == 0 ? new Color(1f, 0.45f, 0.45f) : Color.white;
        }
    }
}

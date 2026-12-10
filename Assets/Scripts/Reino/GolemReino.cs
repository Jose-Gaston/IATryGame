using System.Collections;              // IEnumerator
using System.Collections.Generic;      // List
using UnityEngine;                     // Lo básico de Unity

// El miniboss de Reino: un gólem de piedra con musgo, el guardián de la cueva.
//
// Anda despacio hacia ti y ataca. Cada ataque se marca antes en el suelo,
// en rojo, para que te dé tiempo a apartarte:
//   - Pisotón:   un círculo alrededor del gólem. Salta y cae.
//   - Embestida: una línea hacia ti. Corre por ella hasta chocar.
//   - Piedras:   tres círculos pequeños donde estás. Caen piedras del techo.
// Se le pega con la espada en cualquier momento.
//
// Con media vida le entran los bugs: se pone verde, las marcas parpadean en
// verde y alguna es falsa, salta de sitio antes de atacar, su dibujo se
// descoloca a ratos y a su lado aparece una copia falsa.

public class GolemReino : MonoBehaviour
{
    private static readonly Color Rojo = new Color32(232, 88, 74, 255);
    private static readonly Color Verde = new Color32(72, 181, 111, 255);
    private static readonly Color VerdeClaro = new Color32(159, 232, 184, 255);
    private int VidaMaxima = 14;          // En las oleadas cambia según la vuelta.

    private Reino reino;
    private Sprite[] normal, conBug;
    private Sprite marcaGrande, marcaPiedra, piedra;
    private SpriteRenderer dibujo;
    private SpriteRenderer sombra;
    private SpriteRenderer copia;          // La copia falsa del bug.
    private SpriteRenderer barraFondo, barra;
    private Vector2 posicion;
    private Vector2 desplazamientoBug;     // El dibujo se descoloca un momento.
    private float salto;                   // Cuánto se levanta del suelo (pisotón).
    private float destello;
    private float invulnerable;
    private float reloj;
    private int vida = 14;
    private int ultimoGolpe = -1;
    private bool bug;
    private bool corriendo;                // En la embestida hace daño al tocarte.
    private bool despierto;
    private float aturdido;                // Segundos que le quedan aturdido tras la embestida.
    private Coroutine pelea;
    private readonly List<GameObject> marcas = new List<GameObject>();

    // Su "pie": la caja con la que choca con las paredes y contigo.
    private static readonly Vector2 Tam = new Vector2(60f, 16f);

    public Vector2 Posicion => posicion;

    public void Preparar(Reino r, Sprite[] n, Sprite[] b, Sprite mg, Sprite mp, Sprite p, Vector2 pos, int vidaMaxima = 14)
    {
        VidaMaxima = vidaMaxima;
        vida = vidaMaxima;
        reino = r;
        normal = n;
        conBug = b;
        marcaGrande = mg;
        marcaPiedra = mp;
        piedra = p;
        posicion = pos;

        sombra = Piezas.Crear(reino.Cuadrado, new Color(0.08f, 0.06f, 0.12f, 0.35f), 30, transform, "Sombra");
        dibujo = Piezas.Crear(normal[0], new Color(0.7f, 0.7f, 0.75f), 0, transform, "Dibujo");
        copia = Piezas.Crear(conBug[0], new Color(0.5f, 1f, 0.7f, 0.35f), 0, transform, "Copia");
        copia.enabled = false;

        // La barra de vida, abajo del todo (la cámara no se mueve).
        barraFondo = Piezas.Crear(reino.Cuadrado, new Color32(27, 26, 32, 255), 400, transform, "BarraFondo");
        barra = Piezas.Crear(reino.Cuadrado, Rojo, 401, transform, "Barra");
        Piezas.Rectangulo(barraFondo, new Vector2(0f, -135f + 14f), new Vector2(202f, 8f));
        Barra();
        Dibujar();
    }

    // Reino lo despierta cuando terminan de hablar el virus y el protagonista.
    public void Empezar()
    {
        // En el reto del jefe final, los bugs están ahí desde el principio
        // y tiene algo menos de vida (para que el reto no sea eterno).
        if (Reto.En(6) && !bug)
        {
            bug = true;
            vida = 10;
            Barra();
        }
        despierto = true;
        dibujo.color = Color.white;
        pelea = StartCoroutine(Pelear());
        StartCoroutine(Fallos());
    }

    // ------------------------------------------------------------ la pelea

    private IEnumerator Pelear()
    {
        int anterior = -1;
        while (vida > 0)
        {
            // Anda un rato hacia ti.
            for (float t = 0f; t < 1.4f; t += Time.deltaTime)
            {
                Andar(22f);
                yield return null;
            }

            // Con bugs, a veces salta a otro sitio antes de atacar.
            // En el reto salta siempre: teletransporte y ataque marcado a la vez.
            if (bug && (Reto.En(6) || Random.value < 0.5f))
            {
                yield return Teletransporte();
            }

            // Elige un ataque distinto al anterior.
            int ataque;
            do { ataque = Random.Range(0, 3); } while (ataque == anterior);
            anterior = ataque;
            if (ataque == 0) yield return Pisoton();
            else if (ataque == 1) yield return Embestida();
            else yield return Piedras();

            yield return new WaitForSeconds(bug ? 0.4f : 0.7f);
        }
    }

    private void Andar(float vel)
    {
        if (!reino.Jugando)
        {
            return;
        }
        Vector2 hacia = reino.Jugador.Posicion - posicion;
        if (hacia.magnitude > 30f)
        {
            posicion = reino.Mover(posicion, Tam, hacia.normalized * vel * Time.deltaTime, out _);
            reloj += Time.deltaTime;
        }
    }

    private IEnumerator Pisoton()
    {
        float aviso = bug ? 0.75f : 1f;
        SpriteRenderer m = Marca(marcaGrande, posicion);
        // Con bugs hay otra marca igual, pero falsa, cerca de ti.
        SpriteRenderer falsa = bug ? Marca(marcaGrande, Cerca(reino.Jugador.Posicion, 40f)) : null;

        // Se agacha... y salta.
        for (float t = 0f; t < aviso; t += Time.deltaTime)
        {
            salto = Mathf.Sin(t / aviso * Mathf.PI) * 14f;
            Parpadear(m, t); Parpadear(falsa, t);
            yield return null;
        }
        salto = 0f;
        reino.Temblar(0.25f);
        reino.Trocitos(posicion + new Vector2(-30f, 0f), new Color32(168, 173, 190, 255), 5);
        reino.Trocitos(posicion + new Vector2(30f, 0f), new Color32(168, 173, 190, 255), 5);

        // ¿Estabas dentro del círculo?
        Vector2 d = reino.Jugador.Posicion - posicion;
        if ((d.x / 48f) * (d.x / 48f) + (d.y / 22f) * (d.y / 22f) <= 1f)
        {
            reino.Jugador.Golpe(posicion);
        }
        QuitarMarcas();
    }

    private IEnumerator Embestida()
    {
        Vector2 dir = (reino.Jugador.Posicion - posicion).normalized;
        if (dir.sqrMagnitude < 0.01f) dir = Vector2.down;

        // La línea de rayas por donde va a correr.
        for (int k = 1; k <= 10; k++)
        {
            SpriteRenderer raya = Piezas.Crear(reino.Cuadrado, bug ? Verde : Rojo, 35, transform, "Raya");
            Piezas.Rectangulo(raya, posicion + dir * (20f + k * 18f), new Vector2(6f, 3f));
            marcas.Add(raya.gameObject);
        }
        float aviso = bug ? 0.7f : 0.9f;
        for (float t = 0f; t < aviso; t += Time.deltaTime)
        {
            // Tiembla en el sitio antes de salir.
            desplazamientoBug = new Vector2(Random.Range(-1, 2), 0f);
            foreach (GameObject g in marcas) Parpadear(g.GetComponent<SpriteRenderer>(), t);
            yield return null;
        }
        desplazamientoBug = Vector2.zero;
        QuitarMarcas();

        // ¡A correr! Hasta chocar o recorrer 220 píxeles.
        corriendo = true;
        float recorrido = 0f;
        while (recorrido < 220f)
        {
            float paso = 240f * Time.deltaTime;
            posicion = reino.Mover(posicion, Tam, dir * paso, out bool choco);
            recorrido += paso;
            reloj += Time.deltaTime * 2f;
            if (choco)
            {
                reino.Temblar(0.3f);
                reino.Trocitos(posicion + dir * 30f, new Color32(168, 173, 190, 255), 8);
                break;
            }
            yield return null;
        }
        corriendo = false;

        // Se queda un momento aturdido: es el mejor momento para pegarle.
        aturdido = 1f;
        yield return new WaitForSeconds(1f);
    }

    private IEnumerator Piedras()
    {
        Vector2 yo = reino.Jugador.Posicion;
        List<Vector2> sitios = new List<Vector2> { yo, yo + new Vector2(-30f, 14f), yo + new Vector2(28f, -12f) };
        int falsas = 0;
        if (bug)
        {
            // Con bugs hay dos más, y esas dos son falsas.
            sitios.Add(yo + new Vector2(-34f, -16f));
            sitios.Add(yo + new Vector2(32f, 16f));
            falsas = 2;
        }
        List<SpriteRenderer> ms = new List<SpriteRenderer>();
        foreach (Vector2 s in sitios)
        {
            ms.Add(Marca(marcaPiedra, s));
        }

        // Golpea el suelo con los brazos (para que se vea que es él).
        reino.Temblar(0.15f);
        float aviso = bug ? 0.8f : 1f;
        for (float t = 0f; t < aviso; t += Time.deltaTime)
        {
            foreach (SpriteRenderer m in ms) Parpadear(m, t);
            yield return null;
        }

        // Caen las piedras (en las falsas, la piedra se deshace en verde antes de llegar).
        List<SpriteRenderer> caen = new List<SpriteRenderer>();
        foreach (Vector2 s in sitios)
        {
            caen.Add(Piezas.Crear(piedra, Color.white, 395, transform, "Piedra"));
        }
        for (float t = 0f; t < 0.35f; t += Time.deltaTime)
        {
            for (int i = 0; i < sitios.Count; i++)
            {
                caen[i].transform.position = Piezas.Ajustar(sitios[i] + new Vector2(0f, 130f * (1f - t / 0.35f) + 4f), new Vector2(14f, 10f));
            }
            yield return null;
        }
        for (int i = 0; i < sitios.Count; i++)
        {
            bool falsa = i >= sitios.Count - falsas;
            reino.Trocitos(sitios[i], falsa ? Verde : new Color32(122, 127, 146, 255), 6);
            Destroy(caen[i].gameObject);
            Vector2 d = reino.Jugador.Posicion - sitios[i];
            if (!falsa && (d.x / 14f) * (d.x / 14f) + (d.y / 8f) * (d.y / 8f) <= 1f)
            {
                reino.Jugador.Golpe(sitios[i]);
            }
        }
        reino.Temblar(0.12f);
        QuitarMarcas();
    }

    // Con bugs: parpadea, una marca verde dice dónde aparece y salta allí.
    private IEnumerator Teletransporte()
    {
        Vector2 destino = posicion;
        for (int i = 0; i < 20; i++)
        {
            Vector2 p = Reino.Img(Random.Range(110f, 370f), Random.Range(90f, 200f));
            if (!reino.Choca(p, Tam) && Vector2.Distance(p, reino.Jugador.Posicion) > 80f)
            {
                destino = p;
                break;
            }
        }
        SpriteRenderer m = Marca(marcaGrande, destino);
        m.color = VerdeClaro;
        for (float t = 0f; t < 0.6f; t += Time.deltaTime)
        {
            dibujo.enabled = (int)(t * 14f) % 2 == 0;
            m.enabled = !dibujo.enabled;
            yield return null;
        }
        reino.Trocitos(posicion + new Vector2(0f, 30f), Verde, 10);
        posicion = destino;
        dibujo.enabled = true;
        reino.Trocitos(posicion + new Vector2(0f, 30f), Verde, 10);
        QuitarMarcas();
    }

    // Los fallos de dibujo que tiene con bugs: se descoloca y aparece su copia.
    private IEnumerator Fallos()
    {
        while (vida > 0)
        {
            yield return new WaitForSeconds(Random.Range(0.5f, 1.2f));
            if (!bug)
            {
                continue;
            }
            desplazamientoBug = new Vector2(Random.Range(-5, 6), 0f);
            if (Random.value < 0.4f)
            {
                // La copia falsa aparece un momento a su lado.
                copia.enabled = true;
                copia.transform.position = Piezas.Ajustar(posicion + new Vector2(Random.value < 0.5f ? -110f : 110f, 36f), copia.sprite.rect.size);
                copia.sortingOrder = Reino.Orden(posicion.y) - 1;
            }
            yield return new WaitForSeconds(0.08f);
            desplazamientoBug = Vector2.zero;
            yield return new WaitForSeconds(0.4f);
            copia.enabled = false;
        }
    }

    // ------------------------------------------------------------ marcas

    private SpriteRenderer Marca(Sprite s, Vector2 centro)
    {
        SpriteRenderer m = Piezas.Crear(s, bug ? Verde : Rojo, 35, transform, "Marca");
        m.transform.position = Piezas.Ajustar(centro, s.rect.size);
        marcas.Add(m.gameObject);
        return m;
    }

    // Con bugs las marcas parpadean entre dos verdes; si no, solo laten.
    private void Parpadear(SpriteRenderer m, float t)
    {
        if (m == null)
        {
            return;
        }
        Color baseColor = bug ? ((int)(t * 12f) % 2 == 0 ? Verde : VerdeClaro) : Rojo;
        baseColor.a = 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(t * 10f));
        m.color = baseColor;
    }

    private void QuitarMarcas()
    {
        foreach (GameObject g in marcas)
        {
            Destroy(g);
        }
        marcas.Clear();
    }

    private Vector2 Cerca(Vector2 p, float distancia)
    {
        return p + Random.insideUnitCircle.normalized * distancia;
    }

    // ------------------------------------------------------------ golpes

    // Reino lo llama durante cada tajo.
    public void Herir(Vector2 centro, Vector2 tam, int golpe, int dano = 1)
    {
        if (!despierto || vida <= 0 || golpe == ultimoGolpe || invulnerable > 0f)
        {
            return;
        }
        if (!Piezas.Choca(centro, tam, posicion + new Vector2(0f, 28f), new Vector2(64f, 56f)))
        {
            return;
        }
        ultimoGolpe = golpe;
        vida -= dano;
        destello = 0.2f;
        invulnerable = 0.3f;
        reino.Trocitos(centro, new Color32(168, 173, 190, 255), 5);
        Barra();

        if (!bug && vida <= VidaMaxima / 2)
        {
            bug = true;
            reino.Trocitos(posicion + new Vector2(0f, 40f), Verde, 16);
        }
        if (vida <= 0)
        {
            StartCoroutine(Romperse());
        }
    }

    private IEnumerator Romperse()
    {
        if (pelea != null)
        {
            StopCoroutine(pelea);
        }
        corriendo = false;
        QuitarMarcas();
        copia.enabled = false;
        // Tiembla, y se deshace en trozos de piedra y de musgo.
        for (float t = 0f; t < 1.2f; t += Time.deltaTime)
        {
            desplazamientoBug = new Vector2(Random.Range(-2, 3), Random.Range(-1, 2));
            if (Random.value < 0.15f)
            {
                reino.Trocitos(posicion + new Vector2(Random.Range(-30f, 30f), Random.Range(10f, 60f)), Random.value < 0.5f ? Verde : new Color32(122, 127, 146, 255), 4);
            }
            yield return null;
        }
        reino.Temblar(0.4f);
        for (int k = 0; k < 6; k++)
        {
            reino.Trocitos(posicion + new Vector2(Random.Range(-36f, 36f), Random.Range(0f, 60f)), k % 2 == 0 ? new Color32(122, 127, 146, 255) : new Color32(79, 179, 80, 255), 10);
        }
        dibujo.enabled = false;
        sombra.enabled = false;
        barra.enabled = false;
        barraFondo.enabled = false;
        reino.JefeVencido();
    }

    private void Barra()
    {
        float ancho = 200f * Mathf.Max(0, vida) / VidaMaxima;
        barra.color = bug ? Verde : Rojo;
        Piezas.Rectangulo(barra, new Vector2(-100f + ancho / 2f, -135f + 14f), new Vector2(Mathf.Max(ancho, 0.01f), 6f));
        barra.enabled = vida > 0;
    }

    // ------------------------------------------------------------ cada fotograma

    private void Update()
    {
        float dt = Time.deltaTime;
        if (destello > 0f) destello -= dt;
        if (invulnerable > 0f) invulnerable -= dt;
        if (aturdido > 0f) aturdido -= dt;

        // Tocarle no hace daño: solo hacen daño sus ataques. La embestida es un
        // ataque, así que mientras corre sí te da si te pilla.
        if (despierto && vida > 0 && reino.Jugando && corriendo)
        {
            CuboReino j = reino.Jugador;
            if (Piezas.Choca(posicion, Tam + new Vector2(6f, 6f), j.Posicion, j.Tam))
            {
                j.Golpe(posicion);
            }
        }
        Dibujar();
    }

    private void Dibujar()
    {
        Sprite[] s = bug ? conBug : normal;
        dibujo.sprite = s[(int)(reloj / 0.3f) % 2];
        Vector2 tam = dibujo.sprite.rect.size;
        dibujo.transform.position = Piezas.Ajustar(posicion + new Vector2(0f, 36f + Mathf.Round(salto)) + desplazamientoBug, tam);
        dibujo.sortingOrder = Reino.Orden(posicion.y);
        if (!despierto)
        {
            dibujo.color = new Color(0.7f, 0.7f, 0.75f);        // Dormido: más apagado.
        }
        else if (destello > 0f)
        {
            dibujo.color = (int)(destello * 20f) % 2 == 0 ? new Color(1f, 0.5f, 0.5f) : Color.white;
        }
        else if (aturdido > 0f)
        {
            dibujo.color = (int)(aturdido * 8f) % 2 == 0 ? new Color(0.75f, 0.75f, 0.8f) : Color.white;
        }
        else
        {
            dibujo.color = Color.white;
        }
        float ancho = 70f - salto;
        Piezas.Rectangulo(sombra, posicion + new Vector2(0f, -2f), new Vector2(Mathf.Round(ancho), 8f));
    }
}

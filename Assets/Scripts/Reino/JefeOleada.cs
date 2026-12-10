using System.Collections;              // IEnumerator, para las corrutinas
using System.Collections.Generic;      // List
using UnityEngine;                     // Lo básico de Unity

// Los jefes nuevos de Reino por oleadas (el gólem es el de siempre, GolemReino):
//   - Rey Slime:        da saltitos hacia ti y luego un salto enorme que cae
//                       donde estabas (con aviso). Al caer y al recibir golpes
//                       suelta slimes pequeños.
//   - Espantapájaros:   clavado en el prado. Llama cuervos que cruzan la
//                       pantalla en línea (con aviso), gira con los brazos
//                       (un círculo que hace daño) y cambia de sitio.
//   - Caballo de Troya: embiste de pared a pared (con aviso) y abre la
//                       trampilla: salen enemigos.
//   - Seta Madre:       se hincha y enciende un aura de esporas que hace daño
//                       si estás dentro. Mientras el aura está encendida no le
//                       haces nada: se le pega cuando se apaga. Además planta
//                       setas pequeñas poco a poco.
//
// Todos avisan antes de cada ataque (marca roja en el suelo, rayas o
// parpadeo) para que dé tiempo a apartarse o a rodar. Cuanto más alto es su
// "nivel" (el color: blanco, verde, azul, lila, dorado), más vida tienen, más
// rápido atacan y más gruesa es su aura.
//
// Los dibujos son pequeños, así que se ven al doble de tamaño (Escala = 2).

public class JefeOleada : MonoBehaviour
{
    public enum Tipo { ReySlime, Espantapajaros, Caballo, Seta }

    private static readonly Color Rojo = new Color32(232, 88, 74, 255);
    private static readonly Color VerdeEspora = new Color32(111, 214, 176, 255);
    private const float Escala = 2f;

    private Reino reino;
    private Oleadas oleadas;
    private Tipo tipo;
    private Sprite[] dibujos;
    private SpriteRenderer dibujo, sombra, barraFondo, barra;
    private readonly List<SpriteRenderer> aura = new List<SpriteRenderer>();
    private readonly List<GameObject> marcas = new List<GameObject>();
    private Vector2 posicion;
    private float altura;                 // Cuánto se levanta del suelo (los saltos).
    private float destello, invulnerable, reloj, giro;
    private int vida, vidaMaxima, ultimoGolpe = -1;
    private int nivel;                    // Color: 0 normal ... 5 dorado.
    private float ritmo;                  // >1: ataca más seguido y avisa menos.
    private int fotograma;
    private bool corriendo;               // El caballo embistiendo: te da si te toca.
    private bool auraEncendida;           // La seta con el aura de esporas.
    private float radioGiro;              // El espantapájaros girando: radio que hace daño.
    private Color colorAura;
    private int slimesSoltados;           // El rey slime suelta uno cada 15 % de vida.

    public Vector2 Posicion => posicion;
    public string Nombre { get; private set; }
    // Su caja para recibir golpes (el cuerpo, que se ve al doble).
    private Vector2 Cuerpo => tipo == Tipo.Espantapajaros ? new Vector2(40f, 80f) : new Vector2(70f, 56f);

    public void Preparar(Reino r, Oleadas o, Tipo t, Sprite[] fotogramas, Vector2 pos, int vidaTotal, int nivelColor, float ritmoAtaque, Color colorDelAura, string nombre)
    {
        reino = r;
        oleadas = o;
        tipo = t;
        dibujos = fotogramas;
        posicion = pos;
        vida = vidaMaxima = vidaTotal;
        nivel = nivelColor;
        ritmo = ritmoAtaque;
        colorAura = colorDelAura;
        Nombre = nombre;

        sombra = Piezas.Crear(reino.Cuadrado, new Color(0.08f, 0.06f, 0.12f, 0.35f), 30, transform, "Sombra");
        dibujo = Piezas.Crear(dibujos[0], Color.white, 0, transform, "Dibujo");
        dibujo.transform.localScale = new Vector3(Escala, Escala, 1f);

        // El aura del nivel: un anillo de puntitos que gira, más gruesa cuanto
        // más fuerte es. Al nivel 0 (su color de siempre) no lleva.
        // La seta siempre lleva puntos: los usa para su aura de esporas.
        int puntos = nivel > 0 ? 40 + nivel * 8 : (tipo == Tipo.Seta ? 40 : 0);
        for (int i = 0; i < puntos; i++)
        {
            aura.Add(Piezas.Crear(reino.Cuadrado, colorAura, 29, transform, "Aura"));
        }

        barraFondo = Piezas.Crear(reino.Cuadrado, new Color32(27, 26, 32, 255), 400, transform, "BarraFondo");
        barra = Piezas.Crear(reino.Cuadrado, Rojo, 401, transform, "Barra");
        Piezas.Rectangulo(barraFondo, new Vector2(0f, -135f + 14f), new Vector2(202f, 8f));
        Barra();
        Dibujar();
    }

    public void Empezar()
    {
        switch (tipo)
        {
            case Tipo.ReySlime: StartCoroutine(PelearReySlime()); break;
            case Tipo.Espantapajaros: StartCoroutine(PelearEspantapajaros()); break;
            case Tipo.Caballo: StartCoroutine(PelearCaballo()); break;
            default: StartCoroutine(PelearSeta()); break;
        }
    }

    // Segundos de aviso: menos cuanto más fuerte (pero nunca menos de 0,35).
    private float Aviso(float normal)
    {
        return Mathf.Max(0.35f, normal / ritmo);
    }

    // Espera respetando el reloj de las oleadas (que ralentiza a los enemigos).
    private IEnumerator Esperar(float segundos)
    {
        for (float t = 0f; t < segundos; t += Time.deltaTime * EnemigoReino.Lento)
        {
            yield return null;
        }
    }

    // ------------------------------------------------------------ Rey Slime

    private IEnumerator PelearReySlime()
    {
        while (vida > 0)
        {
            // Tres saltitos hacia ti.
            for (int k = 0; k < 3 && vida > 0; k++)
            {
                fotograma = 1;   // Aplastado: va a saltar.
                yield return Esperar(Aviso(0.35f));
                fotograma = 0;
                Vector2 desde = posicion;
                Vector2 hacia = reino.Jugador.Posicion - posicion;
                Vector2 hasta = posicion + Vector2.ClampMagnitude(hacia, 50f);
                for (float t = 0f; t < 0.45f; t += Time.deltaTime * EnemigoReino.Lento)
                {
                    float k2 = t / 0.45f;
                    posicion = reino.Mover(posicion, new Vector2(40f, 14f), Vector2.Lerp(desde, hasta, k2) - posicion, out _);
                    altura = Mathf.Sin(k2 * Mathf.PI) * 18f;
                    yield return null;
                }
                altura = 0f;
                Aterrizar(30f, 14f, 4);
            }

            // El salto enorme: una marca donde estás, sube hasta salir de la
            // pantalla y cae encima.
            yield return Esperar(0.3f);
            Vector2 destino = reino.Jugador.Posicion;
            SpriteRenderer m = Marca(reino.MarcaGrande, destino);
            float aviso = Aviso(1.1f);
            for (float t = 0f; t < aviso; t += Time.deltaTime)
            {
                altura = Mathf.Min(300f, t / aviso * 600f);
                Parpadear(m, t);
                yield return null;
            }
            posicion = destino;
            for (float t = 0f; t < 0.15f; t += Time.deltaTime)
            {
                altura = 300f * (1f - t / 0.15f);
                yield return null;
            }
            altura = 0f;
            QuitarMarcas();
            Aterrizar(48f, 22f, 10);
            reino.Temblar(0.35f);
            // Al caer suelta dos slimes pequeños (más con nivel alto).
            for (int i = 0; i < 2 + nivel / 2; i++)
            {
                oleadas.SoltarSlime(posicion + Random.insideUnitCircle * 30f, nivel, true);
            }
            yield return Esperar(Aviso(1f));
        }
    }

    // Al caer: tiembla el suelo y, si estás cerca, te da.
    private void Aterrizar(float rx, float ry, int trozos)
    {
        reino.Trocitos(posicion + new Vector2(-20f, 0f), new Color32(72, 181, 111, 255), trozos);
        reino.Trocitos(posicion + new Vector2(20f, 0f), new Color32(72, 181, 111, 255), trozos);
        reino.Temblar(0.12f);
        Vector2 d = reino.Jugador.Posicion - posicion;
        if ((d.x / rx) * (d.x / rx) + (d.y / ry) * (d.y / ry) <= 1f)
        {
            reino.Jugador.Golpe(posicion);
        }
    }

    // ------------------------------------------------------------ Espantapájaros

    private IEnumerator PelearEspantapajaros()
    {
        int anterior = -1;
        while (vida > 0)
        {
            yield return Esperar(Aviso(1f));
            int ataque;
            do { ataque = Random.Range(0, 3); } while (ataque == anterior);
            anterior = ataque;
            if (ataque == 0) yield return Cuervos();
            else if (ataque == 1) yield return Girar();
            else yield return CambiarDeSitio();
        }
    }

    // Unas cuantas filas de cuervos. Cada fila se avisa con una línea de
    // rayas rojas y luego la cruzan dos cuervos muy rápido.
    private IEnumerator Cuervos()
    {
        int filas = 3 + nivel;
        for (int f = 0; f < filas && vida > 0; f++)
        {
            float y = Mathf.Clamp(reino.Jugador.Posicion.y + Random.Range(-30f, 30f), -125f, 50f);
            bool izquierda = Random.value < 0.5f;
            for (int k = 0; k < 16; k++)
            {
                SpriteRenderer raya = Piezas.Crear(reino.Cuadrado, Rojo, 35, transform, "Raya");
                Piezas.Rectangulo(raya, new Vector2(-232f + k * 31f, y), new Vector2(8f, 2f));
                marcas.Add(raya.gameObject);
            }
            float aviso = Aviso(0.7f);
            for (float t = 0f; t < aviso; t += Time.deltaTime)
            {
                foreach (GameObject g in marcas) Parpadear(g.GetComponent<SpriteRenderer>(), t);
                yield return null;
            }
            QuitarMarcas();
            for (int c = 0; c < 2; c++)
            {
                Vector2 desde = new Vector2(izquierda ? -250f - c * 24f : 250f + c * 24f, y);
                BalaReino b = reino.Disparar(desde, new Vector2(izquierda ? 1f : -1f, 0f) * (240f + nivel * 15f), oleadas.Dibujo("Cuervo_0"));
                b.Volar(new[] { oleadas.Dibujo("Cuervo_0"), oleadas.Dibujo("Cuervo_1") }, 2.6f);
            }
            Sonido.Efecto("Disparo", 0.5f, 0.6f);
            yield return Esperar(0.35f);
        }
    }

    // Avisa con un círculo alrededor y luego gira con los brazos: dentro del
    // círculo te da. Con nivel alto gira dos veces.
    private IEnumerator Girar()
    {
        int veces = nivel >= 3 ? 2 : 1;
        for (int v = 0; v < veces && vida > 0; v++)
        {
            SpriteRenderer m = Marca(reino.MarcaGrande, posicion);
            float aviso = Aviso(0.9f);
            for (float t = 0f; t < aviso; t += Time.deltaTime)
            {
                Parpadear(m, t);
                yield return null;
            }
            QuitarMarcas();
            radioGiro = 50f;
            for (float t = 0f; t < 1f; t += Time.deltaTime)
            {
                giro = t * 1080f;
                yield return null;
            }
            giro = 0f;
            radioGiro = 0f;
            yield return Esperar(0.3f);
        }
    }

    // Parpadea y aparece en otro sitio del prado (lejos de ti).
    private IEnumerator CambiarDeSitio()
    {
        Vector2 destino = posicion;
        for (int i = 0; i < 20; i++)
        {
            Vector2 p = Reino.Img(Random.Range(90f, 390f), Random.Range(110f, 210f));
            if (Vector2.Distance(p, reino.Jugador.Posicion) > 90f)
            {
                destino = p;
                break;
            }
        }
        SpriteRenderer m = Marca(reino.MarcaGrande, destino);
        for (float t = 0f; t < 0.6f; t += Time.deltaTime)
        {
            dibujo.enabled = (int)(t * 14f) % 2 == 0;
            m.enabled = !dibujo.enabled;
            yield return null;
        }
        reino.Trocitos(posicion + new Vector2(0f, 40f), new Color32(232, 200, 96, 255), 10);
        posicion = destino;
        dibujo.enabled = true;
        QuitarMarcas();
    }

    // ------------------------------------------------------------ Caballo de Troya

    private IEnumerator PelearCaballo()
    {
        while (vida > 0)
        {
            // Anda hacia ti un poco.
            for (float t = 0f; t < 1.2f; t += Time.deltaTime)
            {
                Vector2 hacia = reino.Jugador.Posicion - posicion;
                if (hacia.magnitude > 30f)
                {
                    posicion = reino.Mover(posicion, new Vector2(60f, 16f), hacia.normalized * 30f * EnemigoReino.Lento * Time.deltaTime, out _);
                }
                reloj += Time.deltaTime;
                yield return null;
            }

            // Embiste dos o tres veces seguidas.
            int veces = 2 + (nivel >= 2 ? 1 : 0);
            for (int v = 0; v < veces && vida > 0; v++)
            {
                yield return Embestida();
            }

            // Abre la trampilla: salen enemigos.
            if (vida > 0)
            {
                fotograma = 1;
                reino.Trocitos(posicion + new Vector2(0f, 30f), new Color32(122, 74, 38, 255), 8);
                int cuantos = 2 + nivel / 2;
                for (int i = 0; i < cuantos; i++)
                {
                    oleadas.SoltarDeTrampilla(posicion + new Vector2(Random.Range(-20f, 20f), -6f), nivel);
                }
                yield return Esperar(0.8f);
                fotograma = 0;
            }
        }
    }

    private IEnumerator Embestida()
    {
        Vector2 dir = (reino.Jugador.Posicion - posicion).normalized;
        if (dir.sqrMagnitude < 0.01f) dir = Vector2.right;
        for (int k = 1; k <= 12; k++)
        {
            SpriteRenderer raya = Piezas.Crear(reino.Cuadrado, Rojo, 35, transform, "Raya");
            Piezas.Rectangulo(raya, posicion + dir * (30f + k * 20f), new Vector2(6f, 3f));
            marcas.Add(raya.gameObject);
        }
        float aviso = Aviso(0.8f);
        for (float t = 0f; t < aviso; t += Time.deltaTime)
        {
            foreach (GameObject g in marcas) Parpadear(g.GetComponent<SpriteRenderer>(), t);
            yield return null;
        }
        QuitarMarcas();
        corriendo = true;
        float recorrido = 0f;
        while (recorrido < 420f)
        {
            float paso = (280f + nivel * 20f) * EnemigoReino.Lento * Time.deltaTime;
            posicion = reino.Mover(posicion, new Vector2(60f, 16f), dir * paso, out bool choco);
            recorrido += paso;
            reloj += Time.deltaTime * 3f;
            if (choco)
            {
                reino.Temblar(0.3f);
                reino.Trocitos(posicion + dir * 30f, new Color32(168, 106, 58, 255), 8);
                break;
            }
            yield return null;
        }
        corriendo = false;
        yield return Esperar(Aviso(0.7f));
    }

    // ------------------------------------------------------------ Seta Madre

    private IEnumerator PelearSeta()
    {
        float plantar = 4f;
        while (vida > 0)
        {
            // Tranquila: es el momento de pegarle.
            for (float t = 0f; t < Aviso(2.4f); t += Time.deltaTime)
            {
                plantar -= Time.deltaTime;
                if (plantar <= 0f)
                {
                    plantar = Mathf.Max(4f, 8f - nivel);
                    oleadas.PlantarSeta(posicion + Random.insideUnitCircle.normalized * 70f, nivel);
                }
                yield return null;
            }
            // Se hincha y se pone rosa: ¡aléjate!
            fotograma = 1;
            yield return Esperar(Aviso(0.9f));
            // El aura: dentro te hace daño; además suelta círculos de esporas.
            auraEncendida = true;
            float duracion = 2.6f + nivel * 0.3f;
            float ronda = 0f;
            for (float t = 0f; t < duracion; t += Time.deltaTime)
            {
                ronda -= Time.deltaTime;
                if (ronda <= 0f)
                {
                    ronda = Mathf.Max(0.5f, 1.1f - nivel * 0.1f);
                    int n = 10 + nivel * 2;
                    float giroEsporas = Random.value * Mathf.PI;
                    for (int k = 0; k < n; k++)
                    {
                        float a = giroEsporas + k * Mathf.PI * 2f / n;
                        reino.Disparar(posicion + new Vector2(0f, 20f), new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 70f, oleadas.Dibujo("Espora"));
                    }
                    Sonido.Efecto("Disparo", 0.5f, 0.6f);
                }
                Vector2 d = reino.Jugador.Posicion - posicion;
                if ((d.x / 56f) * (d.x / 56f) + (d.y / 32f) * (d.y / 32f) <= 1f)
                {
                    reino.Jugador.Golpe(posicion);
                }
                yield return null;
            }
            auraEncendida = false;
            fotograma = 0;
        }
    }

    // ------------------------------------------------------------ marcas

    private SpriteRenderer Marca(Sprite s, Vector2 centro)
    {
        SpriteRenderer m = Piezas.Crear(s, Rojo, 35, transform, "Marca");
        m.transform.position = Piezas.Ajustar(centro, s.rect.size);
        marcas.Add(m.gameObject);
        return m;
    }

    private void Parpadear(SpriteRenderer m, float t)
    {
        if (m == null)
        {
            return;
        }
        Color c = Rojo;
        c.a = 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(t * 10f));
        m.color = c;
    }

    private void QuitarMarcas()
    {
        foreach (GameObject g in marcas)
        {
            Destroy(g);
        }
        marcas.Clear();
    }

    // ------------------------------------------------------------ golpes

    public void Herir(Vector2 centro, Vector2 tam, int golpe, int dano)
    {
        if (vida <= 0 || golpe == ultimoGolpe || invulnerable > 0f)
        {
            return;
        }
        if (!Piezas.Choca(centro, tam, posicion + new Vector2(0f, Cuerpo.y / 2f), Cuerpo))
        {
            return;
        }
        // La seta con el aura encendida no se deja.
        if (auraEncendida)
        {
            reino.Trocitos(centro, VerdeEspora, 3);
            return;
        }
        ultimoGolpe = golpe;
        vida -= dano;
        destello = 0.2f;
        invulnerable = 0.12f;
        reino.Trocitos(centro, Color.white, 4);
        Barra();

        // El rey slime suelta un slime pequeño cada 15 % de vida que pierde.
        if (tipo == Tipo.ReySlime)
        {
            int deberia = Mathf.FloorToInt((1f - (float)vida / vidaMaxima) / 0.15f);
            while (slimesSoltados < deberia && vida > 0)
            {
                slimesSoltados++;
                oleadas.SoltarSlime(posicion + Random.insideUnitCircle * 30f, nivel, true);
            }
        }

        if (vida <= 0)
        {
            Morir();
        }
    }

    private void Morir()
    {
        corriendo = false;
        auraEncendida = false;
        radioGiro = 0f;
        altura = 0f;
        QuitarMarcas();
        foreach (SpriteRenderer a in aura) a.enabled = false;
        // Se para todo lo demás: deja de atacar y tiembla un momento.
        StopAllCoroutines();
        StartCoroutine(Desaparecer());
    }

    private IEnumerator Desaparecer()
    {
        for (float t = 0f; t < 1.2f; t += Time.deltaTime)
        {
            dibujo.transform.position += new Vector3(Random.Range(-1, 2), 0f, 0f);
            if (Random.value < 0.2f)
            {
                reino.Trocitos(posicion + new Vector2(Random.Range(-30f, 30f), Random.Range(10f, 60f)), colorAura, 4);
            }
            yield return null;
        }
        reino.Temblar(0.4f);
        for (int k = 0; k < 6; k++)
        {
            reino.Trocitos(posicion + new Vector2(Random.Range(-36f, 36f), Random.Range(0f, 60f)), k % 2 == 0 ? Color.white : colorAura, 10);
        }
        dibujo.enabled = false;
        sombra.enabled = false;
        barra.enabled = false;
        barraFondo.enabled = false;
        reino.JefeOleada = null;
        oleadas.JefeMuerto();
        Destroy(gameObject);
    }

    private void Barra()
    {
        float ancho = 200f * Mathf.Max(0, vida) / vidaMaxima;
        Piezas.Rectangulo(barra, new Vector2(-100f + ancho / 2f, -135f + 14f), new Vector2(Mathf.Max(ancho, 0.01f), 6f));
        barra.enabled = vida > 0;
    }

    // ------------------------------------------------------------ cada fotograma

    private void Update()
    {
        float dt = Time.deltaTime;
        if (destello > 0f) destello -= dt;
        if (invulnerable > 0f) invulnerable -= dt;
        reloj += dt;

        if (vida > 0 && reino.Jugando)
        {
            CuboReino j = reino.Jugador;
            // El caballo embistiendo te atropella.
            if (corriendo && Piezas.Choca(posicion, new Vector2(66f, 22f), j.Posicion, j.Tam))
            {
                j.Golpe(posicion);
            }
            // El espantapájaros girando: dentro del círculo te da.
            if (radioGiro > 0f)
            {
                Vector2 d = j.Posicion - posicion;
                if ((d.x / radioGiro) * (d.x / radioGiro) + (d.y / (radioGiro * 0.5f)) * (d.y / (radioGiro * 0.5f)) <= 1f)
                {
                    j.Golpe(posicion);
                }
            }
        }
        Dibujar();
    }

    private void Dibujar()
    {
        int f = Mathf.Clamp(fotograma, 0, dibujos.Length - 1);
        // El caballo, al andar, alterna los dos dibujos.
        if (tipo == Tipo.Caballo && fotograma == 0)
        {
            f = 0;
        }
        dibujo.sprite = dibujos[f];
        Vector2 tam = dibujo.sprite.rect.size * Escala;
        Vector2 centro = posicion + new Vector2(0f, tam.y / 2f - 4f + Mathf.Round(altura));
        if (tipo == Tipo.Caballo && corriendo)
        {
            centro.y += (int)(reloj * 12f) % 2;   // Galopa.
        }
        dibujo.transform.position = Piezas.Ajustar(centro, tam);
        dibujo.transform.rotation = Quaternion.Euler(0f, 0f, giro);
        dibujo.flipX = tipo == Tipo.Caballo && reino.Jugador.Posicion.x < posicion.x;
        dibujo.sortingOrder = Reino.Orden(posicion.y);
        if (destello > 0f)
        {
            dibujo.color = (int)(destello * 20f) % 2 == 0 ? new Color(1f, 0.5f, 0.5f) : Color.white;
        }
        else if (auraEncendida)
        {
            dibujo.color = (int)(reloj * 8f) % 2 == 0 ? new Color(0.8f, 1f, 0.9f) : Color.white;
        }
        else
        {
            dibujo.color = Color.white;
        }

        float anchoSombra = Mathf.Max(20f, tam.x * 0.8f - altura * 0.2f);
        Piezas.Rectangulo(sombra, posicion + new Vector2(0f, -3f), new Vector2(Mathf.Round(anchoSombra), 8f));

        // El aura del nivel (anillos que giran), o la de esporas de la seta.
        int n = aura.Count;
        for (int i = 0; i < n; i++)
        {
            int anillo = i % Mathf.Max(1, nivel);
            float a = reloj * 0.8f * (anillo % 2 == 0 ? 1f : -1f) + i * Mathf.PI * 2f / n * Mathf.Max(1, nivel);
            float rx = tam.x * 0.6f + 6f + anillo * 3f, ry = tam.y * 0.45f + 4f + anillo * 3f;
            Vector2 p = posicion + new Vector2(0f, tam.y / 2f - 4f + altura) + new Vector2(Mathf.Cos(a) * rx, Mathf.Sin(a) * ry);
            if (auraEncendida)
            {
                // El aura de esporas de la seta: justo la zona que hace daño.
                a = reloj * 2f + i * Mathf.PI * 2f / n;
                p = posicion + new Vector2(Mathf.Cos(a) * 56f, Mathf.Sin(a) * 32f);
            }
            aura[i].enabled = nivel > 0 || auraEncendida;
            Piezas.Rectangulo(aura[i], new Vector2(Mathf.Round(p.x), Mathf.Round(p.y)), new Vector2(2f, 2f));
            Color c = auraEncendida ? VerdeEspora : colorAura;
            c.a = 0.5f + 0.5f * Mathf.Abs(Mathf.Sin(reloj * 3f + i));
            aura[i].color = c;
        }
    }
}

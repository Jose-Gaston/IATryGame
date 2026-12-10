using System.Collections;              // IEnumerator
using System.Collections.Generic;      // List
using UnityEngine;                     // Lo básico de Unity
using UnityEngine.SceneManagement;     // SceneManager
using UnityEngine.UI;                  // Text, para el HP UP

// Salto, nivel 1: las islas flotantes. Es el nivel sin bugs, el que sirve
// para aprender a saltar. Al empezar el protagonista dice su frase y al
// final entra en una casa... que es su casa (y ahí empieza el nivel 2).

public partial class NivelIslas : NivelSalto
{
    [Header("Enemigos")]
    [SerializeField] private Sprite[] gominola = new Sprite[2];
    [SerializeField] private Sprite[] escarabajo = new Sprite[2];
    [SerializeField] private Sprite[] caracol = new Sprite[2];
    [SerializeField] private Sprite perla;
    [Tooltip("El bichito azul que se agacha y salta hacia ti.")]
    [SerializeField] private Sprite[] brincador = new Sprite[2];

    [Header("Decorados")]
    [SerializeField] private Sprite casa;
    [SerializeField] private Sprite nube;
    [SerializeField] private Sprite islaLejana;
    [SerializeField] private Sprite cristal;

    [Header("El mapache secreto")]
    [Tooltip("Escondido a la izquierda del principio. Te regala una vida (en fácil y medio).")]
    [SerializeField] private Sprite[] mapache = new Sprite[2];
    [TextArea] [SerializeField] private string fraseMapache =
        "Mapache: Oye, aquí premiamos la curiosidad. Tú le sabes. Toma esto.";
    [TextArea] [SerializeField] private string fraseMapacheDificil =
        "Mapache: Hermano, has elegido difícil. Sigue con eso a tope, aquí no hay vidas para ti. ¡A llorar a la llorería!";
    [TextArea] [SerializeField] private string fraseMapacheOtraVez =
        "Mapache: Ya te di lo mío. ¡Venga, que te esperan!";

    [SerializeField] private string escenaSiguiente = "06_Salto2";
    [TextArea] [SerializeField] private string frase =
        "Empiezo a sentirme cómodo con esto, le voy pillando el gusto.";

    private const float Suelo = DibujoSalto.SueloY;
    private float puertaX;
    private bool entrando;

    // El rincón secreto: a la izquierda del todo, fuera de la primera pantalla.
    private const float MapacheX = -500f;
    private const float FinSecreto = -560f;
    private SpriteRenderer dibujoMapache;
    private bool mapacheHablado;
    private float relojMapache;

    // --- El reto del jefe final (Reto.En(5)): el suelo se borra detrás de
    // ti, más deprisa que en el nivel 2, y las plataformas se vuelven
    // invisibles cada 3 segundos (siguen ahí: solo no se ven).
    [Header("Reto del jefe final")]
    [Tooltip("Píxeles por detrás de lo más lejos que has llegado a partir de los que se borra el suelo.")]
    [SerializeField] private float distanciaBorradoReto = 70f;
    [Tooltip("Segundos que parpadea un trozo de suelo antes de irse.")]
    [SerializeField] private float parpadeoReto = 0.35f;
    [Tooltip("Cada cuántos segundos desaparecen las plataformas, y cuánto rato.")]
    [SerializeField] private float cadaInvisible = 3f;
    [SerializeField] private float duracionInvisible = 1.5f;
    private readonly List<Transform> plataformas = new List<Transform>();
    private float masLejos;
    private float relojInvisible;

    private static readonly Color Rosa = new Color32(255, 143, 196, 255);
    private static readonly Color Menta = new Color32(111, 214, 176, 255);
    private static readonly Color Lila = new Color32(155, 127, 196, 255);
    private static readonly Color Azul = new Color32(143, 184, 255, 255);

    protected override void Construir()
    {
        // En el modo minijuegos el nivel es otro: infinito (NivelIslasInfinito.cs).
        if (Minijuegos.En(4))
        {
            ConstruirInfinito();
            return;
        }

        // --- El suelo: islas grandes separadas por agujeros.
        Suelo1(DibujoSalto.PrimeraIslaIzquierda, DibujoSalto.PrimeraIslaDerecha);

        // --- A la izquierda del principio no te caes: el suelo sigue un
        // poco (fuera de la primera pantalla) hasta una pared invisible. Ahí
        // está escondido el mapache. En el reto no hay rincón: solo la pared.
        if (Reto.En(5))
        {
            Caja(new Vector2(DibujoSalto.PrimeraIslaIzquierda + 5f, 0f), new Vector2(10f, 400f));
        }
        else
        {
            Suelo1(FinSecreto, DibujoSalto.PrimeraIslaIzquierda + 2f);
            Caja(new Vector2(FinSecreto - 10f, 0f), new Vector2(20f, 400f));
            extraIzquierda = limiteIzquierdo - FinSecreto;   // La cámara llega justo hasta la pared.
            if (mapache.Length == 2 && mapache[0] != null)
            {
                dibujoMapache = Decorado(mapache[0], new Vector2(MapacheX, Suelo), 3);
            }

            // Monedas de tutorial en la primera pantalla: un arco para que
            // se vea que hay que saltar.
            float[] arco = { 12f, 24f, 32f, 36f, 32f, 24f, 12f };
            for (int i = 0; i < arco.Length; i++)
            {
                PonerMoneda(new Vector2(140f + i * 12f, Suelo + arco[i]));
            }
        }
        Suelo1(528f, 900f);
        Suelo1(948f, 1400f);
        // Sobre el gran agujero, tres islitas.
        Islita(1440f, 1488f, Suelo + 30f);
        Islita(1530f, 1578f, Suelo + 60f);
        Islita(1620f, 1668f, Suelo + 30f);
        Suelo1(1712f, 2010f);
        Suelo1(2262f, 2780f);

        // --- Saltos de precisión: plataformas del tamaño del cubo.
        // Primero una pirámide de columnas: si fallas, caes al suelo y lo
        // vuelves a intentar. Después, los mismos saltos (mismas distancias y
        // alturas) con bloques flotando sobre el vacío: si fallas, te caes.
        float[] alturas = { 22f, 44f, 66f, 44f, 22f };
        for (int i = 0; i < alturas.Length; i++)
        {
            Columna(1790f + i * Paso, alturas[i]);
            Bloque(2052f + i * Paso, Suelo + alturas[i]);
            PonerMoneda(new Vector2(1790f + i * Paso, Suelo + alturas[i] + 12f));
            PonerMoneda(new Vector2(2052f + i * Paso, Suelo + alturas[i] + 12f));
        }

        // --- Plataformas flotantes.
        Islita(610f, 658f, Suelo + 45f);
        Islita(700f, 760f, Suelo + 72f);
        Islita(1050f, 1110f, Suelo + 40f);   // Más baja: a 50 no se llegaba.

        // --- Monedas.
        Fila(560f, Suelo + 12f, 4);
        Fila(616f, Suelo + 58f, 4);
        Fila(712f, Suelo + 84f, 4);
        Fila(1062f, Suelo + 52f, 5);
        Fila(1446f, Suelo + 44f, 3);
        Fila(1536f, Suelo + 74f, 3);
        Fila(1626f, Suelo + 44f, 3);
        Fila(2400f, Suelo + 12f, 6);

        // --- Enemigos.
        Enemigo(EnemigoSalto.Forma.Andante, gominola, 800f, Rosa);
        Enemigo(EnemigoSalto.Forma.Andante, escarabajo, 1000f, Menta);
        Enemigo(EnemigoSalto.Forma.Andante, gominola, 1170f, Rosa);
        Enemigo(EnemigoSalto.Forma.Tirador, caracol, 1340f, Lila);
        Enemigo(EnemigoSalto.Forma.Andante, gominola, 1750f, Rosa);
        Enemigo(EnemigoSalto.Forma.Tirador, caracol, 2340f, Lila);
        Enemigo(EnemigoSalto.Forma.Andante, escarabajo, 2460f, Menta);
        // Los brincadores solo salen cuando tienen dibujo puesto en el Inspector.
        if (brincador.Length == 2 && brincador[0] != null)
        {
            Enemigo(EnemigoSalto.Forma.Brincador, brincador, 1260f, Azul);
            Enemigo(EnemigoSalto.Forma.Brincador, brincador, 2600f, Azul);
        }

        // --- Decorados: cristales en el suelo, nubes e islas lejanas.
        // En la primera pantalla no hay nada: tiene que ser igual que el
        // último fotograma del paso desde el Laberinto.
        foreach (float x in new[] { 300f, 640f, 860f, 1230f, 1730f, 2320f, 2500f })
        {
            Decorado(cristal, new Vector2(x, Suelo), 0);
        }
        float[,] nubes = { { 420f, 85f }, { 760f, 105f }, { 1100f, 70f }, { 1450f, 95f }, { 1800f, 80f }, { 2150f, 100f } };
        for (int i = 0; i < nubes.GetLength(0); i++)
        {
            Lejos(nube, new Vector2(nubes[i, 0], nubes[i, 1]), 0.7f, -15);
        }
        float[,] lejanas = { { 470f, 5f }, { 820f, 15f }, { 1180f, -5f }, { 1560f, 10f }, { 1950f, 0f } };
        for (int i = 0; i < lejanas.GetLength(0); i++)
        {
            Lejos(islaLejana, new Vector2(lejanas[i, 0], lejanas[i, 1]), 0.5f, -16);
        }

        // --- La meta: tu casa.
        puertaX = 2640f;
        Decorado(casa, new Vector2(puertaX, Suelo), 0);

        jugador.Colocar(new Vector2(0f, Suelo + 7f));
    }

    // Una isla grande que hace de suelo: su caja llega hasta abajo del todo,
    // así sus bordes son paredes.
    private void Suelo1(float izquierda, float derecha)
    {
        if (Reto.En(5))
        {
            SueloBorrable(izquierda, derecha);
            return;
        }
        DibujoSalto.Isla(cuadrado, transform, izquierda, derecha, Suelo, DibujoSalto.CapasSuelo);
        Caja(new Vector2((izquierda + derecha) / 2f, Suelo - 60f), new Vector2(derecha - izquierda, 120f));
    }

    // El suelo del reto: baldosas de 12 píxeles, cada una con su caja y sus
    // dibujos, para que el bug las pueda borrar una a una.
    private void SueloBorrable(float izquierda, float derecha)
    {
        for (float x = izquierda; x < derecha; x += 12f)
        {
            float ancho = Mathf.Min(12f, derecha - x);
            float cx = x + ancho / 2f;
            Solido s = Caja(new Vector2(cx, Suelo - 60f), new Vector2(ancho, 120f), borrable: true);
            s.Dibujos.Add(DibujoSalto.Rect(cuadrado, transform, new Vector2(cx, Suelo - 2f), new Vector2(ancho, 4f), DibujoSalto.Hierba, 1, "Hierba"));
            s.Dibujos.Add(DibujoSalto.Rect(cuadrado, transform, new Vector2(cx, Suelo - 4.5f), new Vector2(ancho, 1f), DibujoSalto.HierbaOscura, 1, "Hierba"));
            for (int k = 0; k < DibujoSalto.CapasSuelo; k++)
            {
                Color c = k % 2 == 0 ? DibujoSalto.Roca : DibujoSalto.RocaOscura;
                s.Dibujos.Add(DibujoSalto.Rect(cuadrado, transform, new Vector2(cx, Suelo - 7.5f - 5f * k), new Vector2(ancho, 5f), c, 1, "Roca"));
            }
        }
    }

    // Distancia entre los centros de las plataformas pequeñas.
    private const float Paso = 42f;
    private const float AnchoBloque = 14f;

    // Una columna de roca que sale del suelo, con hierba arriba. Su caja va
    // hasta el suelo: sus lados son paredes.
    private Transform Columna(float x, float alto)
    {
        float arriba = Suelo + alto;
        Transform c = new GameObject("Columna").transform;
        c.SetParent(transform, false);
        DibujoSalto.Rect(cuadrado, c, new Vector2(x, arriba - 2f), new Vector2(AnchoBloque, 4f), DibujoSalto.Hierba, 1, "Hierba");
        DibujoSalto.Rect(cuadrado, c, new Vector2(x, arriba - 4.5f), new Vector2(AnchoBloque, 1f), DibujoSalto.HierbaOscura, 1, "Hierba");
        // Franjas de roca de 5 px hasta el suelo, un poco más estrechas que la hierba.
        int k = 0;
        for (float y = arriba - 5f; y > Suelo; y -= 5f, k++)
        {
            float alto5 = Mathf.Min(5f, y - Suelo);
            DibujoSalto.Rect(cuadrado, c, new Vector2(x, y - alto5 / 2f), new Vector2(AnchoBloque - 2f, alto5),
                k % 2 == 0 ? DibujoSalto.Roca : DibujoSalto.RocaOscura, 1, "Roca");
        }
        Caja(new Vector2(x, Suelo + alto / 2f), new Vector2(AnchoBloque, alto));
        plataformas.Add(c);
        return c;
    }

    // Un bloque flotante del tamaño del cubo: una islita en miniatura.
    private void Bloque(float x, float arriba)
    {
        Islita(x - AnchoBloque / 2f, x + AnchoBloque / 2f, arriba);
    }

    // Una islita flotante: se pisa por arriba.
    private void Islita(float izquierda, float derecha, float arriba)
    {
        plataformas.Add(DibujoSalto.Isla(cuadrado, transform, izquierda, derecha, arriba, 3));
        Caja(new Vector2((izquierda + derecha) / 2f, arriba - 6f), new Vector2(derecha - izquierda, 12f));
    }

    private void Fila(float x, float y, int cuantas)
    {
        for (int i = 0; i < cuantas; i++)
        {
            PonerMoneda(new Vector2(x + i * 12f, y));
        }
    }

    private void Enemigo(EnemigoSalto.Forma forma, Sprite[] dibujos, float x, Color color)
    {
        // En el reto hay menos enemigos: solo estos tres.
        if (Reto.En(5) && x != 800f && x != 1340f && x != 2460f)
        {
            return;
        }
        // El caracol mira a la izquierda en su dibujo; los otros, a la derecha.
        bool miraDerecha = dibujos != caracol;
        EnemigoSalto e = PonerEnemigo(forma, dibujos, new Vector2(x, Suelo), miraDerecha, perla);
        e.ColorTrozos = color;
    }

    protected override IEnumerator Empezar()
    {
        if (infinito)
        {
            yield return EmpezarInfinito();
            yield break;
        }
        // En el reto no hay frase: a correr.
        if (Reto.En(5))
        {
            yield return new WaitForSeconds(0.4f);
            yield break;
        }
        yield return new WaitForSeconds(0.5f);
        if (dialogo != null)
        {
            yield return dialogo.Protagonista(frase);
        }
    }

    protected override void Vigilar()
    {
        if (infinito)
        {
            return;   // En el infinito no hay mapache ni casa.
        }
        // ¿Has encontrado al mapache?
        if (dibujoMapache != null)
        {
            relojMapache += Time.deltaTime;
            dibujoMapache.sprite = mapache[relojMapache % 3f > 2.8f ? 1 : 0];   // Parpadea de vez en cuando.
            if (!mapacheHablado && Mathf.Abs(jugador.Posicion.x - MapacheX) < 36f)
            {
                mapacheHablado = true;
                StartCoroutine(HablarMapache());
                return;
            }
        }

        // ¿Has llegado a la puerta de casa?
        if (!entrando && jugador.EnSuelo && Mathf.Abs(jugador.Posicion.x - puertaX) < 6f)
        {
            entrando = true;
            StartCoroutine(Entrar());
        }
    }

    // El mapache te da una vida (una vez por partida, en fácil y medio).
    private IEnumerator HablarMapache()
    {
        jugador.Controlable = false;
        if (Vidas.Modo == Dificultad.Dificil || Vidas.Modo == Dificultad.Infierno)
        {
            yield return dialogo.Protagonista(fraseMapacheDificil);
        }
        else if (Progreso.MapacheVisto)
        {
            yield return dialogo.Protagonista(fraseMapacheOtraVez);
        }
        else
        {
            yield return dialogo.Protagonista(fraseMapache);
            Progreso.MapacheVisto = true;
            Vidas.Ganar();
            Trocitos(new Vector2(MapacheX, Suelo + 20f), new Color32(232, 88, 74, 255), 8);
            StartCoroutine(HpUp());
        }
        jugador.Controlable = true;
    }

    // "HP UP" en rojo que sube desde tu cabeza y se desvanece: así se ve
    // bien que te ha dado una vida. Es una copia del contador de monedas
    // (mismo tipo de letra), cambiada de texto y de color.
    private IEnumerator HpUp()
    {
        Text t = Instantiate(contador, contador.transform.parent);
        t.gameObject.SetActive(true);
        t.text = Idioma.T("HP UP");
        t.alignment = TextAnchor.MiddleCenter;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        Color rojo = new Color32(232, 88, 74, 255);
        Camera cam = Camera.main;
        for (float s = 0f; s < 1.6f; s += Time.deltaTime)
        {
            // WorldToScreenPoint pasa un punto del mundo a la pantalla (el
            // lienzo de la interfaz se coloca en píxeles de pantalla).
            Vector2 encima = jugador.Posicion + new Vector2(0f, 18f + Mathf.Round(s * 14f));
            t.rectTransform.position = cam.WorldToScreenPoint(encima);
            rojo.a = s < 1f ? 1f : 1f - (s - 1f) / 0.6f;
            t.color = rojo;
            yield return null;
        }
        Destroy(t.gameObject);
    }

    private IEnumerator Entrar()
    {
        jugador.Controlable = false;
        jugador.Colocar(new Vector2(puertaX, jugador.Posicion.y));
        yield return new WaitForSeconds(0.3f);
        // En el reto, la casa te devuelve a la pelea final.
        if (Reto.En(5))
        {
            Reto.Ganar();
            yield break;
        }
        yield return Fundir(0f, 1f, 0.8f);
        SceneManager.LoadScene(escenaSiguiente);
    }

    // ------------------------------------------------------------ el reto

    protected override void Update()
    {
        base.Update();
        if (infinito)
        {
            ActualizarInfinito();
            return;
        }
        if (Reto.En(5) && jugador.Controlable)
        {
            masLejos = Mathf.Max(masLejos, jugador.Posicion.x);
            BorrarSuelo();
            Esconder();
        }
    }

    // El suelo que queda por detrás de ti parpadea en verde y desaparece.
    // El sitio al que vuelves si te caes nunca se borra.
    private void BorrarSuelo()
    {
        foreach (Solido s in Solidos)
        {
            if (!s.Borrable || !s.Activa)
            {
                continue;
            }
            bool esVuelta = Mathf.Abs(s.Centro.x - jugador.SitioSeguro.x) < 30f;
            if (s.Borrando < 0f && !esVuelta && s.Centro.x + 6f < masLejos - distanciaBorradoReto)
            {
                s.Borrando = 0f;
            }
            if (s.Borrando >= 0f)
            {
                s.Borrando += Time.deltaTime;
                bool ver = (int)(s.Borrando * 16f) % 2 == 0;
                foreach (SpriteRenderer r in s.Dibujos)
                {
                    r.enabled = ver;
                    r.color = ver ? new Color32(72, 181, 111, 255) : r.color;
                }
                if (s.Borrando > parpadeoReto)
                {
                    s.Activa = false;
                    foreach (SpriteRenderer r in s.Dibujos)
                    {
                        r.enabled = false;
                    }
                }
            }
        }
    }

    // Cada "cadaInvisible" segundos las plataformas se esconden un rato.
    // Medio segundo antes parpadean, para que te dé tiempo a fijarte.
    private void Esconder()
    {
        relojInvisible += Time.deltaTime;
        float vuelta = cadaInvisible + duracionInvisible;
        float t = relojInvisible % vuelta;
        bool visibles;
        if (t < cadaInvisible - 0.5f) visibles = true;
        else if (t < cadaInvisible) visibles = (int)(t * 12f) % 2 == 0;
        else visibles = false;
        foreach (Transform p in plataformas)
        {
            foreach (SpriteRenderer r in p.GetComponentsInChildren<SpriteRenderer>(true))
            {
                r.enabled = visibles;
            }
        }
    }
}

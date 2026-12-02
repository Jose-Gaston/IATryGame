using System.Collections;              // IEnumerator
using UnityEngine;                     // Lo básico de Unity
using UnityEngine.SceneManagement;     // SceneManager

// Salto, nivel 1: las islas flotantes. Es el nivel sin bugs, el que sirve
// para aprender a saltar. Al empezar el protagonista dice su frase y al
// final entra en una casa... que es su casa (y ahí empieza el nivel 2).

public class NivelIslas : NivelSalto
{
    [Header("Enemigos")]
    [SerializeField] private Sprite[] gominola = new Sprite[2];
    [SerializeField] private Sprite[] escarabajo = new Sprite[2];
    [SerializeField] private Sprite[] caracol = new Sprite[2];
    [SerializeField] private Sprite perla;

    [Header("Decorados")]
    [SerializeField] private Sprite casa;
    [SerializeField] private Sprite nube;
    [SerializeField] private Sprite islaLejana;
    [SerializeField] private Sprite cristal;

    [SerializeField] private string escenaSiguiente = "Salto2";
    [TextArea] [SerializeField] private string frase =
        "Empiezo a sentirme cómodo con esto, le voy pillando el gusto.";

    private const float Suelo = DibujoSalto.SueloY;
    private float puertaX;
    private bool entrando;

    private static readonly Color Rosa = new Color32(255, 143, 196, 255);
    private static readonly Color Menta = new Color32(111, 214, 176, 255);
    private static readonly Color Lila = new Color32(155, 127, 196, 255);

    protected override void Construir()
    {
        // --- El suelo: islas grandes separadas por agujeros.
        Suelo1(DibujoSalto.PrimeraIslaIzquierda, DibujoSalto.PrimeraIslaDerecha);
        Suelo1(528f, 900f);
        Suelo1(948f, 1400f);
        // Sobre el gran agujero, tres islitas.
        Islita(1440f, 1488f, Suelo + 30f);
        Islita(1530f, 1578f, Suelo + 60f);
        Islita(1620f, 1668f, Suelo + 30f);
        Suelo1(1712f, 2300f);
        Suelo1(2348f, 2780f);

        // --- Plataformas flotantes.
        Islita(610f, 658f, Suelo + 45f);
        Islita(700f, 760f, Suelo + 72f);
        Islita(1050f, 1110f, Suelo + 50f);
        Islita(1960f, 2032f, Suelo + 45f);
        Islita(2070f, 2118f, Suelo + 85f);

        // --- Monedas.
        Fila(560f, Suelo + 12f, 4);
        Fila(616f, Suelo + 58f, 4);
        Fila(712f, Suelo + 84f, 4);
        Fila(1062f, Suelo + 62f, 5);
        Fila(1446f, Suelo + 44f, 3);
        Fila(1536f, Suelo + 74f, 3);
        Fila(1626f, Suelo + 44f, 3);
        Fila(1970f, Suelo + 58f, 5);
        Fila(2076f, Suelo + 98f, 4);
        Fila(2400f, Suelo + 12f, 6);

        // --- Enemigos.
        Enemigo(EnemigoSalto.Forma.Andante, gominola, 800f, Rosa);
        Enemigo(EnemigoSalto.Forma.Andante, escarabajo, 1000f, Menta);
        Enemigo(EnemigoSalto.Forma.Andante, gominola, 1170f, Rosa);
        Enemigo(EnemigoSalto.Forma.Tirador, caracol, 1340f, Lila);
        Enemigo(EnemigoSalto.Forma.Andante, gominola, 1800f, Rosa);
        Enemigo(EnemigoSalto.Forma.Andante, escarabajo, 1900f, Menta);
        Enemigo(EnemigoSalto.Forma.Andante, gominola, 2160f, Rosa);
        Enemigo(EnemigoSalto.Forma.Tirador, caracol, 2270f, Lila);
        Enemigo(EnemigoSalto.Forma.Andante, escarabajo, 2460f, Menta);

        // --- Decorados: cristales en el suelo, nubes e islas lejanas.
        // En la primera pantalla no hay nada: tiene que ser igual que el
        // último fotograma del paso desde el Laberinto.
        foreach (float x in new[] { 300f, 640f, 860f, 1230f, 1780f, 2210f, 2500f })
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
        DibujoSalto.Isla(cuadrado, transform, izquierda, derecha, Suelo, DibujoSalto.CapasSuelo);
        Caja(new Vector2((izquierda + derecha) / 2f, Suelo - 60f), new Vector2(derecha - izquierda, 120f));
    }

    // Una islita flotante: se pisa por arriba.
    private void Islita(float izquierda, float derecha, float arriba)
    {
        DibujoSalto.Isla(cuadrado, transform, izquierda, derecha, arriba, 3);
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
        // El caracol mira a la izquierda en su dibujo; los otros, a la derecha.
        bool miraDerecha = dibujos != caracol;
        EnemigoSalto e = PonerEnemigo(forma, dibujos, new Vector2(x, Suelo), miraDerecha, perla);
        e.ColorTrozos = color;
    }

    protected override IEnumerator Empezar()
    {
        yield return new WaitForSeconds(0.5f);
        if (dialogo != null)
        {
            yield return dialogo.Protagonista(frase);
        }
    }

    protected override void Vigilar()
    {
        // ¿Has llegado a la puerta de casa?
        if (!entrando && jugador.EnSuelo && Mathf.Abs(jugador.Posicion.x - puertaX) < 6f)
        {
            entrando = true;
            StartCoroutine(Entrar());
        }
    }

    private IEnumerator Entrar()
    {
        jugador.Controlable = false;
        jugador.Colocar(new Vector2(puertaX, jugador.Posicion.y));
        yield return new WaitForSeconds(0.3f);
        yield return Fundir(0f, 1f, 0.8f);
        SceneManager.LoadScene(escenaSiguiente);
    }
}

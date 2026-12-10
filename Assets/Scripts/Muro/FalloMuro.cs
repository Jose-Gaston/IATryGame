using System.Collections.Generic;  // List y Dictionary
using UnityEngine;                 // Lo básico de Unity

// El bug del Muro. Cuando queda el 30 % de los ladrillos, el muro se suelta:
// - cada fila se desliza hacia un lado distinto, como una ola;
// - a ratos un ladrillo da un salto y deja una copia verde detrás;
// - algunos ladrillos se agrietan;
// - donde hubo ladrillos aparecen agujeros de "terminal" con código verde;
// - el marco se llena de trocitos verdes.
// Tu pala y la pelota nunca se rompen: son lo único estable.

public class FalloMuro : MonoBehaviour
{
    [SerializeField] private Sprite cuadrado;   // El dibujo blanco de 4 x 4.

    [Header("Movimiento")]
    [Tooltip("Cuántos píxeles se desliza cada fila hacia cada lado.")]
    [SerializeField] private float desliz = 16f;

    [Tooltip("Lo rápido que va la ola de las filas.")]
    [SerializeField] private float velocidadOla = 1.6f;

    [Tooltip("Cada cuántos segundos cambian los saltos, los agujeros y el marco.")]
    [SerializeField] private float ritmo = 0.25f;

    [Tooltip("Probabilidad de que un ladrillo salte en cada cambio (0,18 = 18 %).")]
    [SerializeField] private float probabilidadSalto = 0.18f;

    // Los mismos colores que en Rebote, para que el bug se reconozca.
    private static readonly Color Verde = new Color32(72, 181, 111, 255);
    private static readonly Color VerdeOscuro = new Color32(31, 107, 63, 255);
    private static readonly Color Terminal = new Color32(7, 20, 13, 255);

    // Lo que guardamos de cada ladrillo que queda en pie.
    // Una "class" dentro de otra es una forma de agrupar datos que van juntos.
    private class Ladrillo
    {
        public Transform transform;      // El ladrillo de verdad.
        public float xBase;              // Su x antes del bug.
        public int fila;                 // 0 arriba, 3 abajo.
        public float salto;              // Píxeles que ha saltado ahora (0 si nada).
        public SpriteRenderer copia;     // La copia verde que deja al saltar.
        public SpriteRenderer[] grietas; // Null si no tiene grietas.
    }

    private readonly List<Ladrillo> ladrillos = new List<Ladrillo>();
    private readonly List<Vector2> huecos = new List<Vector2>();

    // Piezas que se vuelven a dibujar en cada cambio: agujeros y marco.
    private readonly List<SpriteRenderer> piezas = new List<SpriteRenderer>();
    private int piezasUsadas;

    private float tiempo;  // Segundos desde que empezó el bug.
    private float reloj;   // Para contar el ritmo de los cambios.

    private void Awake()
    {
        enabled = false;   // No hace nada hasta que el muro lo llame.
    }

    // La llama el muro cuando queda el 30 %. Le pasa los ladrillos en pie y
    // los sitios de algunos ladrillos ya rotos, para poner allí los agujeros.
    public void Empezar(List<Transform> enPie, List<Vector2> sitiosHuecos)
    {
        // En el modo minijuegos (infinito) no hay bug: solo el juego.
        if (Minijuegos.Activo)
        {
            return;
        }
        foreach (Transform t in enPie)
        {
            Ladrillo l = new Ladrillo();
            l.transform = t;
            l.xBase = t.position.x;

            // La fila de arriba está en y = 89 y cada fila baja 16 píxeles.
            l.fila = Mathf.RoundToInt((89f - t.position.y) / 16f);

            l.copia = CrearPieza(VerdeOscuro, 2);
            l.copia.transform.localScale = new Vector3(10f, 3f, 1f);  // 40 x 12
            l.copia.gameObject.SetActive(false);

            // Más o menos 3 de cada 10 tienen grietas.
            if (Random.value < 0.3f)
            {
                l.grietas = new[] { CrearPieza(VerdeOscuro, 4), CrearPieza(VerdeOscuro, 4), CrearPieza(VerdeOscuro, 4) };
            }

            ladrillos.Add(l);
        }

        huecos.AddRange(sitiosHuecos);
        enabled = true;
        Cambiar();
    }

    // Lo borra todo. La llama el final, cuando se rompe el último ladrillo.
    public void Apagar()
    {
        enabled = false;

        // "transform" también se puede recorrer: son los hijos de este objeto.
        foreach (Transform hijo in transform)
        {
            hijo.gameObject.SetActive(false);
        }
    }

    private void Update()
    {
        tiempo += Time.deltaTime;

        reloj += Time.deltaTime;
        if (reloj >= ritmo)
        {
            reloj = 0f;
            Cambiar();
        }

        foreach (Ladrillo l in ladrillos)
        {
            // Si la pelota ya lo ha roto, escondemos también lo suyo.
            bool vivo = l.transform.gameObject.activeSelf;

            // La ola: el seno sube y baja entre -1 y 1. Cada fila empieza en un
            // punto distinto de la ola y las pares van al revés que las impares.
            float lado = l.fila % 2 == 1 ? 1f : -1f;
            float ola = Mathf.Sin(tiempo * velocidadOla + l.fila * 1.3f) * desliz * lado;

            // Redondeamos para que el ladrillo caiga siempre en píxeles enteros.
            float x = Mathf.Round(l.xBase + ola);
            float y = l.transform.position.y;
            l.transform.position = new Vector3(x + l.salto, y, 0f);

            // La copia verde se queda donde habría estado sin el salto.
            l.copia.gameObject.SetActive(vivo && l.salto != 0f);
            l.copia.transform.position = new Vector3(x, y, 0f);

            if (l.grietas != null)
            {
                // Tres rayitas: una larga, una de pie y otra larga, como una grieta.
                float izq = x + l.salto - 20f;   // Borde izquierdo del ladrillo.
                float arriba = y + 6f;            // Borde de arriba.
                Colocar(l.grietas[0], izq + 12f, arriba - 5f, 9f, 1f, vivo);
                Colocar(l.grietas[1], izq + 20f, arriba - 3f, 1f, 3f, vivo);
                Colocar(l.grietas[2], izq + 21f, arriba - 7f, 7f, 1f, vivo);
            }
        }
    }

    // Cada "ritmo" segundos cambian los saltos, los agujeros y el marco.
    private void Cambiar()
    {
        foreach (Ladrillo l in ladrillos)
        {
            // Random.value da un número entre 0 y 1. Si sale bajo, salta.
            if (Random.value < probabilidadSalto)
            {
                l.salto = Random.value < 0.5f ? 6f : -6f;
            }
            else
            {
                l.salto = 0f;
            }
        }

        // Escondemos las piezas de la vez anterior y volvemos a dibujar.
        for (int i = 0; i < piezasUsadas; i++)
        {
            piezas[i].gameObject.SetActive(false);
        }
        piezasUsadas = 0;

        foreach (Vector2 h in huecos)
        {
            Agujero(h.x, h.y);
        }

        // El marco: algunos trozos de 8 píxeles se ponen verdes.
        for (float x = -232f; x < 236f; x += 8f)
        {
            if (Random.value < 0.05f) Rectangulo(x, 113f, 8f, 4f, Verde, 2);
        }
        for (float y = -131f; y < 111f; y += 8f)
        {
            if (Random.value < 0.05f) Rectangulo(-236f, y, 4f, 8f, Verde, 2);
            if (Random.value < 0.05f) Rectangulo(236f, y, 4f, 8f, Verde, 2);
        }
    }

    // Un agujero del tamaño de un ladrillo (un poco más pequeño) con código verde.
    private void Agujero(float x, float y)
    {
        const int ancho = 32;
        const int alto = 10;
        Rectangulo(x, y, ancho, alto, Terminal, 1);

        for (int j = 1; j < alto - 1; j += 3)
        {
            for (int i = 1; i < ancho - 2; i += 4)
            {
                float azar = Random.value;
                if (azar < 0.55f)
                {
                    float w = azar < 0.3f ? 2f : 1f;
                    // x - ancho / 2 es el borde izquierdo; le sumamos la columna.
                    Rectangulo(x - ancho / 2f + i + w / 2f, y + alto / 2f - j - 0.5f, w, 1f, azar < 0.2f ? Verde : VerdeOscuro, 2);
                }
            }
        }
    }

    // Pinta un rectángulo con su centro en (x, y), usando una pieza libre.
    private void Rectangulo(float x, float y, float ancho, float alto, Color color, int orden)
    {
        if (piezasUsadas == piezas.Count)
        {
            piezas.Add(CrearPieza(color, orden));
        }

        SpriteRenderer p = piezas[piezasUsadas];
        piezasUsadas++;

        p.color = color;
        p.sortingOrder = orden;
        Colocar(p, x - ancho / 2f, y + alto / 2f, ancho, alto, true);
    }

    // Coloca una pieza a partir de su esquina de arriba a la izquierda.
    private void Colocar(SpriteRenderer p, float izq, float arriba, float ancho, float alto, bool visible)
    {
        p.gameObject.SetActive(visible);
        p.transform.position = new Vector3(izq + ancho / 2f, arriba - alto / 2f, 0f);

        // El cuadrado mide 4 x 4: dividimos entre 4 para que mida lo que pedimos.
        p.transform.localScale = new Vector3(ancho / 4f, alto / 4f, 1f);
    }

    // Crea un cuadrado de color colgado de este objeto.
    private SpriteRenderer CrearPieza(Color color, int orden)
    {
        SpriteRenderer r = new GameObject("Pieza").AddComponent<SpriteRenderer>();
        r.transform.SetParent(transform, false);
        r.sprite = cuadrado;
        r.color = color;
        r.sortingOrder = orden;
        return r;
    }
}

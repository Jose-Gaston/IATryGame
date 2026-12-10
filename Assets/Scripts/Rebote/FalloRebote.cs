using System.Collections.Generic;  // List, para guardar muchas piezas
using UnityEngine;                  // Lo básico de Unity

// El bug de Rebote. A partir de tu punto 2 el juego empieza a romperse,
// y cada punto tuyo lo rompe un poco más (nivel 1, 2 y 3):
//   - Agujeros por los que se ve el terminal verde que hay debajo.
//   - Las líneas de arriba y abajo se parten a trozos.
//   - El rival retrocede hacia el borde.
//   - Nivel 2: el marcador del rival falla, la pelota deja un rastro
//     y una franja de la pantalla se desplaza (un "desgarro").
// Reglas: tu pala nunca se rompe, la pelota siempre se ve y nada parpadea
// deprisa (los cambios van a saltos lentos, por las personas con epilepsia).
//
// No usa dibujos nuevos: todo está hecho con el cuadradito blanco, pintado de
// colores, y con cámaras extra para los desgarros.

public class FalloRebote : MonoBehaviour
{
    [Header("Piezas del juego")]
    [SerializeField] private Transform palaRival;
    [SerializeField] private Transform pelota;
    [SerializeField] private Transform[] rayas;           // Las rayas del centro.
    [SerializeField] private SpriteRenderer marcadorRival; // Las unidades del rival.
    [SerializeField] private Sprite[] numeros;             // Del 0 al 9.
    [SerializeField] private Sprite cuadrado;              // El dibujo blanco de 4 x 4.
    [SerializeField] private Sprite dibujoPelota;
    [SerializeField] private Camera camaraPrincipal;

    [Header("Ajustes")]
    [Tooltip("Con cuántos puntos tuyos empieza el bug.")]
    [SerializeField] private int puntoInicio = 2;

    [Tooltip("Segundos entre un cambio y el siguiente. No bajar de 0,3: se volvería un parpadeo.")]
    [SerializeField] private float ritmo = 0.4f;

    [Tooltip("Cuántos píxeles retrocede el rival en cada nivel (0, 1, 2 y 3).")]
    [SerializeField] private float[] retroceso = { 0f, 6f, 13f, 20f };

    // Los colores del juego. "readonly" significa que no cambian nunca.
    private static readonly Color Fondo = new Color32(27, 26, 32, 255);
    private static readonly Color Crema = new Color32(240, 228, 200, 255);
    private static readonly Color Verde = new Color32(72, 181, 111, 255);
    private static readonly Color VerdeOscuro = new Color32(31, 107, 63, 255);
    private static readonly Color Terminal = new Color32(7, 20, 13, 255);

    private int nivel;                  // 0 = todo bien. 3 = casi roto.
    private int puntosRival;            // Para saber qué número tocaría.
    private float reloj;                // Cuenta el tiempo hasta el siguiente cambio.
    private float xRival;               // Dónde estaba el rival al principio.
    private float[] xRayas;             // Dónde estaba cada raya al principio.

    // Todas las piezas que creamos. Se reutilizan: así no creamos y borramos
    // objetos sin parar, que es lento.
    private readonly List<SpriteRenderer> piezas = new List<SpriteRenderer>();
    private int piezasUsadas;

    private SpriteRenderer[] rastro;    // Las tres pelotas fantasma.
    private readonly Vector3[] posicionesPelota = new Vector3[12];
    private Camera[] desgarros;         // Cámaras que enseñan una franja movida.
    private Camera camaraEstable;       // Vuelve a dibujar la pelota y tu pala encima de todo.

    private void Awake()
    {
        xRival = palaRival.position.x;

        xRayas = new float[rayas.Length];
        for (int i = 0; i < rayas.Length; i++)
        {
            xRayas[i] = rayas[i].localPosition.x;
        }

        // El rastro: tres pelotas oscuras, cada una más pequeña.
        rastro = new SpriteRenderer[3];
        for (int i = 0; i < rastro.Length; i++)
        {
            rastro[i] = CrearPieza("Rastro", dibujoPelota, VerdeOscuro, 1);
            rastro[i].transform.localScale = Vector3.one * (0.8f - i * 0.2f);
            rastro[i].gameObject.SetActive(false);
        }

        // Dos cámaras para los desgarros. Copian la principal y luego cada una
        // enseña solo una franja estrecha, desplazada hacia un lado.
        desgarros = new Camera[2];
        for (int i = 0; i < desgarros.Length; i++)
        {
            Camera c = new GameObject("Desgarro").AddComponent<Camera>();
            c.CopyFrom(camaraPrincipal);
            c.depth = camaraPrincipal.depth + 1 + i;   // Se dibuja encima.
            c.enabled = false;
            desgarros[i] = c;
        }

        // Una capa (layer) es una etiqueta para decidir qué ve cada cámara.
        // La pelota y tu pala están en la capa "Estable": los desgarros no las ven,
        // y esta última cámara las dibuja encima de todo, siempre en su sitio.
        int capa = LayerMask.NameToLayer("Estable");

        // NameToLayer da -1 si la capa no existe. Entonces no hacemos nada.
        if (capa >= 0)
        {
            // "1 << capa" es la forma de escribir "solo esta capa" en una máscara.
            int soloEstable = 1 << capa;

            foreach (Camera c in desgarros)
            {
                // "~" le da la vuelta: todas las capas MENOS la estable.
                c.cullingMask = ~soloEstable;
            }

            camaraEstable = new GameObject("CamaraEstable").AddComponent<Camera>();
            camaraEstable.CopyFrom(camaraPrincipal);
            camaraEstable.cullingMask = soloEstable;
            camaraEstable.clearFlags = CameraClearFlags.Depth;   // No borra lo de debajo.
            camaraEstable.depth = camaraPrincipal.depth + 10;
            camaraEstable.enabled = false;
        }
    }

    // La llama el partido cuando cambian los puntos.
    public void CambiarNivel(int puntosJugador, int puntosDelRival)
    {
        // En el modo minijuegos (infinito) no hay bug: solo el juego.
        if (Minijuegos.Activo)
        {
            return;
        }
        puntosRival = puntosDelRival;

        // Desde el punto de inicio (2): con 2 es nivel 1, con 3 nivel 2 y con 4
        // o más nivel 3. Clamp lo deja entre 0 (sin bug) y 3 (lo peor).
        int nuevo = Mathf.Clamp(puntosJugador - puntoInicio + 1, 0, 3);

        if (nuevo != nivel)
        {
            nivel = nuevo;
            reloj = 0f;
            Romper();
        }
    }

    // Apaga el bug del todo. La llama la rotura del rival al ganar.
    public void Apagar()
    {
        nivel = 0;

        foreach (SpriteRenderer p in piezas)
        {
            p.gameObject.SetActive(false);
        }

        foreach (SpriteRenderer r in rastro)
        {
            r.gameObject.SetActive(false);
        }

        foreach (Camera c in desgarros)
        {
            c.enabled = false;
        }

        if (camaraEstable != null)
        {
            camaraEstable.enabled = false;
        }

        enabled = false;   // Deja de ejecutar Update.
    }

    private void Update()
    {
        if (nivel == 0)
        {
            return;
        }

        // Guardamos por dónde pasa la pelota para dibujar el rastro detrás.
        for (int i = posicionesPelota.Length - 1; i > 0; i--)
        {
            posicionesPelota[i] = posicionesPelota[i - 1];
        }
        posicionesPelota[0] = pelota.position;

        for (int i = 0; i < rastro.Length; i++)
        {
            rastro[i].gameObject.SetActive(nivel >= 2 && pelota.gameObject.activeInHierarchy);
            rastro[i].transform.position = posicionesPelota[(i + 1) * 3];
        }

        // Cada "ritmo" segundos, el fallo cambia de forma.
        reloj += Time.deltaTime;
        if (reloj >= ritmo)
        {
            reloj = 0f;
            Romper();
        }

        ColocarDesgarros();
    }

    // Vuelve a dibujar todo el fallo, un poco distinto cada vez.
    private void Romper()
    {
        // Escondemos las piezas de la vez anterior y empezamos de cero.
        foreach (SpriteRenderer p in piezas)
        {
            p.gameObject.SetActive(false);
        }
        piezasUsadas = 0;

        // El rival retrocede: se acerca al borde de la derecha.
        Vector3 r = palaRival.position;
        palaRival.position = new Vector3(xRival + retroceso[nivel], r.y, r.z);

        // Agujeros: más cuanto peor está todo.
        int agujeros = new[] { 0, 2, 4, 6 }[nivel];
        for (int i = 0; i < agujeros; i++)
        {
            // Random.Range con números enteros nunca llega al último: de -200 a 199.
            float x = Random.Range(-200, 200);
            float y = Random.Range(-100, 90);
            Agujero(x, y, Random.Range(4, 9) * 4, Random.Range(3, 6) * 4);
        }

        // Las líneas de arriba y abajo: tapamos trozos con el color del fondo
        // y pintamos otros de verde. Así parecen rotas sin tocar las de verdad.
        foreach (float y in new[] { 121f, -121f })
        {
            for (float x = -236f; x < 240f; x += 8f)
            {
                float azar = Random.value;   // Un número al azar entre 0 y 1.

                if (nivel >= 2 && azar < 0.12f * nivel)
                {
                    Rectangulo(x, y, 8, 4, Fondo, 1);
                }
                else if (azar > 1f - 0.06f * nivel)
                {
                    Rectangulo(x, y, 8, 4, Verde, 1);
                }
            }
        }

        // Rayas del centro: desde el nivel 2 se mueven un poco, y en el 3 alguna se pone verde.
        for (int i = 0; i < rayas.Length; i++)
        {
            float mover = nivel >= 2 && Random.value < 0.25f ? (Random.value < 0.5f ? -2f : 2f) : 0f;
            Vector3 p = rayas[i].localPosition;
            rayas[i].localPosition = new Vector3(xRayas[i] + mover, p.y, p.z);
            rayas[i].GetComponent<SpriteRenderer>().color = nivel >= 3 && Random.value < 0.3f ? Verde : Crema;
        }

        // El rival: algún trozo de su pala se vuelve verde.
        if (nivel >= 2)
        {
            for (float y = -18f; y < 20f; y += 2f)
            {
                if (Random.value < 0.1f * nivel)
                {
                    Rectangulo(palaRival.position.x + 2f, palaRival.position.y + y, 8, 2, Verde, 3);
                }
            }
        }

        // El marcador del rival: a veces enseña un número que no es, en verde.
        bool equivocado = nivel >= 2 && Random.value < 0.35f;
        int unidades = puntosRival % 10;
        marcadorRival.sprite = numeros[equivocado ? (unidades + 3) % 10 : unidades];
        marcadorRival.color = equivocado ? Verde : Crema;
    }

    // Un agujero: un rectángulo oscuro con trocitos de "código" verde dentro.
    private void Agujero(float x, float y, int ancho, int alto)
    {
        Rectangulo(x, y, ancho, alto, Terminal, 1);

        for (int j = 1; j < alto - 1; j += 3)
        {
            for (int i = 1; i < ancho - 2; i += 4)
            {
                float azar = Random.value;
                if (azar < 0.55f)
                {
                    Color color = azar < 0.2f ? Verde : VerdeOscuro;
                    Rectangulo(x - ancho / 2f + i + 1, y + alto / 2f - j, azar < 0.3f ? 2 : 1, 1, color, 1);
                }
            }
        }
    }

    // Pinta un rectángulo de un color, con su centro en (x, y).
    private void Rectangulo(float x, float y, float ancho, float alto, Color color, int orden)
    {
        // Si ya no quedan piezas libres, creamos una nueva y la guardamos.
        if (piezasUsadas == piezas.Count)
        {
            piezas.Add(CrearPieza("Pieza", cuadrado, color, orden));
        }

        SpriteRenderer pieza = piezas[piezasUsadas];
        piezasUsadas++;

        pieza.gameObject.SetActive(true);
        pieza.color = color;
        pieza.sortingOrder = orden;
        pieza.transform.position = new Vector3(x, y, 0f);

        // El cuadrado mide 4 x 4, así que dividimos entre 4 para que mida lo que pedimos.
        pieza.transform.localScale = new Vector3(ancho / 4f, alto / 4f, 1f);
    }

    // Crea un objeto con un dibujo, colgado de este.
    private SpriteRenderer CrearPieza(string nombre, Sprite dibujo, Color color, int orden)
    {
        SpriteRenderer r = new GameObject(nombre).AddComponent<SpriteRenderer>();
        r.transform.SetParent(transform, false);
        r.sprite = dibujo;
        r.color = color;
        r.sortingOrder = orden;
        return r;
    }

    // Los desgarros: cámaras que enseñan una franja del juego movida hacia un lado.
    private void ColocarDesgarros()
    {
        // Nivel 2: un desgarro. Nivel 3: dos.
        int cuantos = Mathf.Max(0, nivel - 1);
        Rect pantalla = camaraPrincipal.pixelRect;
        float pixel = pantalla.height / Escala.AltoBase;   // Cuántos píxeles reales mide uno nuestro.

        // La cámara estable solo hace falta si hay desgarros, y ocupa lo mismo que la principal.
        if (camaraEstable != null)
        {
            camaraEstable.enabled = cuantos > 0;
            camaraEstable.pixelRect = pantalla;
        }

        for (int i = 0; i < desgarros.Length; i++)
        {
            Camera c = desgarros[i];
            c.enabled = i < cuantos;

            if (!c.enabled)
            {
                continue;
            }

            // La franja cambia de sitio con el mismo ritmo lento que lo demás.
            // Usamos el nivel y el número de la franja para que cada una vaya a su aire.
            float semilla = Mathf.Floor(Time.time / ritmo) + i * 7.3f;
            float centro = Mathf.Floor(Mathf.PerlinNoise(semilla, nivel) * 180f) - 90f;
            float alto = 3f + i * 2f;
            float desplazamiento = 6f + i * 3f;

            // La franja empieza a 40 píxeles del borde izquierdo: tu pala no se toca.
            const float inicio = 40f;
            c.pixelRect = new Rect(
                pantalla.x + inicio * pixel,
                pantalla.y + (Escala.AltoBase / 2f + centro - alto / 2f) * pixel,
                (Escala.AnchoBase - inicio) * pixel,
                alto * pixel);

            // Una cámara ortográfica enseña el doble de su tamaño en alto.
            c.orthographicSize = alto / 2f;

            // Si movemos la cámara a la izquierda, lo que se ve se va a la derecha.
            float centroX = -Escala.AnchoBase / 2f + inicio + (Escala.AnchoBase - inicio) / 2f;
            c.transform.position = new Vector3(centroX - desplazamiento, centro, -10f);
        }
    }
}

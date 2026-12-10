using System;                       // Action: una función guardada en una variable
using System.Collections.Generic;   // List, listas que pueden crecer
using UnityEngine;                  // Lo básico de Unity
using UnityEngine.UI;               // Text e Image, la interfaz

// La base de los menús con pinta de terminal verde: el menú de inicio y la
// pausa. Aquí está todo lo que comparten, para no escribirlo dos veces:
//   - una lista de opciones con un ">" delante de la elegida,
//   - moverse con teclado, ratón o dedo, y elegir,
//   - ayudas para escribir textos y pintar rectángulos en el lienzo,
//   - las líneas de volumen y la casilla de pantalla completa.
//
// "abstract" quiere decir que esta clase no se usa sola: hay que hacer otra
// que la "herede" (Menu y Pausa) y rellene lo que falta, como Volver().
// Lo que es "protected" solo lo ven esta clase y las que heredan de ella.
//
// Las posiciones están en píxeles del dibujo (480 x 270), contando desde
// ARRIBA a la izquierda, igual que en las maquetas.

public abstract class Terminal : MonoBehaviour
{
    [Header("Interfaz")]
    [Tooltip("El hueco de 480 x 270 del Canvas donde se dibuja todo.")]
    [SerializeField] protected RectTransform lienzo;
    [SerializeField] protected Font fuente;

    // Cada línea del menú que se puede elegir.
    protected class Opcion
    {
        public string texto;
        public float x, y;          // Arriba a la izquierda del texto, en píxeles del dibujo.
        public float xCursor;       // Dónde va el ">" cuando está elegida.
        public bool gris;           // Se ve, pero no se puede elegir.
        public Action elegir;       // Lo que pasa al pulsarla.
        public Action<int> cambiar; // Lo que pasa con izquierda (-1) y derecha (+1). Puede no tener.
        public Text etiqueta;       // El texto ya creado en pantalla.
        // Para los botones con dibujo (no una línea de texto): el rectángulo
        // que se puede pulsar, en píxeles del dibujo. Si no tiene, se usa la
        // franja de su línea de texto.
        public bool conZona;
        public Rect zona;
    }

    // Colores del terminal, los mismos de las maquetas.
    protected static readonly Color Verde = Hex(0x9fe8b8);      // Opción elegida.
    protected static readonly Color Oscuro = Hex(0x3f7a55);     // Opción normal y títulos.
    protected static readonly Color Gris = Hex(0x5c6e63);       // Lo que aún no se puede usar.
    protected static readonly Color Pantallita = Hex(0x0d1a12); // El fondo del terminal.

    // Claves con las que se guardan las opciones en el ordenador del jugador.
    public const string ClaveMusica = "VolumenMusica";
    public const string ClaveEfectos = "VolumenEfectos";

    protected readonly List<Opcion> opciones = new List<Opcion>();
    protected int elegida = -1;           // Qué opción está marcada ahora.
    protected RectTransform contenido;    // Padre de lo que se dibuja: se borra al cambiar de pantalla.
    protected float bordeDerecho = 480f;  // Hasta dónde llega la franja que se puede pulsar de cada opción.
    private Text cursor;                  // El ">".
    private Vector3 ultimoRaton;          // Para saber si el ratón se ha movido.

    // Cada menú dice qué hace "volver" (Escape) en la pantalla en la que está.
    protected abstract void Volver();

    // ------------------------------------------------------------------
    // Montar pantallas
    // ------------------------------------------------------------------

    // Crea el hueco donde va todo lo de cada pantalla, ocupando el lienzo entero.
    protected void CrearContenido()
    {
        contenido = new GameObject("Contenido", typeof(RectTransform)).GetComponent<RectTransform>();
        contenido.SetParent(lienzo, false);
        contenido.anchorMin = Vector2.zero;
        contenido.anchorMax = Vector2.one;
        contenido.offsetMin = contenido.offsetMax = Vector2.zero;
        ultimoRaton = Input.mousePosition;
    }

    // Borra lo de la pantalla anterior y vacía la lista de opciones.
    protected void Limpiar()
    {
        opciones.Clear();
        elegida = -1;
        // Destroy borra al final del fotograma; antes lo sacamos del padre
        // para que no estorbe al crear lo nuevo.
        for (int i = contenido.childCount - 1; i >= 0; i--)
        {
            Transform hijo = contenido.GetChild(i);
            hijo.SetParent(null, false);
            Destroy(hijo.gameObject);
        }
    }

    // Después de apuntar las opciones con Nueva(), las escribe en pantalla
    // y marca la que toca.
    protected void CrearOpciones(int marcar)
    {
        foreach (Opcion o in opciones)
        {
            o.etiqueta = Texto(o.texto, o.x, o.y, Oscuro);
        }
        cursor = Texto(">", 0f, 0f, Verde);
        cursor.gameObject.SetActive(false);

        elegida = -1;
        if (opciones.Count > 0)
        {
            int i = Mathf.Clamp(marcar, 0, opciones.Count - 1);
            if (opciones[i].gris)
            {
                Mover(1);   // Si la pedida está gris, la siguiente que se pueda.
            }
            else
            {
                Marcar(i);
            }
        }
    }

    // Apunta una opción nueva en la lista.
    protected Opcion Nueva(string texto, float x, float y, Action elegir)
    {
        Opcion o = new Opcion { texto = texto, x = x, y = y, xCursor = x - 9f, elegir = elegir };
        opciones.Add(o);
        return o;
    }

    // Una línea de volumen con 5 rayitas a partir de xBarras. Se cambia con
    // izquierda/derecha, o pulsando (cada pulsación sube una y después de 5
    // vuelve a 0). "redibujar" vuelve a montar la pantalla con esta opción marcada.
    protected void Volumen(string nombre, string clave, float x, float y, float xBarras, Action<int> redibujar)
    {
        int nivel = PlayerPrefs.GetInt(clave, 4);
        int indice = opciones.Count;   // Su número en la lista, para volver a marcarla.

        Opcion o = Nueva(nombre, x, y, () =>
        {
            PlayerPrefs.SetInt(clave, (PlayerPrefs.GetInt(clave, 4) + 1) % 6);
            redibujar(indice);
        });
        o.cambiar = d =>
        {
            PlayerPrefs.SetInt(clave, Mathf.Clamp(PlayerPrefs.GetInt(clave, 4) + d, 0, 5));
            redibujar(indice);
        };

        for (int k = 0; k < 5; k++)
        {
            Caja(xBarras + k * 9f, y + 3f, 7f, 6f, k < nivel ? Verde : Oscuro, contenido);
        }
    }

    // La línea de pantalla completa con su casilla en xCasilla. En el móvil
    // no hay ventana que agrandar, así que allí no se pone y devuelve false.
    protected bool PantallaCompleta(float x, float y, float xCasilla, Action<int> redibujar)
    {
        if (Application.isMobilePlatform)
        {
            return false;
        }
        int indice = opciones.Count;
        Action cambiar = () =>
        {
            // En la web, el navegador solo deja ponerla justo después de un
            // clic o una tecla, y Unity se encarga de eso. El cambio llega un
            // poco después, así que redibujamos con un pequeño retraso.
            Screen.fullScreen = !Screen.fullScreen;
            StartCoroutine(RedibujarLuego(redibujar, indice));
        };
        Opcion o = Nueva("Pantalla completa", x, y, cambiar);
        o.cambiar = d => cambiar();

        // La casilla: un cuadro con un punto dentro si está activada.
        Caja(xCasilla, y + 2f, 8f, 8f, Oscuro, contenido);
        Caja(xCasilla + 1f, y + 3f, 6f, 6f, Pantallita, contenido);
        if (Screen.fullScreen)
        {
            Caja(xCasilla + 2f, y + 4f, 4f, 4f, Verde, contenido);
        }
        return true;
    }

    // La línea "Silenciar todo", con la nota a la derecha (tachada si está
    // puesto). Hace lo mismo que el botón de arriba a la derecha.
    protected void Silenciar(float x, float y, float xNota, Action<int> redibujar)
    {
        int indice = opciones.Count;
        Action cambiar = () =>
        {
            Sonido.Silencio = !Sonido.Silencio;
            redibujar(indice);
        };
        Opcion o = Nueva("Silenciar todo", x, y, cambiar);
        o.cambiar = d => cambiar();
        Nota(xNota, y - 2f, Sonido.Silencio, contenido);
    }

    // Los píxeles de la nota musical (8 x 7), "#" = pintado.
    private static readonly string[] DibujoNota =
    {
        "...####.",
        "...#..#.",
        "...#..#.",
        "...#....",
        ".###....",
        "####....",
        ".##.....",
    };

    // El botón de la nota: un cuadradito de 14 x 14 como el de la pausa, con
    // la nota verde. Si "apagado", la nota se pone gris y una raya roja la
    // tacha. Devuelve el fondo (las demás piezas van dentro).
    protected static Image Nota(float x, float y, bool apagado, RectTransform padre)
    {
        Image fondo = Caja(x, y, 14f, 14f, new Color(8f / 255f, 6f / 255f, 16f / 255f, 0.6f), padre);
        List<Image> piezas = new List<Image>
        {
            Caja(x, y, 14f, 1f, Oscuro, padre),          // Borde de arriba.
            Caja(x, y + 13f, 14f, 1f, Oscuro, padre),    // Abajo.
            Caja(x, y, 1f, 14f, Oscuro, padre),          // Izquierda.
            Caja(x + 13f, y, 1f, 14f, Oscuro, padre),    // Derecha.
        };
        Color color = apagado ? Gris : Verde;
        for (int fila = 0; fila < DibujoNota.Length; fila++)
        {
            for (int col = 0; col < DibujoNota[fila].Length; col++)
            {
                if (DibujoNota[fila][col] == '#')
                {
                    piezas.Add(Caja(x + 3f + col, y + 3f + fila, 1f, 1f, color, padre));
                }
            }
        }
        if (apagado)
        {
            // La raya roja, en diagonal de arriba a la izquierda a abajo a la derecha.
            for (int k = 0; k < 10; k++)
            {
                piezas.Add(Caja(x + 2f + k, y + 2f + k, 2f, 1f, Hex(0xe8584a), padre));
            }
        }
        foreach (Image p in piezas)
        {
            p.transform.SetParent(fondo.transform, true);
        }
        return fondo;
    }

    private System.Collections.IEnumerator RedibujarLuego(Action<int> redibujar, int indice)
    {
        // "Realtime": cuenta segundos de verdad aunque el juego esté en pausa.
        yield return new WaitForSecondsRealtime(0.15f);
        redibujar(indice);
    }

    // ------------------------------------------------------------------
    // Manejo: teclado, ratón y dedo
    // ------------------------------------------------------------------

    // Lo llaman Menu y Pausa en su Update mientras su menú está abierto.
    protected void ManejarEntrada()
    {
        // Teclado: arriba, abajo, izquierda, derecha, elegir y volver.
        if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W)) Mover(-1);
        if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) Mover(1);
        if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) Cambiar(-1);
        if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) Cambiar(1);
        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)
            || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Z))
        {
            Elegir();
            return;
        }
        if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Backspace))
        {
            Volver();
            return;
        }

        // Ratón: si se ha movido, marca la opción que tiene debajo.
        // Al hacer clic (o tocar con el dedo), la elige.
        int debajo = OpcionBajoRaton();
        if (Input.mousePosition != ultimoRaton)
        {
            ultimoRaton = Input.mousePosition;
            if (debajo >= 0)
            {
                Marcar(debajo);
            }
        }
        if (Input.GetMouseButtonDown(0) && debajo >= 0)
        {
            Marcar(debajo);
            Elegir();
        }
    }

    // Sube o baja por la lista saltándose las opciones grises.
    protected void Mover(int paso)
    {
        if (opciones.Count == 0) return;
        int i = elegida < 0 ? (paso > 0 ? -1 : 0) : elegida;
        for (int vueltas = 0; vueltas < opciones.Count; vueltas++)
        {
            // El "+ opciones.Count" evita números negativos al subir desde la primera.
            i = (i + paso + opciones.Count) % opciones.Count;
            if (!opciones[i].gris)
            {
                Marcar(i);
                return;
            }
        }
    }

    // Izquierda o derecha: si la opción sabe cambiar (un volumen), cambia;
    // si no, se mueve a la opción de al lado (como en "Sí / No").
    private void Cambiar(int d)
    {
        if (elegida >= 0 && opciones[elegida].cambiar != null)
        {
            opciones[elegida].cambiar(d);
        }
        else
        {
            Mover(d);
        }
    }

    protected void Elegir()
    {
        if (elegida >= 0 && !opciones[elegida].gris && opciones[elegida].elegir != null)
        {
            Sonido.Efecto("Clic");
            opciones[elegida].elegir();
        }
    }

    // Pinta la opción i como elegida: verde y con el ">" delante.
    protected void Marcar(int i)
    {
        if (i == elegida || opciones[i].gris) return;
        elegida = i;
        for (int k = 0; k < opciones.Count; k++)
        {
            Opcion o = opciones[k];
            o.etiqueta.color = o.gris ? Gris : (k == elegida ? Verde : Oscuro);
        }
        // Los botones con dibujo no llevan ">": se marcan con su borde.
        cursor.gameObject.SetActive(!opciones[i].conZona);
        Colocar(cursor.rectTransform, opciones[i].xCursor, opciones[i].y);
        AlMarcar(i);
    }

    // Se llama cada vez que cambia la opción elegida. "virtual" quiere decir
    // que un menú hijo puede cambiarlo (con "override") para hacer algo más,
    // como enseñar una explicación de la opción. Aquí no hace nada.
    protected virtual void AlMarcar(int i)
    {
    }

    // ¿Qué opción hay debajo del ratón? -1 si ninguna.
    private int OpcionBajoRaton()
    {
        Vector2 p = RatonEnDibujo();
        for (int i = 0; i < opciones.Count; i++)
        {
            Opcion o = opciones[i];
            if (o.conZona)
            {
                if (o.zona.Contains(p))
                {
                    return i;
                }
                continue;   // "continue" salta a la siguiente opción.
            }
            // Cada opción ocupa una franja de 13 píxeles de alto. A lo ancho
            // va desde el cursor hasta "bordeDerecho"; si hay varias en la
            // misma línea (Sí / No), cada una llega hasta la siguiente.
            float fin = bordeDerecho;
            foreach (Opcion otra in opciones)
            {
                if (otra != o && Mathf.Approximately(otra.y, o.y) && otra.xCursor > o.xCursor)
                {
                    fin = Mathf.Min(fin, otra.xCursor - 2f);
                }
            }
            if (p.x >= o.xCursor - 2f && p.x <= fin && p.y >= o.y - 1f && p.y <= o.y + 12f)
            {
                return i;
            }
        }
        return -1;
    }

    // La posición del ratón (o del dedo) en píxeles del dibujo, desde arriba a la izquierda.
    protected Vector2 RatonEnDibujo()
    {
        return EnDibujo(Input.mousePosition);
    }

    // Pasa un punto de la pantalla real a píxeles del dibujo. El lienzo
    // mide 480 x 270 y tiene el 0, 0 en el centro y la Y hacia arriba.
    protected Vector2 EnDibujo(Vector2 pantalla)
    {
        Vector2 local;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(lienzo, pantalla, null, out local);
        return new Vector2(local.x + 240f, 135f - local.y);
    }

    // ------------------------------------------------------------------
    // Ayudas para crear cosas en el lienzo
    // ------------------------------------------------------------------

    // Escribe un texto con la fuente del juego. (x, y) es su esquina de
    // arriba a la izquierda (o el centro de arriba, si va centrado).
    protected Text Texto(string s, float x, float y, Color color, TextAnchor alineado = TextAnchor.UpperLeft)
    {
        Text t = new GameObject("Texto", typeof(RectTransform)).AddComponent<Text>();
        t.transform.SetParent(contenido, false);
        t.font = fuente;
        t.fontSize = 11;
        t.color = color;
        t.text = Idioma.T(s);   // Traducido al idioma elegido (si está en la tabla).
        t.alignment = alineado;
        // Overflow: el texto no se corta ni salta de línea aunque no quepa en su caja.
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        RectTransform rt = t.rectTransform;
        rt.sizeDelta = new Vector2(0f, 11f);
        rt.pivot = alineado == TextAnchor.UpperCenter ? new Vector2(0.5f, 1f) : new Vector2(0f, 1f);
        Colocar(rt, x, y);
        return t;
    }

    // Un rectángulo de color (o un dibujo, si luego se le pone sprite).
    protected static Image Caja(float x, float y, float w, float h, Color color, RectTransform padre)
    {
        Image img = new GameObject("Caja", typeof(RectTransform)).AddComponent<Image>();
        img.transform.SetParent(padre, false);
        img.color = color;
        img.raycastTarget = false;
        RectTransform rt = img.rectTransform;
        rt.pivot = new Vector2(0f, 1f);
        rt.sizeDelta = new Vector2(w, h);
        Colocar(rt, x, y);
        return img;
    }

    // Un panel de terminal: borde gris verdoso y fondo verde muy oscuro con
    // rayas, como un monitor viejo.
    protected void Panel(float x, float y, float w, float h)
    {
        Caja(x - 2f, y - 2f, w + 4f, h + 4f, Hex(0x2a3a30), contenido);
        Caja(x, y, w, h, Pantallita, contenido);
        Color raya = new Color(0f, 0f, 0f, 0.25f);
        for (float yy = y; yy < y + h; yy += 2f)
        {
            Caja(x, yy, w, 1f, raya, contenido);
        }
    }

    // Pone algo en (x, y) del dibujo. El lienzo tiene el 0, 0 en el centro y
    // la Y hacia arriba; el dibujo, en la esquina de arriba y la Y hacia abajo.
    protected static void Colocar(RectTransform rt, float x, float y)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(x - 240f, 135f - y);
    }

    // Convierte un color escrito como 0xRRGGBB en un Color de Unity.
    protected static Color Hex(int rgb)
    {
        return new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f);
    }
}

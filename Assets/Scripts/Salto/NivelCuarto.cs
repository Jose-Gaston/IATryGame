using System.Collections;              // IEnumerator
using System.Collections.Generic;      // List
using UnityEngine;                     // Lo básico de Unity

// Salto, nivel 2: tu habitación vista en grande. Andas por encima de la mesa
// entre libros, una taza, teclas y lápices. Los enemigos son los PNG de las
// compras estafa de la intro, que han cobrado vida.
//
// Al empezar el virus pregunta si te suena el sitio, y al ver los primeros
// PNG se burla de ellos. Al cruzar el hueco entre las dos mesas empieza el bug:
//   - El suelo se borra detrás de ti: ya no se puede volver atrás.
//   - avion.png te sigue volando. Si lo pisas, vuelve al rato.
//   - Algunas monedas son falsas: tiemblan y se convierten en calcetin.png.
// El pingüino de peluche te hace rebotar muy alto. Al final entras en el
// tubo del póster.

public class NivelCuarto : NivelSalto
{
    [Header("Enemigos (los PNG)")]
    [SerializeField] private Sprite[] calcetin = new Sprite[2];
    [SerializeField] private Sprite[] patito = new Sprite[2];
    [SerializeField] private Sprite[] cactus = new Sprite[2];
    [SerializeField] private Sprite[] grapadora = new Sprite[2];
    [SerializeField] private Sprite[] avion = new Sprite[2];
    [SerializeField] private Sprite grapa;

    [Header("Objetos")]
    [SerializeField] private Sprite pinguino;
    [SerializeField] private Sprite pinguinoAplastado;
    [SerializeField] private Sprite tubo;
    [SerializeField] private Sprite ventana;
    [SerializeField] private Sprite poster;
    [SerializeField] private Sprite estanteria;

    [Header("El virus")]
    [TextArea] [SerializeField] private string fraseFamiliar = "> ¿Te resulta familiar este sitio?";
    [TextArea] [SerializeField] private string frasePng =
        "> He encontrado esto por tu ordenador.\n> ¿Por qué guardas PNG de cosas? ¿Estás bien?";
    [Tooltip("x a partir de la que el virus habla de los PNG.")]
    [SerializeField] private float xFrasePng = 200f;
    [Tooltip("x a partir de la que empieza el bug.")]
    [SerializeField] private float xBug = 1060f;
    [Tooltip("Píxeles por detrás de lo más lejos que has llegado a partir de los que se borra el suelo.")]
    [SerializeField] private float distanciaBorrado = 120f;
    [SerializeField] private float rebotePinguino = 470f;

    private const float Suelo = DibujoSalto.SueloY;
    private static readonly Color Verde = new Color32(72, 181, 111, 255);
    private static readonly Color Crema = new Color32(242, 239, 230, 255);

    private readonly List<(SpriteRenderer r, Vector2 pie)> pinguinos = new List<(SpriteRenderer, Vector2)>();
    private SpriteRenderer dibujoTubo;
    private Vector2 bocaTubo;
    private bool bug;
    private float masLejos;
    private bool entrando;

    protected override void Construir()
    {
        // --- La mesa: baldosas de madera de 12 px que el bug puede borrar.
        Mesa(-264f, 1000f);
        Mesa(1048f, 1700f);
        Mesa(1748f, 2800f);

        // --- Primera mesa (antes del bug).
        Libros(140f, new[] { 44f, 40f, 46f }, new[] { "#c45a4a", "#5a86a0", "#6f9a5a" });
        Taza(420f);
        Tecla(560f, Suelo + 18f); Tecla(576f, Suelo + 32f); Tecla(592f, Suelo + 46f);
        Lapiz(640f, 700f, Suelo + 70f);
        Pinguino(830f);
        Regla(880f, 980f, Suelo + 118f);

        Fila(130f, Suelo + 44f, 4);
        Fila(646f, Suelo + 82f, 5);
        Fila(890f, Suelo + 130f, 8);

        Png(EnemigoSalto.Forma.Saltarin, calcetin, 300f, Suelo, new Color32(232, 88, 74, 255));
        Png(EnemigoSalto.Forma.Andante, patito, 520f, Suelo, new Color32(255, 216, 74, 255));
        Png(EnemigoSalto.Forma.Pincho, cactus, 720f, Suelo, new Color32(95, 176, 74, 255));
        Png(EnemigoSalto.Forma.Tirador, grapadora, 960f, Suelo, new Color32(74, 106, 208, 255));

        // --- Segunda mesa (con el bug).
        Libros(1300f, new[] { 50f, 46f, 52f, 44f, 48f }, new[] { "#c98a3f", "#c45a4a", "#5a86a0", "#6f9a5a", "#8a4fc9" });
        Tecla(1260f, Suelo + 22f);
        Lapiz(1420f, 1480f, Suelo + 60f);
        Taza(1600f);
        Tecla(1690f, Suelo + 26f);
        // tercera parte, tras otro hueco
        Lapiz(1860f, 1920f, Suelo + 55f);
        Pinguino(2150f);
        Libros(2240f, new[] { 46f, 44f, 50f, 42f, 48f, 44f, 46f, 40f, 44f },
               new[] { "#c45a4a", "#5a86a0", "#6f9a5a", "#c98a3f", "#8a4fc9", "#c45a4a", "#5a86a0", "#6f9a5a", "#c98a3f" });
        Tecla(2540f, Suelo + 18f); Tecla(2556f, Suelo + 34f);

        Fila(1306f, Suelo + 64f, 4, falsas: true);
        Fila(1426f, Suelo + 72f, 5);
        Fila(1560f, Suelo + 12f, 4, falsas: true);
        Fila(1866f, Suelo + 67f, 5);
        Fila(2000f, Suelo + 12f, 4, falsas: true);
        Fila(2246f, Suelo + 104f, 4);
        Fila(2420f, Suelo + 12f, 4, falsas: true);

        Png(EnemigoSalto.Forma.Andante, patito, 1150f, Suelo, new Color32(255, 216, 74, 255));
        Png(EnemigoSalto.Forma.Tirador, grapadora, 1300f, Suelo + 50f, new Color32(74, 106, 208, 255));
        Png(EnemigoSalto.Forma.Pincho, cactus, 1500f, Suelo, new Color32(95, 176, 74, 255));
        Png(EnemigoSalto.Forma.Saltarin, calcetin, 1660f, Suelo, new Color32(232, 88, 74, 255));
        Png(EnemigoSalto.Forma.Andante, patito, 1820f, Suelo, new Color32(255, 216, 74, 255));
        Png(EnemigoSalto.Forma.Tirador, grapadora, 1990f, Suelo, new Color32(74, 106, 208, 255));
        Png(EnemigoSalto.Forma.Pincho, cactus, 2070f, Suelo, new Color32(95, 176, 74, 255));
        Png(EnemigoSalto.Forma.Saltarin, calcetin, 2360f, Suelo, new Color32(232, 88, 74, 255));
        Png(EnemigoSalto.Forma.Andante, patito, 2470f, Suelo, new Color32(255, 216, 74, 255));

        // --- La pared del fondo: ventanas, el póster del pingüino y la estantería.
        // Se mueven al 30 % de la cámara, así que hay que ponerlos más juntos
        // que el mapa: el que está en x se ve cuando la cámara anda por x / 0,7.
        Lejos(ventana, new Vector2(-120f, 40f), 0.3f, -15);
        Lejos(poster, new Vector2(110f, 50f), 0.3f, -15);
        Lejos(estanteria, new Vector2(330f, 10f), 0.3f, -15);
        Lejos(ventana, new Vector2(560f, 40f), 0.3f, -15);
        Lejos(poster, new Vector2(790f, 50f), 0.3f, -15);
        Lejos(ventana, new Vector2(1020f, 40f), 0.3f, -15);
        Lejos(estanteria, new Vector2(1250f, 10f), 0.3f, -15);
        Lejos(poster, new Vector2(1480f, 50f), 0.3f, -15);
        Lejos(ventana, new Vector2(1710f, 40f), 0.3f, -15);

        // --- La meta: el tubo del póster. Se puede pisar por arriba.
        Vector2 pieTubo = new Vector2(2640f, Suelo);
        dibujoTubo = Decorado(tubo, pieTubo, 5);   // Por delante del cubo, para que se meta dentro.
        Caja(pieTubo + new Vector2(0f, 26f), new Vector2(24f, 52f));
        bocaTubo = pieTubo + new Vector2(0f, 56f);

        jugador.Colocar(new Vector2(-150f, Suelo + 7f));
    }

    // ------------------------------------------------------------ piezas del cuarto

    private void Mesa(float izquierda, float derecha)
    {
        for (float x = izquierda; x < derecha; x += 12f)
        {
            Solido s = Caja(new Vector2(x + 6f, Suelo - 60f), new Vector2(12f, 120f), borrable: true);
            Vector2 c = new Vector2(x + 6f, Suelo - 17.5f);
            s.Dibujos.Add(DibujoSalto.Rect(cuadrado, transform, c, new Vector2(12f, 35f), DibujoSalto.Madera, 1, "Mesa"));
            s.Dibujos.Add(DibujoSalto.Rect(cuadrado, transform, new Vector2(x + 6f, Suelo - 1f), new Vector2(12f, 2f), DibujoSalto.MaderaClara, 2, "Mesa"));
            for (int k = 0; k < 4; k++)
            {
                // Vetas de la madera: una raya cada 7 píxeles.
                s.Dibujos.Add(DibujoSalto.Rect(cuadrado, transform, new Vector2(x + 6f, Suelo - 7.5f - 7f * k), new Vector2(12f, 1f), DibujoSalto.Veta, 2, "Veta"));
            }
        }
    }

    private void Libros(float x, float[] anchos, string[] colores)
    {
        for (int i = 0; i < anchos.Length; i++)
        {
            Color c = Html(colores[i]);
            float y = Suelo + 5f + 10f * i;
            float cx = x + (i % 2) * 3f;
            CajaPintada(new Vector2(cx, y), new Vector2(anchos[i], 10f), c);
            DibujoSalto.Rect(cuadrado, transform, new Vector2(cx, y + 2.5f), new Vector2(anchos[i], 1f), Color.Lerp(c, Color.white, 0.5f), 2, "Libro");
            DibujoSalto.Rect(cuadrado, transform, new Vector2(cx + anchos[i] / 2f - 2f, y), new Vector2(4f, 10f), Crema, 2, "Hojas");
        }
    }

    private void Taza(float x)
    {
        CajaPintada(new Vector2(x, Suelo + 15f), new Vector2(26f, 30f), Crema);
        DibujoSalto.Rect(cuadrado, transform, new Vector2(x, Suelo + 29f), new Vector2(26f, 2f), Color.white, 2, "Taza");
        DibujoSalto.Rect(cuadrado, transform, new Vector2(x + 16f, Suelo + 15f), new Vector2(6f, 14f), Crema, 1, "Asa");
        DibujoSalto.Rect(cuadrado, transform, new Vector2(x, Suelo + 14f), new Vector2(14f, 8f), new Color32(196, 90, 74, 255), 2, "Dibujo");
    }

    private void Tecla(float x, float arriba)
    {
        CajaPintada(new Vector2(x, arriba - 6f), new Vector2(14f, 12f), new Color32(58, 58, 70, 255));
        DibujoSalto.Rect(cuadrado, transform, new Vector2(x, arriba - 1f), new Vector2(14f, 2f), new Color32(90, 90, 104, 255), 2, "Tecla");
    }

    private void Lapiz(float izquierda, float derecha, float arriba)
    {
        float cx = (izquierda + derecha) / 2f;
        CajaPintada(new Vector2(cx, arriba - 4f), new Vector2(derecha - izquierda, 8f), new Color32(242, 193, 78, 255));
        DibujoSalto.Rect(cuadrado, transform, new Vector2(cx, arriba - 1f), new Vector2(derecha - izquierda, 2f), new Color32(247, 215, 126, 255), 2, "Lapiz");
        DibujoSalto.Rect(cuadrado, transform, new Vector2(izquierda - 4f, arriba - 4f), new Vector2(8f, 8f), new Color32(232, 138, 176, 255), 1, "Goma");
        DibujoSalto.Rect(cuadrado, transform, new Vector2(derecha + 4f, arriba - 4f), new Vector2(8f, 8f), new Color32(232, 201, 160, 255), 1, "Punta");
        DibujoSalto.Rect(cuadrado, transform, new Vector2(derecha + 8f, arriba - 4f), new Vector2(2f, 4f), new Color32(58, 58, 58, 255), 1, "Mina");
    }

    private void Regla(float izquierda, float derecha, float arriba)
    {
        float cx = (izquierda + derecha) / 2f;
        CajaPintada(new Vector2(cx, arriba - 3f), new Vector2(derecha - izquierda, 6f), new Color32(143, 198, 232, 255));
        for (float x = izquierda + 4f; x < derecha; x += 8f)
        {
            DibujoSalto.Rect(cuadrado, transform, new Vector2(x, arriba - 2f), new Vector2(1f, 3f), new Color32(47, 79, 122, 255), 2, "Marca");
        }
    }

    private void Pinguino(float x)
    {
        SpriteRenderer r = Decorado(pinguino, new Vector2(x, Suelo), 2);
        pinguinos.Add((r, new Vector2(x, Suelo)));
    }

    private void Fila(float x, float y, int cuantas, bool falsas = false)
    {
        for (int i = 0; i < cuantas; i++)
        {
            // En las filas "falsas", una de cada dos es una trampa.
            Moneda m = PonerMoneda(new Vector2(x + i * 12f, y), falsas && i % 2 == 1);
            m.AlConvertirse = MonedaConvertida;
        }
    }

    private void Png(EnemigoSalto.Forma forma, Sprite[] dibujos, float x, float pie, Color color)
    {
        // Todos los PNG miran a la derecha en su dibujo, menos el calcetín y el cactus, que dan igual.
        EnemigoSalto e = PonerEnemigo(forma, dibujos, new Vector2(x, pie), true, grapa);
        e.ColorTrozos = color;
    }

    // Una moneda falsa se convierte en calcetin.png, con un saltito.
    private void MonedaConvertida(Vector2 donde)
    {
        Trocitos(donde, Verde, 6);
        EnemigoSalto e = PonerEnemigo(EnemigoSalto.Forma.Saltarin, calcetin, donde + new Vector2(0f, -4f), true);
        e.ColorTrozos = new Color32(232, 88, 74, 255);
    }

    private static Color Html(string h)
    {
        ColorUtility.TryParseHtmlString(h, out Color c);
        return c;
    }

    // ------------------------------------------------------------ al empezar y mientras juegas

    protected override IEnumerator Empezar()
    {
        // El nivel empieza en negro (vienes de entrar por la puerta) y se aclara.
        SetFundido(1f);
        yield return Fundir(1f, 0f, 0.8f);
        if (dialogo != null)
        {
            // El virus habla mientras ya puedes moverte: no esperamos a que acabe.
            StartCoroutine(Hablar());
        }
    }

    // Las dos frases del virus, una detrás de otra (así nunca se pisan):
    // la primera al entrar y la segunda cuando llegas a los primeros PNG.
    private IEnumerator Hablar()
    {
        yield return new WaitForSeconds(0.4f);
        yield return dialogo.Virus(fraseFamiliar);
        while (jugador.Posicion.x < xFrasePng)
        {
            yield return null;
        }
        yield return dialogo.Virus(frasePng);
    }

    protected override void Vigilar()
    {
        Vector2 j = jugador.Posicion;
        masLejos = Mathf.Max(masLejos, j.x);

        if (!bug && j.x > xBug)
        {
            bug = true;
            // avion.png aparece por detrás, fallando en verde.
            EnemigoSalto a = PonerEnemigo(EnemigoSalto.Forma.Volador, avion, new Vector2(CamaraX - 200f, 40f), true);
            a.ColorTrozos = Crema;
            Trocitos(new Vector2(CamaraX - 200f, 46f), Verde, 6);
        }

        Rebotes();
        Meta();
    }

    protected override void Update()
    {
        base.Update();
        if (bug)
        {
            BorrarSuelo();
        }
    }

    // El suelo que queda muy por detrás de ti parpadea en verde y desaparece.
    private void BorrarSuelo()
    {
        foreach (Solido s in Solidos)
        {
            if (!s.Borrable || !s.Activa)
            {
                continue;
            }
            // El suelo donde volverías si te caes no se borra nunca.
            bool esVuelta = Mathf.Abs(s.Centro.x - jugador.SitioSeguro.x) < 30f;
            if (s.Borrando < 0f && !esVuelta && s.Centro.x + 6f < masLejos - distanciaBorrado)
            {
                s.Borrando = 0f;
            }
            if (s.Borrando >= 0f)
            {
                s.Borrando += Time.deltaTime;
                bool verde = (int)(s.Borrando * 16f) % 2 == 0;
                foreach (SpriteRenderer r in s.Dibujos)
                {
                    r.enabled = verde;
                }
                if (s.Borrando > 0.5f)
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

    // ¿Caes encima de un pingüino? Se aplasta y te lanza muy alto.
    private void Rebotes()
    {
        foreach ((SpriteRenderer r, Vector2 pie) in pinguinos)
        {
            Vector2 centro = pie + new Vector2(0f, 20f);
            bool encima = jugador.Velocidad.y < 0f
                       && Piezas.Choca(jugador.Posicion, jugador.Tam, centro, new Vector2(28f, 40f))
                       && jugador.Posicion.y - jugador.Tam.y / 2f > pie.y + 26f;
            if (encima)
            {
                jugador.Rebotar(rebotePinguino, cortable: false);
                r.sprite = pinguinoAplastado;
                r.transform.position = Piezas.Ajustar(pie + new Vector2(0f, 16f), pinguinoAplastado.rect.size);
                StartCoroutine(VolverAForma(r, pie));
            }
        }
    }

    private IEnumerator VolverAForma(SpriteRenderer r, Vector2 pie)
    {
        yield return new WaitForSeconds(0.2f);
        r.sprite = pinguino;
        r.transform.position = Piezas.Ajustar(pie + new Vector2(0f, 20f), pinguino.rect.size);
    }

    // ¿Estás de pie encima del tubo? Te metes dentro.
    private void Meta()
    {
        if (!entrando && jugador.EnSuelo && Mathf.Abs(jugador.Posicion.x - bocaTubo.x) < 8f
            && jugador.Posicion.y > bocaTubo.y)
        {
            entrando = true;
            StartCoroutine(MeterseEnElTubo());
        }
    }

    private IEnumerator MeterseEnElTubo()
    {
        jugador.Controlable = false;
        jugador.Quieto = true;
        Vector2 desde = new Vector2(bocaTubo.x, jugador.Posicion.y);
        for (float t = 0f; t < 1f; t += Time.deltaTime)
        {
            jugador.Colocar(desde + new Vector2(0f, -24f * t));
            yield return null;
        }
        Debug.Log("Salto: has entrado en el tubo. Aquí irá el paso a Reino.");
    }
}

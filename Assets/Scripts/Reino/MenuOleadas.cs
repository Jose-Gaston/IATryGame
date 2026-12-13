using System;                          // Action
using System.Collections;              // IEnumerator
using System.Collections.Generic;      // List
using UnityEngine;                     // Lo básico de Unity
using UnityEngine.UI;                  // Text, Image, Shadow

// Lo que se ve en Reino por oleadas, encima del juego:
//   - El marcador (siempre): corazones, la oleada con su barra de enemigos,
//     los puntos, tus mejoras (abajo a la izquierda) y tus habilidades (abajo
//     en el centro, oscurecidas mientras recargan).
//   - El aviso "OLEADA N" (y el nombre del jefe con su color).
//   - Elegir mejora / cofre del jefe: tres tarjetas. Se elige con flechas y
//     Enter, con el ratón o con el dedo. "Cambiar" saca otras tres por oro.
//   - El fin de la partida: el resumen, el récord y "Otra vez" o "Menú".
//
// Hereda de Terminal (como la pausa y el menú de inicio) para usar sus
// textos, cajas y su manejo de teclado, ratón y dedo.

public class MenuOleadas : Terminal
{
    private Oleadas oleadas;
    private RectTransform hud;          // El marcador: se redibuja entero al cambiar algo.
    private RectTransform aviso;        // La franja de "OLEADA N".
    private Image barraOleada;          // Lo que queda de la oleada.
    private readonly List<Image> recargas = new List<Image>();   // Lo oscuro de las habilidades que recargan.
    private readonly List<Func<float>> cargas = new List<Func<float>>();
    private readonly List<List<Image>> bordes = new List<List<Image>>();   // Los bordes de cada tarjeta.
    private readonly List<Color> coloresBorde = new List<Color>();
    private bool abierto;
    private float esperaEntrada;        // Un momento antes de hacer caso (por si venías pegando tajos).

    private static readonly Color Oro = Hex(0xf2c14e);
    private static readonly Color Crema = Hex(0xfff8e6);
    private static readonly Color Rojo = Hex(0xe8584a);
    private static readonly Color GrisClaro = Hex(0xc8c8c8);
    private static readonly Color AzulRara = Hex(0x8fb8ff);
    private static readonly Color FondoIcono = Hex(0x241f33);

    public void Iniciar(Oleadas o, RectTransform l, Font f)
    {
        oleadas = o;
        lienzo = l;
        fuente = f;
        hud = Capa("MarcadorOleadas");
        aviso = Capa("AvisoOleada");
        CrearContenido();
        Dibujar();
    }

    // Una capa que ocupa todo el lienzo.
    private RectTransform Capa(string nombre)
    {
        RectTransform rt = new GameObject(nombre, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(lienzo, false);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        return rt;
    }

    // Un texto en una capa concreta (con sombrita para que se lea sobre la hierba).
    private Text TextoEn(RectTransform capa, string s, float x, float y, Color color, TextAnchor alineado = TextAnchor.UpperLeft, bool sombra = true)
    {
        Text t = Texto(s, x, y, color, alineado == TextAnchor.UpperRight ? TextAnchor.UpperLeft : alineado);
        if (alineado == TextAnchor.UpperRight)
        {
            t.alignment = TextAnchor.UpperRight;
            t.rectTransform.pivot = new Vector2(1f, 1f);
            Colocar(t.rectTransform, x, y);
        }
        t.transform.SetParent(capa, true);
        if (sombra)
        {
            Shadow s2 = t.gameObject.AddComponent<Shadow>();
            s2.effectColor = new Color(0f, 0f, 0f, 0.7f);
            s2.effectDistance = new Vector2(1f, -1f);
        }
        return t;
    }

    // Un icono 16x16 dentro de un marco del color de su nivel.
    private void Icono(RectTransform capa, string clave, float x, float y, int nivel, float tam = 20f)
    {
        Color borde = Oleadas.ColoresNivel[Mathf.Clamp(nivel, 1, 5)];
        Caja(x, y, tam, tam, borde, capa);
        Caja(x + 1f, y + 1f, tam - 2f, tam - 2f, FondoIcono, capa);
        Image i = Caja(x + (tam - 16f) / 2f, y + (tam - 16f) / 2f, 16f, 16f, Color.white, capa);
        i.sprite = oleadas.Dibujo("I_" + clave);
    }

    // ------------------------------------------------------------ el marcador

    public void Dibujar()
    {
        for (int i = hud.childCount - 1; i >= 0; i--)
        {
            Destroy(hud.GetChild(i).gameObject);
        }
        recargas.Clear();
        cargas.Clear();

        // Corazones.
        for (int i = 0; i < oleadas.VidasMax; i++)
        {
            Image c = Caja(8f + i * 9f, 6f, 7f, 6f, Color.white, hud);
            c.sprite = oleadas.Dibujo(i < oleadas.Vidas ? "Hud_Corazon" : "Hud_Corazon_Vacio");
        }

        // La oleada y su barra.
        TextoEn(hud, Idioma.F("OLEADA {0}", Mathf.Max(1, oleadas.Oleada)), 240f, 3f, Crema, TextAnchor.UpperCenter);
        Caja(190f, 16f, 100f, 4f, Hex(0x2a2238), hud);
        barraOleada = Caja(191f, 17f, 98f, 2f, Rojo, hud);

        // Los puntos, a la izquierda de los botones de silencio y pausa.
        TextoEn(hud, Minijuegos.Puntos + " " + Idioma.T("pts"), 439f, 5f, Verde, TextAnchor.UpperRight);

        // Las mejoras, abajo a la izquierda.
        int k = 0;
        foreach (Oleadas.Mejora m in Oleadas.Catalogo)
        {
            int n = oleadas.Nivel(m.clave);
            if (m.habilidad || n <= 0) continue;
            Icono(hud, m.clave, 6f + (k % 8) * 21f, 246f - (k / 8) * 21f, n);
            if (m.clave == "Escudo")
            {
                Recarga(6f + (k % 8) * 21f, 246f - (k / 8) * 21f, () => oleadas.CargaEscudo);
            }
            k++;
        }

        // Las habilidades, abajo en el centro.
        List<Oleadas.Mejora> habs = new List<Oleadas.Mejora>();
        foreach (Oleadas.Mejora m in Oleadas.Catalogo)
        {
            if (m.habilidad && oleadas.Nivel(m.clave) > 0) habs.Add(m);
        }
        float x0 = 240f - habs.Count * 11f;
        for (int i = 0; i < habs.Count; i++)
        {
            float x = x0 + i * 22f;
            Icono(hud, habs[i].clave, x, 244f, oleadas.Nivel(habs[i].clave));
            if (habs[i].clave == "Voltereta")
            {
                if (!ControlesMovil.Activo)   // En el móvil es el botón azul: no hace falta el letrero.
                {
                    TextoEn(hud, "Shift", x + 10f, 232f, Crema, TextAnchor.UpperCenter);
                }
                Recarga(x, 244f, () => oleadas.Jugador.CargaRodar);
            }
            else if (habs[i].clave == "Arco") Recarga(x, 244f, () => oleadas.CargaArco);
            else if (habs[i].clave == "Rayo") Recarga(x, 244f, () => oleadas.CargaRayo);
        }
    }

    // Lo oscuro encima de un icono que recarga: baja a medida que se carga.
    private void Recarga(float x, float y, Func<float> carga)
    {
        Image r = Caja(x + 1f, y + 1f, 18f, 18f, new Color(0f, 0f, 0f, 0.6f), hud);
        recargas.Add(r);
        cargas.Add(carga);
    }

    private void Update()
    {
        // Lo que cambia sin parar: la barra de la oleada y las recargas.
        if (barraOleada != null && oleadas.TotalOleada > 0)
        {
            float k = Mathf.Clamp01((float)oleadas.Quedan / Mathf.Max(1, oleadas.TotalOleada));
            barraOleada.rectTransform.sizeDelta = new Vector2(Mathf.Round(98f * k), 2f);
        }
        for (int i = 0; i < recargas.Count; i++)
        {
            if (recargas[i] == null) continue;
            float c = cargas[i]();
            recargas[i].rectTransform.sizeDelta = new Vector2(18f, Mathf.Round(18f * c));
        }

        if (abierto)
        {
            if (esperaEntrada > 0f)
            {
                esperaEntrada -= Time.unscaledDeltaTime;
                return;
            }
            ManejarEntrada();
        }
    }

    // Los puntos cambian a menudo: los redibujamos al momento.
    private void OnEnable() { Minijuegos.Cambio += Dibujar; }
    private void OnDisable() { Minijuegos.Cambio -= Dibujar; }

    // ------------------------------------------------------------ el aviso de oleada

    public void Anuncio(string titulo, string sub, Color colorSub, bool jefe)
    {
        StopCoroutine(nameof(MostrarAnuncio));
        StartCoroutine(MostrarAnuncio(titulo, sub, colorSub, jefe));
    }

    private IEnumerator MostrarAnuncio(string titulo, string sub, Color colorSub, bool jefe)
    {
        for (int i = aviso.childCount - 1; i >= 0; i--)
        {
            Destroy(aviso.GetChild(i).gameObject);
        }
        Caja(0f, 112f, 480f, jefe ? 40f : 26f, new Color(13f / 255f, 26f / 255f, 18f / 255f, 0.75f), aviso);
        Text t = TextoEn(aviso, titulo, 240f, 116f, jefe ? Rojo : Crema, TextAnchor.UpperCenter);
        t.fontSize = 22;
        t.rectTransform.sizeDelta = new Vector2(0f, 22f);
        if (sub.Length > 0)
        {
            TextoEn(aviso, sub, 240f, 138f, colorSub, TextAnchor.UpperCenter);
        }
        yield return new WaitForSeconds(jefe ? 2.2f : 1.4f);
        for (int i = aviso.childCount - 1; i >= 0; i--)
        {
            Destroy(aviso.GetChild(i).gameObject);
        }
    }

    // ------------------------------------------------------------ elegir

    public void Elegir(List<Oleadas.Mejora> ofertas, bool cofre, int coste, Action<Oleadas.Mejora> alElegir, Action cambiar)
    {
        Limpiar();
        bordes.Clear();
        coloresBorde.Clear();
        abierto = true;
        esperaEntrada = 0.35f;

        Caja(0f, 0f, 480f, 270f, new Color(13f / 255f, 26f / 255f, 18f / 255f, 0.6f), contenido);
        Panel(60f, 30f, 360f, 210f);
        if (cofre)
        {
            Texto("> COFRE DEL JEFE_", 70f, 36f, Oro);
            Texto("Elige una habilidad:", 70f, 48f, Gris);
        }
        else
        {
            Texto(Idioma.F("> OLEADA {0} SUPERADA_", oleadas.Oleada), 70f, 36f, Verde);
            Texto("Elige una mejora:", 70f, 48f, Gris);
        }

        float ancho = 108f;
        float x0 = 240f - (ofertas.Count * ancho + (ofertas.Count - 1) * 10f) / 2f;
        for (int i = 0; i < ofertas.Count; i++)
        {
            Oleadas.Mejora m = ofertas[i];
            float x = x0 + i * (ancho + 10f), y = 64f;
            Color col = m.habilidad ? Oro : (m.rara ? AzulRara : GrisClaro);
            Caja(x, y, ancho, 124f, m.habilidad ? Hex(0x1d1a10) : Hex(0x16281d), contenido);
            List<Image> b = new List<Image>
            {
                Caja(x, y, ancho, 1f, col, contenido), Caja(x, y + 123f, ancho, 1f, col, contenido),
                Caja(x, y, 1f, 124f, col, contenido), Caja(x + ancho - 1f, y, 1f, 124f, col, contenido),
            };
            bordes.Add(b);
            coloresBorde.Add(col);

            Caja(x + 34f, y + 8f, 40f, 40f, FondoIcono, contenido);
            Image ic = Caja(x + 38f, y + 12f, 32f, 32f, Color.white, contenido);
            ic.sprite = oleadas.Dibujo("I_" + m.clave);

            Texto(m.nombre, x + 54f, y + 52f, Crema, TextAnchor.UpperCenter);
            Texto(m.habilidad ? "Habilidad" : (m.rara ? "Rara" : "Común"), x + 54f, y + 64f, col, TextAnchor.UpperCenter);
            // En el móvil no hay Shift: la voltereta es el botón azul.
            bool botonAzul = m.clave == "Voltereta" && ControlesMovil.Activo;
            Text d = Texto(botonAzul ? "Botón azul: ruedas y eres intocable." : m.desc, x + 54f, y + 80f, Gris, TextAnchor.UpperCenter);
            d.horizontalOverflow = HorizontalWrapMode.Wrap;
            d.rectTransform.sizeDelta = new Vector2(98f, 24f);

            int nivel = oleadas.Nivel(m.clave);
            if (nivel == 0)
            {
                Texto("¡Nueva!", x + 54f, y + 108f, Oro, TextAnchor.UpperCenter);
            }
            else
            {
                // "Nv" y el color de ahora > el color al que sube.
                Texto("Nv", x + 28f, y + 108f, Gris);
                Caja(x + 46f, y + 110f, 8f, 8f, Oleadas.ColoresNivel[nivel], contenido);
                Texto(">", x + 58f, y + 108f, Gris);
                Caja(x + 68f, y + 110f, 8f, 8f, Oleadas.ColoresNivel[Mathf.Min(5, nivel + 1)], contenido);
            }

            Opcion o = Nueva("", x + 54f, y + 108f, () => { Cerrar(); alElegir(m); });
            o.conZona = true;
            o.zona = new Rect(x, y, ancho, 124f);
        }

        // En el móvil no hay teclas: se toca la carta y ya está.
        Texto(ControlesMovil.Activo ? "Toca para elegir" : "Flechas + Enter, o haz clic", 240f, 196f, Gris, TextAnchor.UpperCenter);
        bool puede = Progreso.Monedas >= coste;
        Opcion cambio = Nueva(Idioma.F("Cambiar ({0} oro)", coste), 196f, 212f, () => cambiar());
        cambio.gris = !puede;
        CrearOpciones(0);
    }

    // Al marcar una tarjeta, su borde se pone verde claro.
    protected override void AlMarcar(int i)
    {
        for (int k = 0; k < bordes.Count; k++)
        {
            foreach (Image b in bordes[k])
            {
                if (b != null) b.color = k == i ? Verde : coloresBorde[k];
            }
        }
    }

    private void Cerrar()
    {
        abierto = false;
        Limpiar();
    }

    // Escape no hace nada aquí: hay que elegir.
    protected override void Volver()
    {
    }

    // ------------------------------------------------------------ fin

    public void Fin(int oleada, int enemigos, int jefes, int oro, int puntos, bool record, Action otraVez, Action alMenu)
    {
        Limpiar();
        abierto = true;
        esperaEntrada = 0.8f;
        Caja(0f, 0f, 480f, 270f, new Color(13f / 255f, 26f / 255f, 18f / 255f, 0.6f), contenido);
        Panel(110f, 30f, 260f, 210f);
        Texto("> FIN DE LA PARTIDA_", 120f, 36f, Rojo);
        string[] k = { "Oleada", "Enemigos", "Jefes", "Oro", "Puntos" };
        string[] v = { "" + oleada, "" + enemigos, "" + jefes, "+" + oro, "" + puntos };
        for (int i = 0; i < k.Length; i++)
        {
            Texto(k[i], 130f, 56f + i * 13f, Gris);
            Text t = Texto(v[i], 350f, 56f + i * 13f, Crema);
            t.alignment = TextAnchor.UpperRight;
            t.rectTransform.pivot = new Vector2(1f, 1f);
            Colocar(t.rectTransform, 350f, 56f + i * 13f);
        }
        if (record)
        {
            Texto("¡NUEVO RÉCORD!", 130f, 124f, Oro);
        }

        // Lo que llevabas: habilidades arriba y mejoras abajo.
        int h = 0, m = 0;
        foreach (Oleadas.Mejora me in Oleadas.Catalogo)
        {
            int n = oleadas.Nivel(me.clave);
            if (n <= 0) continue;
            if (me.habilidad) Icono(contenido, me.clave, 130f + (h++) * 22f, 140f, n);
            else Icono(contenido, me.clave, 130f + (m++ % 10) * 22f, 164f + (m - 1) / 10 * 22f, n);
        }

        Nueva("Otra vez", 130f, 208f, () => { Cerrar(); otraVez(); });
        Nueva("Menú", 130f, 222f, () => { Cerrar(); alMenu(); });
        CrearOpciones(0);
    }
}

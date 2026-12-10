using UnityEngine;                     // Lo básico de Unity
using UnityEngine.UI;                  // Text, Image, Shadow

// El marcador de Salto infinito, arriba del todo:
//   - A la izquierda, los metros (en grande) y debajo las monedas de esta partida.
//   - En el centro, la velocidad (x1,0 ... x1,8).
//   - A la derecha, los puntos (al lado de los botones de silencio y pausa).
// Los power-ups no salen aquí: se ven en el propio personaje.
//
// Hereda de Terminal para usar sus textos y cajas (como el marcador de
// Reino por oleadas).

public class HudSalto : Terminal
{
    private Sprite moneda;

    private static readonly Color Crema = Hex(0xfff8e6);
    private static readonly Color Oro = Hex(0xf2c14e);

    public void Iniciar(RectTransform l, Font f, Sprite dibujoMoneda)
    {
        lienzo = l;
        fuente = f;
        moneda = dibujoMoneda;
        CrearContenido();
    }

    public void Dibujar(int metros, int monedas, float velocidad)
    {
        Limpiar();

        Text m = ConSombra(Texto(metros + " m", 8f, 2f, Crema));
        m.fontSize = 22;
        m.rectTransform.sizeDelta = new Vector2(200f, 24f);

        Image i = Caja(9f, 27f, 6f, 8f, Color.white, contenido);
        i.sprite = moneda;
        ConSombra(Texto("" + monedas, 19f, 25f, Crema));

        string v = (Mathf.Round(velocidad * 10f) / 10f).ToString("0.0");
        ConSombra(Texto(Idioma.F("VELOCIDAD x{0}", v), 240f, 4f, Oro, TextAnchor.UpperCenter));

        Text p = ConSombra(Texto(Minijuegos.Puntos + " " + Idioma.T("pts"), 439f, 5f, Verde));
        p.alignment = TextAnchor.UpperRight;
        p.rectTransform.pivot = new Vector2(1f, 1f);
        Colocar(p.rectTransform, 439f, 5f);
    }

    // Una sombrita negra para que se lea sobre el cielo.
    private static Text ConSombra(Text t)
    {
        Shadow s = t.gameObject.AddComponent<Shadow>();
        s.effectColor = new Color(0f, 0f, 0f, 0.7f);
        s.effectDistance = new Vector2(1f, -1f);
        return t;
    }

    // Aquí no hay menú: Escape lo recoge la pausa.
    protected override void Volver()
    {
    }
}

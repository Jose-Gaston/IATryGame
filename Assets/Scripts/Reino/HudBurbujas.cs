using UnityEngine;                     // Lo básico de Unity
using UnityEngine.UI;                  // Text, Image, Shadow

// El marcador de Burbujas, arriba del todo:
//   - A la izquierda, los corazones (3).
//   - En el centro, la ronda.
//   - A la derecha, los puntos (al lado de los botones de silencio y pausa).
// Los power-ups no salen aquí: se ven en el propio monitor.
//
// Hereda de Terminal para usar sus textos y cajas (como el de Pesca).

public class HudBurbujas : Terminal
{
    private Burbujas juego;
    private Sprite lleno, vacio;

    private static readonly Color Oro = Hex(0xf2c14e);

    public void Iniciar(Burbujas b, RectTransform l, Font f)
    {
        juego = b;
        lienzo = l;
        fuente = f;
        lleno = Resources.Load<Sprite>("Burbujas/Corazon");
        vacio = Resources.Load<Sprite>("Burbujas/Corazon_Vacio");
        CrearContenido();
        Dibujar();
    }

    public void Dibujar()
    {
        Limpiar();

        for (int i = 0; i < 3; i++)
        {
            Image c = Caja(8f + i * 9f, 6f, 7f, 6f, Color.white, contenido);
            c.sprite = i < juego.Corazones ? lleno : vacio;
        }

        if (juego.Ronda > 0)
        {
            ConSombra(Texto(Idioma.F("RONDA {0}", juego.Ronda), 240f, 4f, Oro, TextAnchor.UpperCenter));
        }

        Text p = ConSombra(Texto(Minijuegos.Puntos + " " + Idioma.T("pts"), 439f, 5f, Verde));
        p.alignment = TextAnchor.UpperRight;
        p.rectTransform.pivot = new Vector2(1f, 1f);
        Colocar(p.rectTransform, 439f, 5f);
    }

    // Una sombrita oscura para que se lea sobre el cielo.
    private static Text ConSombra(Text t)
    {
        Shadow s = t.gameObject.AddComponent<Shadow>();
        s.effectColor = new Color(0.1f, 0.08f, 0.2f, 0.8f);
        s.effectDistance = new Vector2(1f, -1f);
        return t;
    }

    // Aquí no hay menú: Escape lo recoge la pausa.
    protected override void Volver()
    {
    }
}

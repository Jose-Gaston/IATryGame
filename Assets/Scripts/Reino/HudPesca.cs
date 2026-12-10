using UnityEngine;                     // Lo básico de Unity
using UnityEngine.UI;                  // Text, Image, Shadow

// El marcador de Pesca, arriba del todo:
//   - A la izquierda, los anzuelos que te quedan (llenos) y los gastados
//     (vacíos). Debajo, un pececito con los que llevas pescados.
//   - A la derecha, los puntos (al lado de los botones de silencio y pausa).
// Los power-ups no salen aquí: se ven en el corcho, la caña y el muelle.
//
// Hereda de Terminal para usar sus textos y cajas (como el de Salto infinito).

public class HudPesca : Terminal
{
    private Pesca pesca;
    private Sprite lleno, vacio, pez;

    private static readonly Color Crema = Hex(0xfff8e6);

    public void Iniciar(Pesca p, RectTransform l, Font f)
    {
        pesca = p;
        lienzo = l;
        fuente = f;
        lleno = Resources.Load<Sprite>("Pesca/Anzuelo");
        vacio = Resources.Load<Sprite>("Pesca/Anzuelo_Vacio");
        pez = Resources.Load<Sprite>("Pesca/Pez_Normal");
        CrearContenido();
        Dibujar();
    }

    public void Dibujar()
    {
        Limpiar();

        // Un anzuelo por hueco: llenos los que te quedan. Si un cofre te da
        // uno de más, se ven todos (hasta 8).
        int huecos = Mathf.Clamp(Mathf.Max(5, pesca.Anzuelos), 0, 8);
        for (int i = 0; i < huecos; i++)
        {
            Image a = Caja(8f + i * 11f, 6f, 8f, 9f, Color.white, contenido);
            a.sprite = i < pesca.Anzuelos ? lleno : vacio;
        }

        Image icono = Caja(7f, 21f, 16f, 9f, Color.white, contenido);
        icono.sprite = pez;
        ConSombra(Texto("" + pesca.Pescados, 27f, 19f, Crema));

        Text p = ConSombra(Texto(Minijuegos.Puntos + " " + Idioma.T("pts"), 439f, 5f, Verde));
        p.alignment = TextAnchor.UpperRight;
        p.rectTransform.pivot = new Vector2(1f, 1f);
        Colocar(p.rectTransform, 439f, 5f);
    }

    // Una sombrita negra para que se lea sobre la hierba.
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

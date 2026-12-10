using UnityEngine;                     // Lo básico de Unity
using UnityEngine.UI;                  // Image, Text

// La parte del menú de "Jugar" (Menu es "partial": está repartido en varios
// archivos que Unity junta en una sola clase):
//   - Modo: Modo historia (la partida de siempre) o Modo minijuegos.
//   - Minijuegos: una casilla por minijuego con su icono, nombre y récord.
//     Los que aún no has visto salen con "?" (sin spoilers) y los que aún
//     no tienen modo infinito, con "Pronto". El jefe no sale.

public partial class Menu
{
    private Image[] bordesMinijuego;   // El borde de cada casilla (verde la marcada).
    private int primeraCasilla;        // El número de opción de la primera casilla.

    private void MontarModo()
    {
        Texto("> JUGAR_", SX + 6f, SY + 5f, Oscuro);
        Nueva("Modo historia", Columna, SY + 24f, () => Mostrar(Pantalla.Dificultad, (int)Dificultad.Medio));
        Nueva("Modo minijuegos", Columna, SY + 40f, () => Mostrar(Pantalla.Minijuegos));
        Texto("Juega sin fin y gana monedas.", Columna, SY + 54f, Gris);
        Nueva("Volver", Columna, SY + 74f, () => Mostrar(Pantalla.Principal, extra));
    }

    private void MontarMinijuegos()
    {
        // Fondo oscuro encima del cuarto y el panel del terminal.
        Caja(0f, 0f, 480f, 270f, new Color(0f, 0f, 0f, 0.6f), contenido);
        Panel(12f, 10f, 456f, 250f);
        Texto("Minijuegos", 240f, 16f, Verde, TextAnchor.UpperCenter);

        int n = Minijuegos.Lista.Length;
        bordesMinijuego = new Image[n];
        primeraCasilla = opciones.Count;
        for (int k = 0; k < n; k++)
        {
            Minijuegos.Juego j = Minijuegos.Lista[k];
            float x = 26f + (k % 4) * 108f;   // 4 casillas por fila.
            float y = 40f + (k / 4) * 100f;
            bool visto = Progreso.Visto(j.mundo);
            bool sePuede = visto && j.listo;

            bordesMinijuego[k] = Caja(x - 1f, y - 1f, 102f, 86f, FondoCasilla, contenido);
            Caja(x, y, 100f, 84f, FondoCasilla, contenido);
            if (visto)
            {
                Image icono = Caja(x + 35f, y + 8f, 30f, 26f, Color.white, contenido);
                icono.sprite = j.icono != null ? Resources.Load<Sprite>(j.icono) : iconos[j.mundo];
                if (!j.listo)
                {
                    icono.color = new Color(0.45f, 0.45f, 0.45f);   // Apagado: aún no se puede.
                }
                Texto(j.nombre, x + 50f, y + 40f, sePuede ? Verde : Gris, TextAnchor.UpperCenter);
                Texto(j.listo ? Idioma.T("Récord:") + " " + Minijuegos.Record(k) : "Pronto", x + 50f, y + 56f, Oscuro, TextAnchor.UpperCenter);
            }
            else
            {
                Texto("?", x + 50f, y + 34f, Oscuro, TextAnchor.UpperCenter);
            }

            // Toda la casilla se puede pulsar (sin ">" delante).
            int cual = k;   // Una copia: la "k" del bucle cambia en cada vuelta.
            Opcion o = Nueva("", x, y + 34f, () => Jugarlo(cual));
            o.conZona = true;
            o.zona = new Rect(x, y, 100f, 84f);
            o.gris = !sePuede;
            // Izquierda y derecha pasan a la casilla de al lado.
            o.cambiar = d => Marcar(Mathf.Clamp(primeraCasilla + cual + d, primeraCasilla, primeraCasilla + n - 1));
        }

        Texto("Juega sin fin y bate tu récord.", 30f, 240f, Oscuro);
        Opcion volver = Nueva("Volver", 410f, 240f, () => Mostrar(Pantalla.Modo, 1));
        volver.conZona = true;   // Está fuera del monitor: se pulsa en su propia zona.
        volver.zona = new Rect(400f, 236f, 50f, 16f);
    }

    // El borde de la casilla marcada, en verde.
    private void AlMarcarMinijuego(int i)
    {
        if (bordesMinijuego == null)
        {
            return;
        }
        for (int k = 0; k < bordesMinijuego.Length; k++)
        {
            bordesMinijuego[k].color = primeraCasilla + k == i ? Verde : FondoCasilla;
        }
    }

    private void Jugarlo(int cual)
    {
        saliendo = true;
        StartCoroutine(JugarMinijuego(cual));
    }

    private System.Collections.IEnumerator JugarMinijuego(int cual)
    {
        yield return Fundir(0f, 1f, 0.6f);
        Minijuegos.Empezar(cual);
    }
}

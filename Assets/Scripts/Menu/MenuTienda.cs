using System.Collections;           // IEnumerator, para la corrutina de la gacha
using System.Collections.Generic;   // List
using UnityEngine;                  // Lo básico de Unity
using UnityEngine.UI;               // Text e Image

// La otra mitad del menú (la primera está en Menu.cs): los dos botones con
// dibujo del menú principal, la tienda y el armario.
//
// La tienda y el armario se montan igual:
//   - A la izquierda, una columna con los iconos de los juegos. El elegido
//     lleva un marco verde y una flechita; los que aún no has visto, "?".
//   - A la derecha, las skins de ese juego. Las que tienes, a todo color;
//     las que no, oscuras. Las especiales bloqueadas llevan un candado.
//   - Abajo, la ficha de la skin marcada en grande, con su botón:
//     "Equipar" en el armario y "Comprar" en la tienda. La tienda tiene
//     además la máquina de bolas con lo que sale cada rareza y "Tirar".
// Las monedas se llaman "g": todos los precios llevan una g detrás.
//
// Aquí no se usan las opciones de texto de Terminal: hay iconos, casillas
// y botones repartidos por la pantalla. Cada cosa que se puede marcar es
// un "Hueco" con su rectángulo. Con las flechas se salta al hueco más
// cercano en esa dirección; con el ratón o el dedo, al que tengas debajo.
// Todo lo de comprar, tirar y guardar está en Skins (Comun/Skins.cs).

public partial class Menu
{
    // Los colores de cada rareza (los mismos de los bocetos).
    private static readonly Color ColorComun = Hex(0xb4b4c0);
    private static readonly Color ColorRara = Hex(0x4a9ae8);
    private static readonly Color ColorLegendaria = Hex(0xb05ae6);
    private static readonly Color ColorEspecial = Hex(0xf2c14e);
    private static readonly Color Dorado = Hex(0xf2c14e);
    private static readonly Color FondoCasilla = Hex(0x16261c);

    // Cómo se ven las skins que aún no tienes: el dibujo muy oscurecido.
    private static readonly Color Apagada = new Color(0.22f, 0.22f, 0.26f);

    // El icono de cada grupo en la lista "iconos" del menú (los de los
    // controles): palas 0, ladrillos 1, naves 2, plataformas 4 y jefe 6.
    private static readonly int[] IconoDeGrupo = { 0, 1, 2, 4, 6 };

    // Si cambian las monedas con el menú abierto (la tecla de pruebas P),
    // se vuelve a dibujar la pantalla para que el contador esté al día.
    private void AlCambiarMonedas()
    {
        if (pantalla == Pantalla.Principal)
        {
            Mostrar(Pantalla.Principal, Mathf.Max(0, elegida));
        }
        else if ((pantalla == Pantalla.Tienda || pantalla == Pantalla.Armario) && !girando)
        {
            Redibujar();
        }
    }

    private void OnDestroy()
    {
        Progreso.CambioMonedas -= AlCambiarMonedas;
    }

    // ------------------------------------------------------------------
    // Los botones del menú principal
    // ------------------------------------------------------------------

    private Image bordeTienda, bordeArmario;   // El borde de cada botón (verde si está marcado).
    private Text nombreBoton;                  // "Tienda" o "Armario", debajo del botón marcado.
    private int indiceBotonTienda;             // Su número en la lista de opciones.

    // Dos botones cuadrados a la derecha de la pantalla del PC.
    private void BotonesTienda()
    {
        bordeDerecho = SX + SW - 40f;   // Las líneas de texto ya no llegan hasta los botones.
        float x = SX + SW - 34f;
        indiceBotonTienda = opciones.Count;
        bordeTienda = BotonDibujo(botonTienda, x, SY + 10f, 14f, 14f, () => Mostrar(Pantalla.Tienda));
        bordeArmario = BotonDibujo(botonArmario, x, SY + 40f, 16f, 18f, () => Mostrar(Pantalla.Armario));
        nombreBoton = Texto("", x + 13f, SY + 68f, Verde, TextAnchor.UpperCenter);

        // Con derecha, de las líneas de texto se salta a la moneda; con
        // izquierda, de los botones se vuelve a la primera línea.
        for (int i = 0; i < indiceBotonTienda; i++)
        {
            opciones[i].cambiar = d => { if (d > 0) Marcar(indiceBotonTienda); };
        }
        opciones[indiceBotonTienda].cambiar = d => { if (d < 0) Marcar(0); };
        opciones[indiceBotonTienda + 1].cambiar = d => { if (d < 0) Marcar(0); };
    }

    // Un botón de 26 x 24: fondo oscuro, borde y el dibujo en el centro.
    private Image BotonDibujo(Sprite dibujo, float x, float y, float w, float h, System.Action elegir)
    {
        Image borde = Caja(x, y, 26f, 24f, Oscuro, contenido);
        Caja(x + 1f, y + 1f, 24f, 22f, FondoCasilla, contenido);
        Image img = Caja(x + Mathf.Round((26f - w) / 2f), y + Mathf.Round((24f - h) / 2f), w, h, Color.white, contenido);
        img.sprite = dibujo;

        // Una opción sin texto: se pulsa en todo el botón y no lleva ">".
        Opcion o = Nueva("", x, y + 6f, elegir);
        o.conZona = true;
        o.zona = new Rect(x - 2f, y - 2f, 30f, 28f);
        return borde;
    }

    // Al moverte por el menú principal: borde verde (y más gordo) en el
    // botón marcado, y su nombre debajo.
    private void AlMarcarPrincipal(int i)
    {
        if (bordeTienda == null)
        {
            return;
        }
        bool tienda = i == indiceBotonTienda;
        bool armario = i == indiceBotonTienda + 1;
        bordeTienda.color = tienda ? Verde : Oscuro;
        bordeArmario.color = armario ? Verde : Oscuro;
        nombreBoton.text = tienda ? Idioma.T("Tienda") : (armario ? Idioma.T("Armario") : "");
    }

    // ------------------------------------------------------------------
    // Los huecos de la tienda y el armario
    // ------------------------------------------------------------------

    private enum Tipo { Grupo, Casilla, Tirar, Boton, Volver }

    // Una cosa que se puede marcar y pulsar.
    private struct Hueco
    {
        public Tipo tipo;
        public int indice;   // Qué grupo o qué casilla.
        public Rect zona;    // Dónde está, en píxeles del dibujo.
    }

    private readonly List<Hueco> huecos = new List<Hueco>();
    private Tipo marcadoTipo = Tipo.Casilla;   // Lo que está marcado ahora.
    private int marcadoIndice;
    private int casillaElegida;                // La skin de la que se ve la ficha.
    private GrupoSkin grupoTienda = GrupoSkin.Rebote;
    private bool girando;                      // ¿Está girando la gacha?
    private string mensaje = "";               // Lo último que ha pasado (compra, tirada...).
    private Color colorMensaje;
    private Vector3 ratonTienda;               // Para saber si el ratón se ha movido.

    private bool EnArmario => pantalla == Pantalla.Armario;

    private List<Skin> SkinsDeLaPantalla()
    {
        return EnArmario ? Skins.Lista(grupoTienda) : Skins.DeGacha(grupoTienda);
    }

    // Al entrar: marcada la skin que llevas puesta (armario) o la primera (tienda).
    private void EntrarTienda()
    {
        if (!Skins.GrupoVisto(grupoTienda))
        {
            grupoTienda = GrupoSkin.Rebote;
        }
        mensaje = "";
        casillaElegida = EnArmario ? Skins.Lista(grupoTienda).IndexOf(Skins.Puesta(grupoTienda)) : 0;
        marcadoTipo = Tipo.Casilla;
        marcadoIndice = casillaElegida;
        ratonTienda = Input.mousePosition;
    }

    private bool Marcado(Tipo t, int i = 0)
    {
        return marcadoTipo == t && marcadoIndice == i;
    }

    // ------------------------------------------------------------------
    // Montar la pantalla
    // ------------------------------------------------------------------

    private void MontarTienda()
    {
        huecos.Clear();
        List<Skin> skins = SkinsDeLaPantalla();
        casillaElegida = Mathf.Clamp(casillaElegida, 0, skins.Count - 1);

        // El cuarto se oscurece y encima va el terminal.
        Caja(0f, 0f, 480f, 270f, new Color(0f, 0f, 0f, 0.5f), contenido);
        Panel(12f, 10f, 456f, 250f);
        Texto(EnArmario ? "> ARMARIO_" : "> TIENDA_", 20f, 15f, Oscuro);
        Image moneda = Caja(418f, 16f, 6f, 8f, Color.white, contenido);
        moneda.sprite = iconoMoneda;
        Texto("x" + Progreso.Monedas, 427f, 15f, Dorado);

        ColumnaDeJuegos();
        Caja(64f, 30f, 1f, 196f, Oscuro, contenido);   // La raya que separa la columna.
        Texto(Skins.Nombre(grupoTienda), 74f, 30f, Verde);

        // Las casillas: 6 por fila. En la tienda llevan el precio debajo.
        for (int k = 0; k < skins.Count; k++)
        {
            float x = 74f + (k % 6) * 64f;
            float y = 44f + (k / 6) * 58f;   // "/" entre enteros: la fila.
            Casilla(skins[k], k, x, y, 60f, EnArmario ? 54f : 58f);
            if (!EnArmario)
            {
                bool tuya = Skins.Tiene(skins[k]);
                int precio = Skins.Precio(skins[k].rareza);
                Texto(tuya ? "Tuya" : precio + " gold", x + 30f, 106f, tuya ? Gris : Dorado, TextAnchor.UpperCenter);
            }
        }

        if (EnArmario)
        {
            FichaArmario(skins[casillaElegida]);
        }
        else
        {
            MaquinaGacha();
            FichaTienda(skins[casillaElegida]);
        }

        // Volver, abajo a la izquierda, y el último mensaje a su derecha.
        Texto("Volver", 30f, 240f, Marcado(Tipo.Volver) ? Verde : Oscuro);
        if (Marcado(Tipo.Volver))
        {
            Texto(">", 21f, 240f, Verde);
        }
        huecos.Add(new Hueco { tipo = Tipo.Volver, zona = new Rect(18f, 237f, 60f, 15f) });
        Texto(mensaje, 120f, 240f, colorMensaje);
    }

    // La columna de iconos de los juegos.
    private void ColumnaDeJuegos()
    {
        for (int i = 0; i < 5; i++)
        {
            GrupoSkin g = (GrupoSkin)i;
            float y = 36f + i * 36f;
            bool elegido = g == grupoTienda;

            // El marco: verde y gordo el elegido; fino el marcado con el ratón o las teclas.
            if (elegido)
            {
                Caja(20f, y - 2f, 34f, 30f, Verde, contenido);
            }
            else if (Marcado(Tipo.Grupo, i))
            {
                Caja(21f, y - 1f, 32f, 28f, Verde, contenido);
            }

            if (Skins.GrupoVisto(g))
            {
                Image icono = Caja(22f, y, 30f, 26f, Color.white, contenido);
                icono.sprite = iconos[IconoDeGrupo[i]];
                if (!elegido)
                {
                    icono.color = new Color(0.55f, 0.55f, 0.55f);   // Los demás, apagados.
                }
                huecos.Add(new Hueco { tipo = Tipo.Grupo, indice = i, zona = new Rect(20f, y - 2f, 34f, 30f) });
            }
            else
            {
                // Aún no has llegado: un hueco con "?" (sin spoilers).
                Caja(22f, y, 30f, 26f, Oscuro, contenido);
                Caja(23f, y + 1f, 28f, 24f, FondoCasilla, contenido);
                Texto("?", 37f, y + 8f, Gris, TextAnchor.UpperCenter);
            }

            // La flechita que apunta a sus skins.
            if (elegido)
            {
                for (int k = 0; k < 5; k++)
                {
                    Caja(56f + k, y + 13f - (4 - k), 1f, 2f * (4 - k) + 1f, Verde, contenido);
                }
            }
        }
    }

    // Una casilla con el dibujo de la skin.
    private void Casilla(Skin s, int k, float x, float y, float w, float h)
    {
        if (k == casillaElegida)
        {
            Caja(x - 2f, y - 2f, w + 4f, h + 4f, Verde, contenido);
        }
        else if (Marcado(Tipo.Casilla, k))
        {
            Caja(x - 1f, y - 1f, w + 2f, h + 2f, Oscuro, contenido);
        }
        Caja(x, y, w, h, FondoCasilla, contenido);
        Caja(x + 4f, y + h - 3f, w - 8f, 1f, ColorDe(s.rareza), contenido);   // La rayita de su rareza.

        bool tuya = Skins.Tiene(s);
        Dibujar(Skins.Icono(s), x + w / 2f, y + (h - 4f) / 2f, w - 6f, h - 10f, tuya ? Color.white : Apagada);

        // Las especiales que aún no tienes: un candadito arriba a la derecha.
        if (s.rareza == Rareza.Especial && !tuya)
        {
            Candado(x + w - 9f, y + 3f);
        }
        // La que llevas puesta: un cuadradito verde arriba a la izquierda.
        if (EnArmario && s == Skins.Puesta(grupoTienda))
        {
            Caja(x + 3f, y + 3f, 4f, 4f, Verde, contenido);
        }
        huecos.Add(new Hueco { tipo = Tipo.Casilla, indice = k, zona = new Rect(x - 2f, y - 2f, w + 4f, h + 4f) });
    }

    // Dibuja un sprite centrado en (cx, cy), lo más grande que quepa en
    // ancho x alto sin deformarlo: aumentado 1, 2, 3... veces, para que los
    // píxeles sigan siendo cuadrados.
    private void Dibujar(Sprite dibujo, float cx, float cy, float ancho, float alto, Color color)
    {
        if (dibujo == null)
        {
            return;
        }
        float dw = dibujo.rect.width, dh = dibujo.rect.height;
        float veces = Mathf.Max(1f, Mathf.Floor(Mathf.Min(ancho / dw, alto / dh)));
        Image img = Caja(Mathf.Round(cx - dw * veces / 2f), Mathf.Round(cy - dh * veces / 2f), dw * veces, dh * veces, color, contenido);
        img.sprite = dibujo;
    }

    private void Candado(float x, float y)
    {
        Caja(x + 1f, y, 4f, 1f, Gris, contenido);
        Caja(x + 1f, y, 1f, 3f, Gris, contenido);
        Caja(x + 4f, y, 1f, 3f, Gris, contenido);
        Caja(x, y + 3f, 6f, 4f, Hex(0xc8962c), contenido);
    }

    // Un botón de texto: borde y letras verdes claras si está marcado.
    // "activo" = false lo pinta gris (no se puede usar ahora).
    private void BotonTexto(string texto, float x, float y, float w, Tipo tipo, bool activo)
    {
        bool marcado = Marcado(tipo);
        Color borde = !activo ? Gris : (marcado ? Verde : Oscuro);
        Caja(x, y, w, 15f, borde, contenido);
        Caja(x + 1f, y + 1f, w - 2f, 13f, marcado && activo ? Hex(0x1d3a28) : Pantallita, contenido);
        Texto(texto, x + w / 2f, y + 2f, borde, TextAnchor.UpperCenter);
        huecos.Add(new Hueco { tipo = tipo, zona = new Rect(x, y, w, 15f) });
    }

    // La ficha del armario: la skin en grande, qué es y "Equipar".
    private void FichaArmario(Skin s)
    {
        Caja(74f, 166f, 384f, 70f, FondoCasilla, contenido);
        bool tuya = Skins.Tiene(s);
        Dibujar(Skins.Icono(s), 108f, 201f, 56f, 60f, tuya ? Color.white : Apagada);
        Texto(s.nombre, 146f, 174f, Verde);
        Texto(Skins.NombreRareza(s.rareza), 146f, 187f, ColorDe(s.rareza));

        Skin puesta = Skins.Puesta(grupoTienda);
        string estado;
        Color colorEstado = Gris;
        if (s == puesta)
        {
            estado = "La llevas puesta.";
        }
        else if (tuya)
        {
            estado = Idioma.T("La que llevas:") + " " + Idioma.T(puesta.nombre);
        }
        else if (s.rareza == Rareza.Especial)
        {
            estado = Idioma.T("Desbloqueable al") + " " + Skins.ComoSeGana(s);
            colorEstado = ColorEspecial;
        }
        else
        {
            estado = "Sale en la tienda.";
        }
        Texto(estado, 146f, 214f, colorEstado);
        BotonTexto(s == puesta ? "Equipada" : "Equipar", 352f, 180f, 90f, Tipo.Boton, tuya && s != puesta);
    }

    // La máquina de bolas: las probabilidades y "Tirar".
    private void MaquinaGacha()
    {
        Caja(74f, 124f, 186f, 112f, FondoCasilla, contenido);
        Image maquina = Caja(84f, 140f, 40f, 58f, Color.white, contenido);
        maquina.sprite = maquinaGacha;
        Texto("Gacha", 134f, 134f, Verde);
        // Lo que sale cada rareza ("%" de cada 100 tiradas).
        Texto(Idioma.T("Común:") + " " + Skins.Porcentaje(Rareza.Comun) + "%", 134f, 150f, ColorComun);
        Texto(Idioma.T("Rara:") + " " + Skins.Porcentaje(Rareza.Rara) + "%", 134f, 162f, ColorRara);
        Texto(Idioma.T("Legendaria:") + " " + Skins.Porcentaje(Rareza.Legendaria) + "%", 134f, 174f, ColorLegendaria);
        // La "pity": cuánto más fácil es que la próxima sea nueva.
        if (Skins.Pity(grupoTienda) > 0)
        {
            Texto(Idioma.T("Suerte extra: +") + Skins.Pity(grupoTienda) + "%", 134f, 186f, Dorado);
        }
        BotonTexto(Idioma.T("Tirar:") + " " + Skins.PrecioTirada + " gold", 134f, 202f, 80f, Tipo.Tirar, Progreso.Monedas >= Skins.PrecioTirada);
    }

    // La ficha de la tienda: la skin a todo color (para ver qué compras) y "Comprar".
    private void FichaTienda(Skin s)
    {
        Caja(268f, 124f, 190f, 112f, FondoCasilla, contenido);
        Dibujar(Skins.Icono(s), 304f, 180f, 60f, 84f, Color.white);
        Texto(s.nombre, 340f, 134f, Verde);
        Texto(Skins.NombreRareza(s.rareza), 340f, 147f, ColorDe(s.rareza));

        int precio = Skins.Precio(s.rareza);
        bool tuya = Skins.Tiene(s);
        if (tuya)
        {
            Texto("Ya la tienes.", 340f, 166f, Gris);
        }
        else if (Progreso.Monedas < precio)
        {
            Texto(Idioma.F("Te faltan {0} gold.", precio - Progreso.Monedas), 340f, 166f, Gris);
        }
        Texto(Idioma.T("En la gacha:") + " " + Skins.Porcentaje(s) + "%", 340f, 180f, Gris);
        BotonTexto(tuya ? "Tuya" : Idioma.T("Comprar:") + " " + precio + " gold", 340f, 202f, 100f, Tipo.Boton, !tuya && Progreso.Monedas >= precio);
    }

    private static Color ColorDe(Rareza r)
    {
        switch (r)
        {
            case Rareza.Comun: return ColorComun;
            case Rareza.Rara: return ColorRara;
            case Rareza.Legendaria: return ColorLegendaria;
            case Rareza.Especial: return ColorEspecial;
            default: return Oscuro;
        }
    }

    // ------------------------------------------------------------------
    // Manejo: teclado, ratón y dedo
    // ------------------------------------------------------------------

    private void ManejarTienda()
    {
        if (girando)
        {
            return;   // Mientras gira la gacha, nada de teclas ni clics.
        }

        if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Backspace)) { Volver(); return; }
        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)
            || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Z)) { Pulsar(); return; }
        if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W)) Saltar(Vector2.down);
        if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) Saltar(Vector2.up);
        if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) Saltar(Vector2.left);
        if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) Saltar(Vector2.right);

        // Ratón y dedo: al moverse, marca lo que haya debajo; al pulsar, lo usa.
        Vector2 p = RatonEnDibujo();
        int debajo = huecos.FindIndex(h => h.zona.Contains(p));
        bool movido = Input.mousePosition != ratonTienda;
        ratonTienda = Input.mousePosition;
        if (debajo >= 0 && (movido || Input.GetMouseButtonDown(0)))
        {
            // Pasar el ratón por encima solo marca; la skin cambia al clicar.
            Marcar(huecos[debajo], Input.GetMouseButtonDown(0));
            if (Input.GetMouseButtonDown(0))
            {
                Pulsar();
            }
        }
    }

    // Marca un hueco. Si es una casilla y "elegir" es true (un clic o las
    // flechas), su skin pasa a la ficha de abajo. Con el ratón solo encima,
    // "elegir" es false: se ilumina, pero la ficha no cambia.
    private void Marcar(Hueco h, bool elegir = true)
    {
        bool cambiaFicha = elegir && h.tipo == Tipo.Casilla && casillaElegida != h.indice;
        if (Marcado(h.tipo, h.indice) && !cambiaFicha)
        {
            return;   // Nada nuevo que enseñar.
        }
        marcadoTipo = h.tipo;
        marcadoIndice = h.indice;
        if (cambiaFicha)
        {
            casillaElegida = h.indice;
        }
        Redibujar();
    }

    // Con las flechas: al hueco más cercano en esa dirección. Lo que está
    // de lado cuenta el doble, para que "derecha" vaya recto y no en diagonal.
    // (La Y del dibujo va hacia abajo: "abajo" es Vector2.up.)
    private void Saltar(Vector2 dir)
    {
        int actual = huecos.FindIndex(h => Marcado(h.tipo, h.indice));
        Vector2 desde = actual >= 0 ? huecos[actual].zona.center : new Vector2(240f, 135f);
        int mejor = -1;
        float mejorNota = float.MaxValue;
        for (int i = 0; i < huecos.Count; i++)
        {
            Vector2 d = huecos[i].zona.center - desde;
            float recto = Vector2.Dot(d, dir);
            if (i == actual || recto <= 1f)
            {
                continue;
            }
            float lado = Mathf.Abs(d.x * dir.y - d.y * dir.x);
            float nota = recto + lado * 2f;
            if (nota < mejorNota)
            {
                mejorNota = nota;
                mejor = i;
            }
        }
        if (mejor >= 0)
        {
            Marcar(huecos[mejor]);
        }
    }

    // Usar lo marcado.
    private void Pulsar()
    {
        List<Skin> skins = SkinsDeLaPantalla();
        Skin s = skins[casillaElegida];
        switch (marcadoTipo)
        {
            case Tipo.Grupo:
                grupoTienda = (GrupoSkin)marcadoIndice;
                casillaElegida = EnArmario ? Skins.Lista(grupoTienda).IndexOf(Skins.Puesta(grupoTienda)) : 0;
                mensaje = "";
                break;

            case Tipo.Casilla:
                // Pulsar una casilla solo la elige (se ve en la ficha de abajo).
                // Para ponértela hay que darle al botón "Equipar".
                casillaElegida = marcadoIndice;
                break;

            case Tipo.Boton:
                if (EnArmario)
                {
                    Poner(s);
                }
                else
                {
                    Comprar(s);
                }
                break;

            case Tipo.Tirar:
                Tirar();
                return;

            case Tipo.Volver:
                Volver();
                return;
        }
        Redibujar();
    }

    private void Poner(Skin s)
    {
        if (Skins.Tiene(s))
        {
            Skins.Poner(s);
            Avisar(Idioma.T("Equipada:") + " " + Idioma.T(s.nombre), Verde);
        }
    }

    private void Comprar(Skin s)
    {
        if (Skins.Tiene(s))
        {
            Avisar("Ya la tienes. Equípala en el armario.", Gris);
        }
        else if (Skins.Comprar(s))
        {
            Avisar("¡Comprada! Equípala en el armario.", Verde);
        }
        else
        {
            Avisar("No tienes monedas suficientes.", Gris);
        }
    }

    private void Avisar(string texto, Color color)
    {
        mensaje = texto;
        colorMensaje = color;
    }

    // Vuelve a montar la pantalla tal como está ahora.
    private void Redibujar()
    {
        Limpiar();
        MontarTienda();
    }

    // ------------------------------------------------------------------
    // La gacha
    // ------------------------------------------------------------------

    private void Tirar()
    {
        bool nueva;
        int devueltas;
        Skin sale = Skins.Tirar(grupoTienda, out nueva, out devueltas);
        if (sale == null)
        {
            Avisar("No tienes monedas suficientes.", Gris);
            Redibujar();
            return;
        }
        StartCoroutine(Girar(sale, nueva, devueltas));
    }

    // El marco verde va saltando de casilla en casilla, cada vez más
    // despacio, hasta pararse en la que ha salido.
    private IEnumerator Girar(Skin sale, bool nueva, int devueltas)
    {
        girando = true;
        mensaje = "";
        int total = SkinsDeLaPantalla().Count;
        int donde = SkinsDeLaPantalla().IndexOf(sale);
        int saltos = total * 3 + donde;   // Tres vueltas y luego hasta ella.
        for (int k = 0; k <= saltos; k++)
        {
            casillaElegida = k % total;
            Redibujar();
            // Al principio 0,04 s por salto; al final, 0,3 s.
            float t = (float)k / saltos;
            yield return new WaitForSeconds(Mathf.Lerp(0.04f, 0.3f, t * t));
        }
        yield return new WaitForSeconds(0.2f);

        girando = false;
        if (sale.rareza == Rareza.Legendaria)
        {
            Sonido.Efecto("Legendaria");   // ¡La buena!
        }
        if (nueva)
        {
            Avisar(Idioma.T("¡Nueva!") + " " + Idioma.T(sale.nombre) + " (" + Idioma.T(Skins.NombreRareza(sale.rareza)) + ")", ColorDe(sale.rareza));
        }
        else
        {
            Avisar(Idioma.F("Repetida: {0}. Te devuelven {1} gold.", Idioma.T(sale.nombre), devueltas), Gris);
        }
        Redibujar();
    }
}

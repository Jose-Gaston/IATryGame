using System.Collections;              // IEnumerator
using System.Collections.Generic;      // List
using UnityEngine;                     // Lo básico de Unity

// Salto infinito: el modo minijuego de Salto. Es otra parte de NivelIslas
// ("partial": la misma clase repartida en dos archivos), así usa sus dibujos
// (enemigos, nubes, cristales) y sus ayudas sin copiarlas.
//
// Cómo va:
//   - Por la izquierda avanza un muro de código verde. Si te alcanza, se acaba.
//   - El mapa se va creando solo, por tramos, delante de ti: suelo llano,
//     huecos, islitas flotando sobre el vacío y escalones.
//   - Si caes por un hueco o te toca un enemigo, también se acaba.
//   - Cada 100 m hay un cartel con la distancia y todo va un poco más rápido
//     (hasta x1,8).
//   - Power-ups en burbuja, todos temporales. Se ven en el propio personaje:
//       Doble salto (aura verde en los pies), Imán (no se ve: las monedas
//       vienen solas), Escudo (burbuja azul alrededor) y Reloj (el muro se
//       congela y va a la mitad de velocidad).
//
// Para que nunca te quedes atrapado injustamente:
//   - Ningún hueco ni subida necesita más que un salto normal (el salto llega
//     a unos 60 px de largo y 50 de alto; aquí los huecos miden como mucho 38
//     y las subidas 22).
//   - El doble salto nunca hace falta para pasar.
//   - Los enemigos no pueden andar por el trozo de suelo donde caes después
//     de un salto, y las islitas siempre flotan sobre el vacío (sin techos).
//   - El muro va más lento que tú: si sigues corriendo, nunca te alcanza.

public partial class NivelIslas
{
    // ------------------------------------------------------------ ajustes

    private const float PixelesPorMetro = 10f;
    private const float VelocidadMuro = 52f;          // Tú andas a 92: el muro siempre es más lento.
    private const float MuroMasLejos = 270f;          // Nunca se queda más atrás de esto (justo fuera de la pantalla).
    private const float SubidaPorCartel = 0.06f;      // Cada 100 m, todo un 6 % más rápido...
    private const float VelocidadMaxima = 1.8f;       // ...hasta x1,8.
    private const float FrenteMuro = 255f;            // Columna del dibujo del muro donde está su borde.

    // Duración de los power-ups (segundos).
    private const float DuraDobleSalto = 10f;
    private const float DuraIman = 10f;
    private const float DuraEscudo = 15f;
    private const float DuraReloj = 6f;
    private const float AvisoFin = 2f;                 // Los últimos 2 s parpadean.

    // ------------------------------------------------------------ estado

    private bool infinito;
    private float hechoHasta;                           // Hasta dónde está creado el mapa (x).
    private float muroX;                                // El borde del muro.
    private bool muroEnMarcha;
    private bool acabado;
    private int metros;
    private int monedasPartida;
    private int siguienteCartel = 100;                  // Los metros del próximo cartel.
    private float siguientePowerUp = 700f;              // La x a partir de la cual sale el próximo.
    private float dobleSalto, iman, escudo, reloj;      // Segundos que les quedan.
    private float relojTrocitos;

    private SpriteRenderer aura, burbujaEscudo;
    private readonly SpriteRenderer[] muro = new SpriteRenderer[2];
    private Sprite muroVerde, muroAzul, cartel;
    private readonly Sprite[] fotogramasAura = new Sprite[2];
    private readonly Dictionary<char, Sprite> cifras = new Dictionary<char, Sprite>();
    private HudSalto hud;

    // Lo que hay que borrar cuando el muro lo deja muy atrás: el dibujo de
    // cada tramo y hasta dónde llega.
    private readonly List<(Transform dibujo, float derecha)> tramos = new List<(Transform, float)>();

    // Un power-up flotando en su burbuja.
    private class PowerUp
    {
        public string tipo;
        public SpriteRenderer dibujo;
        public Vector2 pos;
    }
    private readonly List<PowerUp> powerUps = new List<PowerUp>();

    // Nubes e islas lejanas: dan vueltas detrás de la cámara.
    private readonly List<(SpriteRenderer r, float x, float y, float factor)> lejanos = new List<(SpriteRenderer, float, float, float)>();

    private static readonly string[] TiposPowerUp = { "DobleSalto", "Iman", "Escudo", "Reloj" };
    private static readonly Color AzulEscudo = new Color32(110, 160, 255, 255);
    private static readonly Color VerdeMuro = new Color32(80, 220, 130, 255);

    private static Sprite Cargar(string nombre)
    {
        return Resources.Load<Sprite>("SaltoInfinito/" + nombre);
    }

    // ------------------------------------------------------------ arranque

    private void ConstruirInfinito()
    {
        infinito = true;
        sinContador = true;                 // El marcador es el nuestro (HudSalto).
        limiteDerecho = 10000000f;          // La cámara puede ir tan lejos como llegues.
        Minijuegos.MarcadorPropio = true;

        muroVerde = Cargar("Muro_Verde");
        muroAzul = Cargar("Muro_Azul");
        cartel = Cargar("Cartel");
        fotogramasAura[0] = Cargar("Aura_0");
        fotogramasAura[1] = Cargar("Aura_1");
        foreach (char c in "0123456789m")
        {
            cifras[c] = Cargar("Num_" + c);
        }

        // El suelo de salida, largo y sin nada: para arrancar tranquilo.
        Tramo(-320f, 300f);
        hechoHasta = 300f;
        muroX = -300f;

        // Nubes e islas lejanas.
        for (int i = 0; i < 4; i++)
        {
            Lejano(nube, i * 160f, Random.Range(65f, 105f), 0.7f, -15);
        }
        for (int i = 0; i < 3; i++)
        {
            Lejano(islaLejana, i * 210f + 80f, Random.Range(-5f, 15f), 0.5f, -16);
        }

        // El muro (dos copias, una encima de otra, para que caiga sin fin).
        for (int i = 0; i < 2; i++)
        {
            muro[i] = Piezas.Crear(muroVerde, Color.white, 20, transform, "Muro");
        }

        // Lo que se ve en el personaje: el aura y la burbuja.
        int ordenCubo = jugador.GetComponent<SpriteRenderer>().sortingOrder;
        aura = Piezas.Crear(fotogramasAura[0], Color.white, ordenCubo - 1, transform, "AuraDobleSalto");
        burbujaEscudo = Piezas.Crear(Cargar("Escudo"), Color.white, ordenCubo + 1, transform, "BurbujaEscudo");
        aura.enabled = false;
        burbujaEscudo.enabled = false;

        jugador.Colocar(new Vector2(0f, Suelo + 7f));
        jugador.Salvar = Salvar;

        hud = gameObject.AddComponent<HudSalto>();
        hud.Iniciar((RectTransform)contador.transform.parent, contador.font, moneda[0]);
        Minijuegos.Cambio += Marcador;
        Marcador();

        Generar();
    }

    private void OnDestroy()
    {
        if (infinito)
        {
            Minijuegos.MarcadorPropio = false;
            Minijuegos.Cambio -= Marcador;
        }
    }

    private IEnumerator EmpezarInfinito()
    {
        AvisoVidas.Redibujar();   // Ya con nuestro marcador: sin el de puntos de siempre.
        yield return new WaitForSeconds(0.4f);
        StartCoroutine(SoltarMuro());
    }

    // El muro espera un momento antes de arrancar.
    private IEnumerator SoltarMuro()
    {
        yield return new WaitForSeconds(1.2f);
        muroEnMarcha = true;
    }

    private void Marcador()
    {
        if (hud != null)
        {
            hud.Dibujar(metros, monedasPartida, Time.timeScale > 0f ? Time.timeScale : 1f);
        }
    }

    // ------------------------------------------------------------ el mapa

    // Crea tramos hasta un poco más allá del borde derecho de la pantalla.
    private void Generar()
    {
        while (hechoHasta < CamaraX + 520f)
        {
            NuevoTramo();
        }
    }

    // Lo difícil que se pone (0 al principio, 1 a partir de 1.500 m).
    private float Dureza => Mathf.Clamp01(hechoHasta / 15000f);

    // El hueco más largo que puede salir ahora (siempre se salta sin doble salto).
    private float HuecoMaximo => Mathf.Lerp(24f, 38f, Dureza);

    private void NuevoTramo()
    {
        // Los primeros metros, tranquilos.
        if (hechoHasta < 700f)
        {
            Hueco(Mathf.Min(22f, HuecoMaximo));
            Llano(Random.Range(150f, 220f), false);
            return;
        }
        float r = Random.value;
        if (r < 0.28f)
        {
            Llano(Random.Range(140f, 260f), true);
        }
        else if (r < 0.56f)
        {
            Hueco(HuecoMaximo);
            Llano(Random.Range(120f, 220f), true);
        }
        else if (r < 0.80f)
        {
            Islitas();
            Llano(Random.Range(120f, 200f), true);
        }
        else
        {
            Escalones();
        }
    }

    // Un hueco, con un arco de monedas encima a veces (justo donde pasas al saltar).
    private void Hueco(float maximo)
    {
        float ancho = Random.Range(16f, maximo);
        if (Random.value < 0.5f)
        {
            float centro = hechoHasta + ancho / 2f;
            PonerMoneda(new Vector2(centro - 10f, Suelo + 28f));
            PonerMoneda(new Vector2(centro, Suelo + 36f));
            PonerMoneda(new Vector2(centro + 10f, Suelo + 28f));
        }
        hechoHasta += ancho;
    }

    // Suelo llano. Los primeros 70 px son la zona donde caes: ahí no puede
    // llegar ningún enemigo.
    private void Llano(float largo, bool conEnemigos)
    {
        float izquierda = hechoHasta, derecha = hechoHasta + largo;
        Transform t = Tramo(izquierda, derecha);

        // Un cristal de decorado de vez en cuando.
        if (Random.value < 0.3f)
        {
            Decorado(cristal, new Vector2(Random.Range(izquierda + 10f, derecha - 10f), Suelo), 0).transform.SetParent(t, true);
        }

        // Monedas en fila.
        if (Random.value < 0.4f)
        {
            int n = Random.Range(3, 6);
            float x0 = Random.Range(izquierda + 20f, Mathf.Max(izquierda + 21f, derecha - 20f - n * 12f));
            for (int i = 0; i < n; i++)
            {
                PonerMoneda(new Vector2(x0 + i * 12f, Suelo + 12f));
            }
        }

        // Un enemigo, cada vez más a menudo.
        if (conEnemigos && largo >= 150f && Random.value < 0.35f + 0.4f * Dureza)
        {
            PonerEnemigoInfinito(izquierda, derecha);
        }

        // El cartel de los metros.
        float marca = siguienteCartel * PixelesPorMetro;
        if (marca < derecha - 22f)
        {
            Cartel(Mathf.Max(marca, izquierda + 24f), siguienteCartel, t);
            siguienteCartel += 100;
        }

        // Un power-up en su burbuja, a la altura de un salto normal.
        if (izquierda + largo / 2f >= siguientePowerUp && largo >= 100f)
        {
            float x = izquierda + largo / 2f;
            PonerPowerUp(TiposPowerUp[Random.Range(0, TiposPowerUp.Length)], new Vector2(x, Suelo + Random.Range(28f, 36f)));
            siguientePowerUp = x + Random.Range(400f, 650f);
        }

        hechoHasta = derecha;
    }

    private void PonerEnemigoInfinito(float izquierda, float derecha)
    {
        float desde = izquierda + 80f;
        float x = Random.Range(desde, derecha - 30f);
        float r = Random.value;
        EnemigoSalto e;
        if (hechoHasta > 3000f && r < 0.2f && derecha - izquierda >= 200f)
        {
            // El brincador, lejos de donde caes: salta hacia ti al acercarte.
            x = Random.Range(izquierda + 130f, derecha - 30f);
            e = PonerEnemigo(EnemigoSalto.Forma.Brincador, brincador, new Vector2(x, Suelo), true, perla);
            e.ColorTrozos = Azul;
        }
        else if (hechoHasta > 1500f && r < 0.45f)
        {
            e = PonerEnemigo(EnemigoSalto.Forma.Tirador, caracol, new Vector2(x, Suelo), false, perla);
            e.ColorTrozos = Lila;
        }
        else
        {
            bool gomi = Random.value < 0.5f;
            e = PonerEnemigo(EnemigoSalto.Forma.Andante, gomi ? gominola : escarabajo, new Vector2(x, Suelo), true, perla);
            e.ColorTrozos = gomi ? Rosa : Menta;
        }
        // En el modo minijuegos, algunos salen de color (más cuanto más lejos
        // llegas: cada 2000 píxeles cuenta como una ronda más).
        int color = MonstruosColor.Elegir((int)(hechoHasta / 2000f));
        if (color > 0)
        {
            string clase = e.Tipo == EnemigoSalto.Forma.Brincador ? "Brincador"
                         : e.Tipo == EnemigoSalto.Forma.Tirador ? "Caracol"
                         : (e.ColorTrozos == Rosa ? "Gominola" : "Escarabajo");
            e.PonerColor(color, MonstruosColor.Dibujos("ReinoOleadas/E_" + clase, color, 2));
        }

        // Que no ande hasta la zona donde caes.
        e.LimiteIzquierdo = desde;
        e.LimiteDerecho = derecha - 8f;
    }

    // De 1 a 3 islitas sobre el vacío. Cada salto: como mucho el hueco
    // máximo de largo y 22 px de subida.
    private void Islitas()
    {
        int cuantas = Random.Range(1, 4);
        float x = hechoHasta;
        float altura = 0f;
        for (int i = 0; i < cuantas; i++)
        {
            x += Random.Range(18f, HuecoMaximo);
            altura = i == 0 ? Random.Range(14f, 24f) : Mathf.Clamp(altura + Random.Range(-14f, 22f), 14f, 40f);
            float ancho = Random.Range(36f, 56f);
            Transform t = DibujoSalto.Isla(cuadrado, transform, x, x + ancho, Suelo + altura, 3);
            Caja(new Vector2(x + ancho / 2f, Suelo + altura - 6f), new Vector2(ancho, 12f));
            tramos.Add((t, x + ancho));
            for (int k = 0; k < 3; k++)
            {
                PonerMoneda(new Vector2(x + ancho / 2f + (k - 1) * 10f, Suelo + altura + 12f));
            }
            x += ancho;
        }
        hechoHasta = x + Random.Range(18f, HuecoMaximo);
    }

    // Suelo con columnas de roca que se suben como una escalera (22 px cada
    // escalón; si fallas, caes al suelo y lo vuelves a intentar).
    private void Escalones()
    {
        int[][] formas = { new[] { 22 }, new[] { 22, 44 }, new[] { 22, 44, 22 }, new[] { 22, 44, 66, 44, 22 } };
        int[] alturas = formas[Random.Range(0, Dureza > 0.4f ? formas.Length : 3)];
        float izquierda = hechoHasta;
        float derecha = izquierda + 70f + alturas.Length * Paso + 40f;
        Transform t = Tramo(izquierda, derecha);
        for (int i = 0; i < alturas.Length; i++)
        {
            float cx = izquierda + 70f + i * Paso;
            Columna(cx, alturas[i]).SetParent(t, true);
            PonerMoneda(new Vector2(cx, Suelo + alturas[i] + 12f));
        }
        hechoHasta = derecha;
    }

    // Una isla grande que hace de suelo. Devuelve su dibujo (para colgarle
    // decorados y borrarlo todo junto).
    private Transform Tramo(float izquierda, float derecha)
    {
        Transform t = DibujoSalto.Isla(cuadrado, transform, izquierda, derecha, Suelo, DibujoSalto.CapasSuelo);
        Caja(new Vector2((izquierda + derecha) / 2f, Suelo - 60f), new Vector2(derecha - izquierda, 120f));
        tramos.Add((t, derecha));
        return t;
    }

    // El cartel de madera con los metros ("200 m").
    private void Cartel(float x, int valor, Transform padre)
    {
        SpriteRenderer tabla = Decorado(cartel, new Vector2(x, Suelo), 0);
        tabla.transform.SetParent(padre, true);
        string texto = valor + " m";
        float ancho = 0f;
        foreach (char c in texto)
        {
            ancho += c == ' ' ? 4f : cifras[c].rect.width;
        }
        float izquierda = x - 22f + Mathf.Round((44f - ancho) / 2f);
        float arriba = Suelo + 35f - 1f;
        foreach (char c in texto)
        {
            if (c == ' ')
            {
                izquierda += 4f;
                continue;
            }
            Sprite s = cifras[c];
            SpriteRenderer r = Piezas.Crear(s, Color.white, 1, padre, "Cifra");
            r.transform.position = Piezas.Ajustar(new Vector2(izquierda + s.rect.width / 2f, arriba - s.rect.height / 2f), s.rect.size);
            izquierda += s.rect.width;
        }
    }

    private void PonerPowerUp(string tipo, Vector2 pos)
    {
        PowerUp p = new PowerUp { tipo = tipo, pos = pos };
        p.dibujo = Piezas.Crear(Cargar("Burbuja_" + tipo), Color.white, 4, transform, "PowerUp");
        powerUps.Add(p);
    }

    private void Lejano(Sprite s, float x, float y, float factor, int orden)
    {
        lejanos.Add((Piezas.Crear(s, Color.white, orden, transform, s.name), x, y, factor));
    }

    // ------------------------------------------------------------ cada fotograma

    private void ActualizarInfinito()
    {
        if (acabado)
        {
            return;
        }
        // Si te has caído por un hueco sin escudo, ya se ha acabado (lo hace Vidas).
        if (!Minijuegos.Activo || Vidas.Reiniciando)
        {
            acabado = true;
            return;
        }
        float dt = Time.deltaTime;
        Generar();

        // Los metros: 10 puntos cada uno, y cada 100 m todo más rápido.
        int ahora = Mathf.Max(0, Mathf.FloorToInt(jugador.Posicion.x / PixelesPorMetro));
        if (ahora > metros)
        {
            int nuevos = ahora - metros;
            int antes = metros / 100;
            metros = ahora;
            if (metros / 100 > antes && !Pausa.Activa)
            {
                Time.timeScale = Mathf.Min(VelocidadMaxima, 1f + SubidaPorCartel * (metros / 100));
            }
            Minijuegos.Sumar(10 * nuevos);   // Esto también redibuja el marcador.
        }

        // Los relojes de los power-ups.
        dobleSalto = Mathf.Max(0f, dobleSalto - dt);
        iman = Mathf.Max(0f, iman - dt);
        escudo = Mathf.Max(0f, escudo - dt);
        reloj = Mathf.Max(0f, reloj - dt);
        jugador.DobleSalto = dobleSalto > 0f;

        // El muro avanza (a la mitad con el reloj) y nunca se queda muy atrás.
        if (muroEnMarcha)
        {
            muroX += VelocidadMuro * (reloj > 0f ? 0.5f : 1f) * dt;
        }
        muroX = Mathf.Max(muroX, jugador.Posicion.x - MuroMasLejos);

        // Se va comiendo el suelo: unos trocitos verdes saltan en su borde.
        relojTrocitos += dt;
        if (muroEnMarcha && relojTrocitos > 0.15f && Choca(new Vector2(muroX + 2f, Suelo - 3f), Vector2.one))
        {
            relojTrocitos = 0f;
            Trocitos(new Vector2(muroX + 2f, Suelo + 1f), reloj > 0f ? (Color)new Color32(200, 230, 255, 255) : VerdeMuro, 2);
        }

        // ¿Te ha alcanzado?
        if (jugador.Controlable && jugador.Posicion.x - jugador.Tam.x / 2f < muroX)
        {
            if (!Salvar())
            {
                acabado = true;
                jugador.Controlable = false;
                Vidas.Perder();   // En minijuegos: récord y vuelta a la lista.
                return;
            }
        }

        // El imán: las monedas cercanas vienen hacia ti.
        if (iman > 0f)
        {
            foreach (Moneda m in monedas)
            {
                if (m == null) continue;
                Vector2 d = jugador.Posicion - m.Posicion;
                if (d.magnitude < 110f)
                {
                    m.Mover(m.Posicion + d.normalized * Mathf.Min(d.magnitude, 220f * dt));
                }
            }
        }

        // Los power-ups: flotan y se cogen al tocarlos.
        for (int i = powerUps.Count - 1; i >= 0; i--)
        {
            PowerUp p = powerUps[i];
            Vector2 donde = p.pos + new Vector2(0f, Mathf.Round(Mathf.Sin(Time.time * 3f + p.pos.x) * 2f));
            p.dibujo.transform.position = Piezas.Ajustar(donde, new Vector2(23f, 23f));
            if (Vector2.Distance(jugador.Posicion, donde) < 16f)
            {
                Coger(p.tipo);
                Destroy(p.dibujo.gameObject);
                powerUps.RemoveAt(i);
            }
            else if (p.pos.x < muroX - 20f)
            {
                Destroy(p.dibujo.gameObject);
                powerUps.RemoveAt(i);
            }
        }

        Borrar();
    }

    private void Coger(string tipo)
    {
        switch (tipo)
        {
            case "DobleSalto": dobleSalto = DuraDobleSalto; break;
            case "Iman": iman = DuraIman; break;
            case "Escudo": escudo = DuraEscudo; break;
            case "Reloj": reloj = DuraReloj; break;
        }
        Trocitos(jugador.Posicion + new Vector2(0f, 6f), Color.white, 8);
        Sonido.Efecto("PowerUp");
    }

    // Al coger una moneda: 25 puntos.
    protected override void AlCogerMoneda()
    {
        if (!infinito)
        {
            return;
        }
        monedasPartida++;
        Minijuegos.Sumar(25);
    }

    // Lo pregunta el cubo antes de perder (golpe o caída), y nosotros si te
    // alcanza el muro. Con escudo: la burbuja estalla y te salva una vez.
    private bool Salvar()
    {
        if (escudo <= 0f || acabado)
        {
            return false;
        }
        escudo = 0f;
        Trocitos(jugador.Posicion, AzulEscudo, 12);
        Sonido.Efecto("Explosion", 0.5f, 1.6f);
        // Si estás pegado al muro, lo empujamos hacia atrás para darte aire.
        if (jugador.Posicion.x - muroX < 80f)
        {
            muroX = jugador.Posicion.x - 120f;
        }
        return true;
    }

    // Borra lo que el muro ha dejado muy atrás (dibujos, cajas, monedas y
    // enemigos), para que el juego no se vaya llenando de cosas.
    private void Borrar()
    {
        float limite = muroX - 300f;
        for (int i = tramos.Count - 1; i >= 0; i--)
        {
            if (tramos[i].derecha < limite)
            {
                if (tramos[i].dibujo != null) Destroy(tramos[i].dibujo.gameObject);
                tramos.RemoveAt(i);
            }
        }
        Solidos.RemoveAll(s => s.Centro.x + s.Tam.x / 2f < limite);
        foreach (Moneda m in monedas)
        {
            if (m != null && m.Posicion.x < muroX - 20f) Destroy(m.gameObject);
        }
        foreach (EnemigoSalto e in enemigos)
        {
            if (e != null && e.Posicion.x < muroX - 10f) Destroy(e.gameObject);
        }
    }

    // ------------------------------------------------------------ dibujos (tras la cámara)

    protected override void TrasCamara()
    {
        if (!infinito)
        {
            return;
        }
        float t = Time.time;

        // El muro: su borde en muroX y el código cayendo sin parar.
        Sprite s = reloj > 0f ? muroAzul : muroVerde;
        float caida = Mathf.Repeat(t * 18f, 288f);
        for (int i = 0; i < 2; i++)
        {
            muro[i].sprite = s;
            float arriba = 135f + 288f - caida - i * 288f;
            Vector2 centro = new Vector2(muroX - FrenteMuro + s.rect.width / 2f, arriba - 144f);
            muro[i].transform.position = Piezas.Ajustar(new Vector2(Mathf.Round(centro.x), Mathf.Round(centro.y)), s.rect.size);
        }

        // El aura del doble salto en los pies (parpadea al acabarse).
        aura.enabled = dobleSalto > 0f && (dobleSalto > AvisoFin || (int)(dobleSalto * 8f) % 2 == 0);
        if (aura.enabled)
        {
            aura.sprite = fotogramasAura[(int)(t * 5f) % 2];
            Vector2 pies = jugador.Posicion + new Vector2(0f, -jugador.Tam.y / 2f);
            aura.transform.position = Piezas.Ajustar(pies + new Vector2(0.5f, 3f), new Vector2(25f, 16f));
        }

        // La burbuja del escudo alrededor (parpadea al acabarse).
        burbujaEscudo.enabled = escudo > 0f && (escudo > AvisoFin || (int)(escudo * 8f) % 2 == 0);
        if (burbujaEscudo.enabled)
        {
            burbujaEscudo.transform.position = Piezas.Ajustar(jugador.Posicion, new Vector2(27f, 27f));
        }

        // Nubes e islas lejanas: se mueven más despacio que el mapa y, cuando
        // salen por la izquierda, vuelven a entrar por la derecha.
        foreach ((SpriteRenderer r, float x, float y, float factor) in lejanos)
        {
            float o = Mathf.Repeat(x - CamaraX * (1f - factor) + 320f, 640f) - 320f;
            r.transform.position = Piezas.Ajustar(new Vector2(CamaraX + o, y), r.sprite.rect.size);
        }
    }
}

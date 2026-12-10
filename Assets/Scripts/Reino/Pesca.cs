using System.Collections;              // IEnumerator
using System.Collections.Generic;      // List
using UnityEngine;                     // Lo básico de Unity

// Pesca: un minijuego en un estanque grande del bosque de Reino. Lo crea
// Reino al empezar si se juega desde el menú de minijuegos (Minijuegos.Modo("Pesca")).
//
// Cómo va:
//   1. Apuntar: con las flechas (o el ratón) mueves la mira por el agua.
//      Con Espacio (o un clic en el agua) lanzas el corcho.
//      En el móvil, como en Reino: el joystick mueve la mira y el botón de
//      la espada lanza, clava y (mantenido) sube la zona verde.
//   2. Esperar: un pez se acerca, mordisquea (el corcho se mueve) y pica:
//      sale una "!" y tienes un momento para pulsar Espacio.
//   3. La pelea: al lado del muelle sale una barra. Mantén Espacio (o el
//      ratón, o el dedo) para subir la zona verde y que el pez quede dentro.
//      Dentro, se llena la barra amarilla; fuera, baja. Llena = lo pescas;
//      vacía = se escapa y pierdes un anzuelo.
//   4. Cofre: 1 de cada 10 peleas sale un cofre en la barra. Si mantienes la
//      zona verde encima de él 2 segundos, es tuyo (monedas, un anzuelo o un
//      power-up). Pero mientras vas a por él, el pez se te puede escapar.
//
// Los peces tienen los colores de Reino: normal, blanco, verde, azul, lila y
// dorado. Cuanto mejor es el color, más puntos y monedas da y más pelea.
// Tienes 5 anzuelos. Cada pez que pescas hace que los siguientes sean más
// fuertes: llega un momento en que es muy difícil (no es infinito "fácil").
//
// Power-ups (burbujas en el agua: lanza el corcho encima para cogerlos):
//   Cebo dorado: los 3 peces siguientes son más raros (el corcho se vuelve dorado).
//   Carrete: 20 s con la zona verde más grande (la caña brilla en verde).
//   Red: el siguiente pez no se puede escapar (se ve una red bajo el muelle).
//
// Aquí todo se piensa en píxeles de la imagen (x hacia la derecha, y hacia
// abajo, de 0 a 480 y de 0 a 270) y se pasa al mundo con Reino.Img.

public class Pesca : MonoBehaviour
{
    // ------------------------------------------------------------ ajustes

    // El agua: una elipse (centro y radios).
    private static readonly Vector2 CentroAgua = new Vector2(240f, 118f);
    private static readonly Vector2 RadioAgua = new Vector2(190f, 78f);

    private static readonly Vector2 PosCubo = new Vector2(240f, 162f);      // Centro del cubo en el muelle.
    private static readonly Vector2 PuntaCana = new Vector2(254.5f, 150.5f);
    private static readonly Vector2 PosBarra = new Vector2(268f, 150f);     // Esquina de arriba a la izquierda.
    private const float AltoBarra = 78f;                                     // Por dentro.

    private const int AnzuelosMaximos = 5;
    private const int PecesNadando = 6;

    // Por color (0 normal ... 5 dorado): puntos y monedas.
    private static readonly string[] NombreColor = { "Normal", "Blanco", "Verde", "Azul", "Lila", "Dorado" };
    private static readonly int[] PuntosColor = { 10, 20, 35, 60, 100, 250 };
    private static readonly int[] MonedasColor = { 1, 2, 3, 5, 8, 15 };

    private static readonly Color Rojo = new Color32(232, 88, 74, 255);
    private static readonly Color Oro = new Color32(242, 193, 78, 255);
    private static readonly Color VerdeZona = new Color32(80, 200, 120, 255);
    private static readonly Color FondoBarra = new Color32(30, 60, 90, 255);
    private static readonly Color BordeBarra = new Color32(42, 34, 56, 255);

    // ------------------------------------------------------------ estado

    private enum Estado { Apuntar, Lanzando, Esperando, Pica, Pelea, Cobrando, Fin }
    private Estado estado = Estado.Fin;

    private Reino reino;
    private HudPesca hud;
    private readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

    public int Anzuelos { get; private set; } = AnzuelosMaximos;
    public int Pescados { get; private set; }

    private Vector2 mira = new Vector2(240f, 95f);
    private Vector2 corcho;               // Dónde está el corcho (en el agua).
    private Vector3 ratonAntes;
    private float reloj;                  // Para lo que dura cada estado.

    // Los peces que nadan.
    private class Pez
    {
        public Vector2 pos, destino;
        public int color;
        public bool interesado, huye;
        public SpriteRenderer sombra, brillo;
    }
    private readonly List<Pez> peces = new List<Pez>();
    private Pez picando;                  // El que se ha acercado al corcho.
    private int mordiscos;

    // La pelea.
    private float zonaY, zonaVel, pezY, pezDestino, pezReloj, progreso;
    private float tamZona, rapidezPez, cambioPez, perdida;
    private bool hayCofre, cofreCogido;
    private float cofreY, cofreProgreso, cofreSale;

    // Power-ups.
    private int cebo;                     // Peces que quedan con el cebo dorado.
    private float carrete;                // Segundos de carrete.
    private bool red;
    private class Burbuja { public string tipo; public Vector2 pos; public float vida; public SpriteRenderer dibujo; }
    private readonly List<Burbuja> burbujas = new List<Burbuja>();
    private float siguienteBurbuja = 12f;

    // Dibujos.
    private SpriteRenderer fondo, cubo, cana, dibujoCorcho, dibujoMira, exclamacion, dibujoRed, onda;
    private SpriteRenderer barraBorde, barraFondo, zona, marcaPez, progresoBorde, progresoBarra, dibujoCofre, cofreBorde, cofreBarra;
    private readonly List<SpriteRenderer> sedal = new List<SpriteRenderer>();
    private float ondaReloj = -1f;

    private Sprite Dibujo(string nombre)
    {
        if (!cache.TryGetValue(nombre, out Sprite s))
        {
            s = Resources.Load<Sprite>("Pesca/" + nombre);
            cache[nombre] = s;
        }
        return s;
    }

    // ------------------------------------------------------------ arranque

    public void Preparar(Reino r)
    {
        reino = r;
        Minijuegos.MarcadorPropio = true;
        AvisoVidas.Redibujar();

        // El estanque tapa el fondo de la sala (va pegado a la cámara, un poco delante).
        fondo = Piezas.Crear(Dibujo("Fondo"), Color.white, -19, Camera.main.transform, "FondoPesca");
        fondo.transform.localPosition = new Vector3(0f, 0f, 10f);

        cubo = Nuevo("Cubo", 5);
        cana = Nuevo("Cana", 6);
        Poner(cubo, PosCubo);
        Poner(cana, new Vector2(250f, 155f));
        dibujoRed = Nuevo("Red", 4);
        Poner(dibujoRed, new Vector2(240f, 180f));
        dibujoCorcho = Nuevo("Corcho", 8);
        dibujoMira = Nuevo("Mira", 8);
        exclamacion = Nuevo("Exclamacion", 30);
        Poner(exclamacion, PosCubo + new Vector2(0f, -22f));
        onda = Nuevo("Onda", 7);

        // La barra de la pelea (con rectángulos de color).
        barraBorde = Caja(BordeBarra, 20);
        barraFondo = Caja(FondoBarra, 21);
        zona = Caja(VerdeZona, 22);
        dibujoCofre = Nuevo("Cofre", 23);
        marcaPez = Nuevo("Pez_Normal", 24);
        progresoBorde = Caja(BordeBarra, 20);
        progresoBarra = Caja(Oro, 21);
        cofreBorde = Caja(BordeBarra, 20);
        cofreBarra = Caja(Oro, 21);
        Rect(barraBorde, PosBarra, new Vector2(14f, AltoBarra + 2f));
        Rect(barraFondo, PosBarra + new Vector2(1f, 1f), new Vector2(12f, AltoBarra));
        Rect(progresoBorde, PosBarra + new Vector2(17f, 0f), new Vector2(5f, AltoBarra + 2f));
        Rect(cofreBorde, PosBarra + new Vector2(1f, AltoBarra + 4f), new Vector2(12f, 3f));

        for (int i = 0; i < 90; i++)
        {
            SpriteRenderer p = Piezas.Crear(reino.Cuadrado, new Color(0.9f, 0.9f, 0.9f, 0.85f), 7, transform, "Sedal");
            p.enabled = false;
            sedal.Add(p);
        }
        for (int i = 0; i < PecesNadando; i++)
        {
            NuevoPez();
        }

        hud = gameObject.AddComponent<HudPesca>();
        hud.Iniciar(this, (RectTransform)reino.Contador.transform.parent, reino.Contador.font);
        Minijuegos.Cambio += Marcador;
        MostrarBarra(false);
        Dibujar();
    }

    public void Empezar()
    {
        estado = Estado.Apuntar;
        ratonAntes = Input.mousePosition;
    }

    private void OnDestroy()
    {
        Minijuegos.MarcadorPropio = false;
        Minijuegos.Cambio -= Marcador;
    }

    private void Marcador()
    {
        if (hud != null) hud.Dibujar();
    }

    // ------------------------------------------------------------ ayudas de dibujo

    private SpriteRenderer Nuevo(string dibujo, int orden)
    {
        return Piezas.Crear(Dibujo(dibujo), Color.white, orden, transform, dibujo);
    }

    private SpriteRenderer Caja(Color color, int orden)
    {
        return Piezas.Crear(reino.Cuadrado, color, orden, transform, "Barra");
    }

    // Coloca un dibujo con su centro en un punto de la imagen.
    private static void Poner(SpriteRenderer r, Vector2 centro)
    {
        r.transform.position = Piezas.Ajustar(Reino.Img(centro.x, centro.y), r.sprite.rect.size);
    }

    // Un rectángulo de color a partir de su esquina de arriba a la izquierda.
    private static void Rect(SpriteRenderer r, Vector2 esquina, Vector2 tam)
    {
        Piezas.Rectangulo(r, Reino.Img(esquina.x + tam.x / 2f, esquina.y + tam.y / 2f), tam);
    }

    // ¿Está este punto en el agua (y no pegado a la orilla ni en el muelle)?
    private static bool EnElAgua(Vector2 p, float margen = 0.82f)
    {
        Vector2 d = new Vector2((p.x - CentroAgua.x) / RadioAgua.x, (p.y - CentroAgua.y) / RadioAgua.y);
        bool muelle = p.x > 218f && p.x < 262f && p.y > 140f;
        return d.sqrMagnitude < margen && !muelle;
    }

    private static Vector2 PuntoDelAgua()
    {
        for (int i = 0; i < 50; i++)
        {
            Vector2 p = new Vector2(Random.Range(60f, 420f), Random.Range(45f, 190f));
            if (EnElAgua(p, 0.7f)) return p;
        }
        return CentroAgua;
    }

    // ------------------------------------------------------------ los peces

    // Lo fuerte que se pone: cuantos más peces llevas, más raros y más peleones.
    private int ElegirColor()
    {
        int n = Pescados;
        float[] peso =
        {
            Mathf.Max(4f, 50f - 3f * n),   // Normal: cada vez menos.
            30f,
            14f + n,
            6f + 1.2f * n,
            2.5f + 0.8f * n,
            0.8f + 0.35f * n,              // Dorado: cada vez más (y más difícil).
        };
        float total = 0f;
        foreach (float p in peso) total += p;
        float r = Random.value * total;
        for (int i = 0; i < peso.Length; i++)
        {
            r -= peso[i];
            if (r <= 0f) return i;
        }
        return 0;
    }

    private void NuevoPez()
    {
        Pez p = new Pez { pos = PuntoDelAgua(), color = ElegirColor() };
        p.destino = PuntoDelAgua();
        p.sombra = Nuevo("Sombra", 2);
        p.brillo = Nuevo("Brillo", 3);
        peces.Add(p);
    }

    private void QuitarPez(Pez p)
    {
        Destroy(p.sombra.gameObject);
        Destroy(p.brillo.gameObject);
        peces.Remove(p);
    }

    private void Nadar(float dt)
    {
        for (int i = peces.Count - 1; i >= 0; i--)
        {
            Pez p = peces[i];
            Vector2 a;
            float rapidez;
            if (p.huye)
            {
                a = p.destino;
                rapidez = 90f;
            }
            else if (p.interesado)
            {
                a = corcho + new Vector2(10f, 2f);   // Con la boca en el corcho.
                rapidez = 28f;
            }
            else
            {
                a = p.destino;
                rapidez = 14f + p.color * 2f;
            }
            Vector2 antes = p.pos;
            p.pos = Vector2.MoveTowards(p.pos, a, rapidez * dt);
            if (!p.interesado && Vector2.Distance(p.pos, p.destino) < 2f)
            {
                if (p.huye)
                {
                    QuitarPez(p);
                    NuevoPez();
                    continue;
                }
                p.destino = PuntoDelAgua();
            }
            Poner(p.sombra, p.pos);
            if (Mathf.Abs(p.pos.x - antes.x) > 0.01f)
            {
                p.sombra.flipX = p.pos.x > antes.x;   // El dibujo mira a la izquierda.
            }
            // Los raros (azul en adelante) brillan de vez en cuando.
            p.brillo.enabled = p.color >= 3 && (int)(Time.time * 2f + p.pos.x) % 3 == 0;
            Poner(p.brillo, p.pos + new Vector2(-4f, -3f));
        }
    }

    // ------------------------------------------------------------ cada fotograma

    private void Update()
    {
        float dt = Time.deltaTime;
        if (estado == Estado.Fin || dt <= 0f)
        {
            return;
        }
        if (!Minijuegos.Activo)
        {
            estado = Estado.Fin;   // Se ha acabado (sin anzuelos).
            return;
        }

        bool pulsa = false, mantiene = false;
        if (!Pausa.Bloquea)
        {
            pulsa = Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Z);
            mantiene = Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.Return) || Input.GetKey(KeyCode.Z);
            if (ControlesMovil.Activo)
            {
                // En el móvil, el botón de la espada (los dedos no hacen de
                // ratón: tocar el joystick no debe lanzar).
                ControlesMovil.Mostrar(false, true);
                pulsa |= ControlesMovil.AtaquePulsado;
                mantiene |= ControlesMovil.AtaqueSostenido;
            }
            else
            {
                pulsa |= Input.GetMouseButtonDown(0);
                mantiene |= Input.GetMouseButton(0);
            }
        }
        reloj += dt;
        carrete = Mathf.Max(0f, carrete - dt);

        switch (estado)
        {
            case Estado.Apuntar: Apuntar(dt, pulsa); break;
            case Estado.Esperando: Esperar(pulsa); break;
            case Estado.Pica: Picar(pulsa); break;
            case Estado.Pelea: Pelear(dt, mantiene); break;
        }
        Nadar(dt);
        Burbujas(dt);
        Dibujar();
    }

    // 1. Mover la mira y lanzar.
    private void Apuntar(float dt, bool pulsa)
    {
        Vector2 mover = Vector2.zero;
        if (!Pausa.Bloquea)
        {
            mover = new Vector2(Input.GetAxisRaw("Horizontal"), -Input.GetAxisRaw("Vertical"));
            if (ControlesMovil.Activo)
            {
                mover += new Vector2(ControlesMovil.Eje.x, -ControlesMovil.Eje.y);   // En la imagen, y va hacia abajo.
                mover = Vector2.ClampMagnitude(mover, 1f);
            }
        }
        // Por partes: así resbala por la orilla en vez de quedarse pegada.
        Vector2 nueva = mira + new Vector2(mover.x, 0f) * 120f * dt;
        if (EnElAgua(nueva)) mira = nueva;
        nueva = mira + new Vector2(0f, mover.y) * 120f * dt;
        if (EnElAgua(nueva)) mira = nueva;

        if (ControlesMovil.Activo)
        {
            // En el móvil no se apunta con el dedo: solo con el joystick.
            if (pulsa && reloj > 0.25f) StartCoroutine(Lanzar());
            return;
        }

        // El ratón (o el dedo) también apunta: donde lo pongas sobre el agua.
        Vector2 raton = RatonEnImagen();
        bool ratonEnAgua = EnElAgua(raton);
        if ((Input.mousePosition - ratonAntes).sqrMagnitude > 1f && ratonEnAgua)
        {
            mira = raton;
        }
        ratonAntes = Input.mousePosition;
        if (Input.GetMouseButtonDown(0) && !Pausa.Bloquea)
        {
            if (!ratonEnAgua) return;   // Un clic fuera del agua no lanza.
            mira = raton;
        }

        if (pulsa && reloj > 0.25f)
        {
            StartCoroutine(Lanzar());
        }
    }

    private static Vector2 RatonEnImagen()
    {
        Vector3 m = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        return new Vector2(m.x + 240f, 135f - m.y);
    }

    // El corcho vuela en arco hasta la mira.
    private IEnumerator Lanzar()
    {
        estado = Estado.Lanzando;
        Sonido.Efecto("Salto", 0.6f, 0.8f);
        Vector2 desde = PuntaCana, hasta = mira;
        for (float t = 0f; t < 0.45f; t += Time.deltaTime)
        {
            float k = t / 0.45f;
            corcho = Vector2.Lerp(desde, hasta, k) + new Vector2(0f, -30f * Mathf.Sin(k * Mathf.PI));
            yield return null;
        }
        corcho = hasta;
        Salpicar();
        Sonido.Efecto("Pala", 0.5f, 0.7f);

        // ¿Ha caído encima de una burbuja?
        for (int i = burbujas.Count - 1; i >= 0; i--)
        {
            if (Vector2.Distance(burbujas[i].pos, corcho) < 14f)
            {
                CogerPowerUp(burbujas[i].tipo);
                Destroy(burbujas[i].dibujo.gameObject);
                burbujas.RemoveAt(i);
            }
        }
        estado = Estado.Esperando;
        reloj = 0f;
        picando = null;
    }

    private void Salpicar()
    {
        ondaReloj = 0f;
    }

    // 2. Esperar a que se acerque un pez y mordisquee.
    private void Esperar(bool pulsa)
    {
        // Recoger antes de tiempo: el pez que venía se asusta.
        if (pulsa && reloj > 0.3f)
        {
            Recoger(true);
            return;
        }
        if (picando == null)
        {
            // Cada medio segundo, el pez libre más cercano puede venir.
            if (reloj > 0.8f && Random.value < Time.deltaTime * 1.5f)
            {
                Pez mejor = null;
                float dist = 120f;
                foreach (Pez p in peces)
                {
                    float d = Vector2.Distance(p.pos, corcho);
                    if (!p.huye && d < dist) { mejor = p; dist = d; }
                }
                if (mejor != null)
                {
                    picando = mejor;
                    picando.interesado = true;
                    // Con el cebo dorado, el pez que viene es de los buenos.
                    if (cebo > 0)
                    {
                        picando.color = Mathf.Max(picando.color, Random.Range(2, 6));
                    }
                    mordiscos = Random.Range(1, 4);
                    reloj = 0f;
                }
            }
            return;
        }
        // Mordisquea: el corcho se mueve un poco cada rato.
        if (Vector2.Distance(picando.pos, corcho + new Vector2(10f, 2f)) < 3f && reloj > 0.7f)
        {
            reloj = 0f;
            if (mordiscos > 0)
            {
                mordiscos--;
                Salpicar();
                Sonido.Efecto("Clic", 0.4f, 0.8f);
            }
            else
            {
                // ¡Pica!
                estado = Estado.Pica;
                Salpicar();
                Sonido.Efecto("Chispazo", 0.6f, 1.3f);
            }
        }
    }

    // 2b. Ha picado: hay que pulsar enseguida.
    private float VentanaPicada => Mathf.Max(0.45f, 0.9f - 0.015f * Pescados);

    private void Picar(bool pulsa)
    {
        if (pulsa)
        {
            EmpezarPelea();
            return;
        }
        if (reloj > VentanaPicada)
        {
            // Demasiado tarde: se va (pero no pierdes anzuelo).
            Asustar(picando);
            picando = null;
            estado = Estado.Esperando;
            reloj = 0f;
        }
    }

    private void Asustar(Pez p)
    {
        if (p == null) return;
        p.interesado = false;
        p.huye = true;
        Vector2 fuera = (p.pos - corcho).normalized;
        if (fuera == Vector2.zero) fuera = Vector2.right;
        p.destino = p.pos + fuera * 90f;
    }

    // Vuelve el corcho a la caña.
    private void Recoger(bool asustar)
    {
        if (asustar) Asustar(picando);
        picando = null;
        estado = Estado.Apuntar;
        reloj = 0f;
    }

    // ------------------------------------------------------------ 3. la pelea

    private void EmpezarPelea()
    {
        estado = Estado.Pelea;
        reloj = 0f;
        int c = picando.color;
        int n = Pescados;
        // Cuanto mejor el color y cuantos más llevas, más difícil.
        tamZona = Mathf.Max(10f, 30f - 2f * c - 0.6f * n);
        rapidezPez = 40f + 22f * c + 4f * n;
        cambioPez = Mathf.Max(0.2f, 1f - 0.1f * c - 0.025f * n);
        perdida = 0.18f + 0.03f * c + 0.008f * n;
        zonaY = AltoBarra - tamZona;
        zonaVel = 0f;
        pezY = AltoBarra / 2f;
        pezDestino = pezY;
        pezReloj = 0f;
        progreso = 0.3f;
        hayCofre = Random.value < 0.1f;
        cofreCogido = false;
        cofreSale = Random.Range(1f, 3f);
        cofreProgreso = 0f;
        cofreY = Random.Range(10f, AltoBarra - 10f);
        marcaPez.sprite = Dibujo("Pez_" + NombreColor[c]);
        Sonido.Efecto("Golpe", 0.5f, 1.4f);
        MostrarBarra(true);
    }

    private float TamZonaAhora => tamZona + (carrete > 0f ? 12f : 0f);

    private void Pelear(float dt, bool mantiene)
    {
        float z = TamZonaAhora;
        // La zona: sube mientras mantienes, cae si sueltas (y rebota un poco abajo).
        zonaVel += (mantiene ? -420f : 340f) * dt;
        zonaY += zonaVel * dt;
        if (zonaY > AltoBarra - z)
        {
            zonaY = AltoBarra - z;
            zonaVel = -zonaVel * 0.3f;
        }
        if (zonaY < 0f)
        {
            zonaY = 0f;
            zonaVel = 0f;
        }

        // El pez: cambia de sitio cada poco, cada vez más rápido.
        pezReloj -= dt;
        if (pezReloj <= 0f)
        {
            pezReloj = cambioPez * Random.Range(0.6f, 1.4f);
            pezDestino = Random.Range(4f, AltoBarra - 4f);
        }
        pezY = Mathf.MoveTowards(pezY, pezDestino, rapidezPez * dt);

        bool dentro = pezY >= zonaY && pezY <= zonaY + z;
        progreso += (dentro ? 0.3f : -perdida) * dt;
        if (red) progreso = Mathf.Max(progreso, 0.02f);   // Con la red no se escapa.

        // El cofre.
        if (hayCofre && !cofreCogido && reloj > cofreSale)
        {
            bool encima = cofreY >= zonaY && cofreY <= zonaY + z;
            cofreProgreso = Mathf.Clamp01(cofreProgreso + (encima ? dt / 2f : -dt / 4f));
            if (cofreProgreso >= 1f)
            {
                cofreCogido = true;
                AbrirCofre();
            }
        }

        if (progreso >= 1f)
        {
            StartCoroutine(Pescado());
        }
        else if (progreso <= 0f)
        {
            Escapado();
        }
    }

    private void MostrarBarra(bool ver)
    {
        foreach (SpriteRenderer r in new[] { barraBorde, barraFondo, zona, marcaPez, progresoBorde, progresoBarra })
        {
            r.enabled = ver;
        }
        dibujoCofre.enabled = cofreBorde.enabled = cofreBarra.enabled = false;
    }

    private IEnumerator Pescado()
    {
        estado = Estado.Cobrando;
        MostrarBarra(false);
        int c = picando.color;
        Pez p = picando;
        picando = null;
        QuitarPez(p);
        if (red) red = false;
        if (cebo > 0) cebo--;

        // El pez sale del agua y vuela hasta ti.
        SpriteRenderer volando = Nuevo("Pez_" + NombreColor[c], 9);
        Vector2 desde = corcho;
        for (float t = 0f; t < 0.5f; t += Time.deltaTime)
        {
            float k = t / 0.5f;
            Poner(volando, Vector2.Lerp(desde, PosCubo + new Vector2(0f, -10f), k) + new Vector2(0f, -26f * Mathf.Sin(k * Mathf.PI)));
            yield return null;
        }
        Destroy(volando.gameObject);

        Pescados++;
        int puntos = Mathf.RoundToInt(PuntosColor[c] * (1f + 0.1f * (Pescados - 1)));
        int monedas = MonedasColor[c] + (Pescados - 1) / 5;
        for (int i = 0; i < monedas; i++)
        {
            Progreso.SumarMoneda();   // Se guardan para siempre (con lo que dé la dificultad).
        }
        reino.Trocitos(Reino.Img(PosCubo.x, PosCubo.y - 12f), c == 5 ? Oro : Color.white, c == 5 ? 14 : 6);
        Sonido.Efecto(c >= 4 ? "Legendaria" : "PowerUp");
        Sonido.Efecto("Moneda");
        StartCoroutine(reino.TextoFlotante("+" + puntos + "  +" + monedas + "g", Reino.Img(PosCubo.x, PosCubo.y - 24f)));
        Minijuegos.Sumar(puntos);
        NuevoPez();
        yield return new WaitForSeconds(0.6f);
        Recoger(false);
    }

    private void Escapado()
    {
        MostrarBarra(false);
        Asustar(picando);
        picando = null;
        Anzuelos--;
        Sonido.Efecto(Anzuelos > 0 ? "Golpe" : "PerderVida");
        StartCoroutine(reino.TextoFlotante(Idioma.T("¡Se escapó!"), Reino.Img(PosCubo.x, PosCubo.y - 24f)));
        Marcador();
        if (Anzuelos <= 0)
        {
            estado = Estado.Fin;
            Vidas.Perder();   // En minijuegos: récord y vuelta a la lista.
            return;
        }
        Recoger(false);
    }

    // ------------------------------------------------------------ cofre y power-ups

    // Lo que trae el cofre: monedas, un anzuelo o un power-up.
    private void AbrirCofre()
    {
        Sonido.Efecto("Gacha");
        Vector2 sobre = Reino.Img(PosCubo.x, PosCubo.y - 36f);
        float r = Random.value;
        if (r < 0.5f || (r < 0.75f && Anzuelos >= AnzuelosMaximos))
        {
            int n = 8 + Pescados;
            for (int i = 0; i < n; i++) Progreso.SumarMoneda();
            StartCoroutine(reino.TextoFlotante("+" + n + "g", sobre));
        }
        else if (r < 0.75f)
        {
            Anzuelos++;
            StartCoroutine(reino.TextoFlotante(Idioma.T("+1 anzuelo"), sobre));
        }
        else
        {
            string[] tipos = { "Cebo", "Carrete", "Red" };
            CogerPowerUp(tipos[Random.Range(0, tipos.Length)]);
        }
        reino.Trocitos(Reino.Img(PosBarra.x + 7f, PosBarra.y + cofreY), Oro, 10);
        Marcador();
    }

    private void CogerPowerUp(string tipo)
    {
        string nombre = "";
        switch (tipo)
        {
            case "Cebo": cebo = 3; nombre = "Cebo dorado"; break;
            case "Carrete": carrete = 20f; nombre = "Carrete"; break;
            case "Red": red = true; nombre = "Red"; break;
        }
        Sonido.Efecto("PowerUp");
        StartCoroutine(reino.TextoFlotante(Idioma.T(nombre), Reino.Img(PosCubo.x, PosCubo.y - 48f)));
    }

    // Burbujas que aparecen de vez en cuando en el agua y se van solas.
    private void Burbujas(float dt)
    {
        siguienteBurbuja -= dt;
        if (siguienteBurbuja <= 0f && burbujas.Count == 0)
        {
            siguienteBurbuja = Random.Range(20f, 35f);
            string[] tipos = { "Cebo", "Carrete", "Red" };
            Burbuja b = new Burbuja { tipo = tipos[Random.Range(0, tipos.Length)], pos = PuntoDelAgua(), vida = 18f };
            b.dibujo = Nuevo("Burbuja_" + b.tipo, 3);
            burbujas.Add(b);
        }
        for (int i = burbujas.Count - 1; i >= 0; i--)
        {
            Burbuja b = burbujas[i];
            b.vida -= dt;
            Poner(b.dibujo, b.pos + new Vector2(0f, Mathf.Round(Mathf.Sin(Time.time * 2f + b.pos.x) * 1.5f)));
            b.dibujo.enabled = b.vida > 3f || (int)(b.vida * 8f) % 2 == 0;
            if (b.vida <= 0f)
            {
                Destroy(b.dibujo.gameObject);
                burbujas.RemoveAt(i);
            }
        }
    }

    // ------------------------------------------------------------ dibujar

    private void Dibujar()
    {
        bool fuera = estado == Estado.Lanzando || estado == Estado.Esperando || estado == Estado.Pica || estado == Estado.Pelea;

        // La mira, solo al apuntar (parpadea suave).
        dibujoMira.enabled = estado == Estado.Apuntar;
        if (dibujoMira.enabled) Poner(dibujoMira, mira);

        // La caña brilla con el carrete; la red se ve mientras la tengas.
        cana.sprite = Dibujo(carrete > 0f ? "Cana_Brillo" : "Cana");
        dibujoRed.enabled = red;

        // El corcho: dorado con el cebo; se hunde al mordisquear y al picar.
        dibujoCorcho.enabled = fuera;
        dibujoCorcho.sprite = Dibujo(cebo > 0 ? "Corcho_Oro" : "Corcho");
        float hundido = 0f;
        if (estado == Estado.Pica || estado == Estado.Pelea) hundido = 3f;
        else if (ondaReloj >= 0f && ondaReloj < 0.15f) hundido = 1f;
        if (fuera) Poner(dibujoCorcho, corcho + new Vector2(0f, -1f + hundido));

        // La onda al caer o al mordisquear.
        if (ondaReloj >= 0f) ondaReloj += Time.deltaTime;
        onda.enabled = fuera && ondaReloj >= 0f && ondaReloj < 0.5f && estado != Estado.Lanzando;
        if (onda.enabled) Poner(onda, corcho + new Vector2(0f, 2f));

        exclamacion.enabled = estado == Estado.Pica;

        // El sedal: puntitos desde la punta de la caña hasta el corcho.
        int usados = 0;
        if (fuera)
        {
            Vector2 a = PuntaCana, b = corcho + new Vector2(0f, -4f + hundido);
            int pasos = Mathf.Min(sedal.Count, Mathf.CeilToInt(Vector2.Distance(a, b) / 2f));
            for (int i = 0; i < pasos; i++)
            {
                Vector2 p = Vector2.Lerp(a, b, (i + 0.5f) / pasos);
                Piezas.Rectangulo(sedal[i], Reino.Img(Mathf.Round(p.x) + 0.5f, Mathf.Round(p.y) + 0.5f), Vector2.one);
                sedal[i].enabled = true;
            }
            usados = pasos;
        }
        for (int i = usados; i < sedal.Count; i++)
        {
            sedal[i].enabled = false;
        }

        // La barra de la pelea.
        if (estado == Estado.Pelea)
        {
            float z = TamZonaAhora;
            Rect(zona, PosBarra + new Vector2(1f, 1f + Mathf.Round(zonaY)), new Vector2(12f, Mathf.Round(z)));
            Poner(marcaPez, PosBarra + new Vector2(7f, 1f + Mathf.Round(pezY)));
            float alto = Mathf.Round(AltoBarra * Mathf.Clamp01(progreso));
            progresoBarra.enabled = alto > 0f;
            Rect(progresoBarra, PosBarra + new Vector2(18f, 1f + AltoBarra - alto), new Vector2(3f, Mathf.Max(1f, alto)));
            bool cofreVisible = hayCofre && !cofreCogido && reloj > cofreSale;
            dibujoCofre.enabled = cofreBorde.enabled = cofreVisible;
            cofreBarra.enabled = cofreVisible && cofreProgreso > 0f;
            if (cofreVisible)
            {
                Poner(dibujoCofre, PosBarra + new Vector2(7f, 1f + Mathf.Round(cofreY)));
                Rect(cofreBarra, PosBarra + new Vector2(2f, AltoBarra + 5f), new Vector2(Mathf.Max(1f, Mathf.Round(10f * cofreProgreso)), 1f));
            }
        }
    }
}

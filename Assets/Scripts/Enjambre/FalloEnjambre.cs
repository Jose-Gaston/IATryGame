using System.Collections;          // IEnumerator, para las corrutinas
using System.Collections.Generic;  // List
using UnityEngine;                 // Lo básico de Unity

// El fallo de la segunda oleada: el virus se mete en los bichos.
//   - Las filas se mecen de lado a lado, cada una al revés que la de al lado.
//   - Cada cuarto de segundo, algunos bichos saltan de sitio (dejando una
//     copia verde oscura), se estiran o se vuelven verdes un momento.
//   - Se abren agujeros en el fondo con código del virus dentro.
//   - De vez en cuando un bicho lanza una pelota de Rebote que rebota en
//     los lados de la pantalla.

public class FalloEnjambre : MonoBehaviour
{
    [SerializeField] private Enjambre enjambre;
    [SerializeField] private Sprite cuadrado;

    [Header("Filas que se mecen")]
    [Tooltip("Píxeles que se mueve cada fila a cada lado.")]
    [SerializeField] private float desliz = 10f;
    [SerializeField] private float velocidadOla = 1.6f;

    [Header("Bichos rotos")]
    [Tooltip("Segundos entre cada cambio del fallo.")]
    [SerializeField] private float ritmo = 0.25f;
    [Range(0f, 1f)] [SerializeField] private float probabilidadSalto = 0.12f;
    [Range(0f, 1f)] [SerializeField] private float probabilidadEstirar = 0.08f;
    [Range(0f, 1f)] [SerializeField] private float probabilidadVerde = 0.06f;
    [Tooltip("Píxeles que salta un bicho cuando falla.")]
    [SerializeField] private float salto = 6f;

    [Header("Pelotas")]
    [Tooltip("Segundos entre pelota y pelota (mínimo y máximo).")]
    [SerializeField] private Vector2 esperaPelota = new Vector2(2.5f, 4.5f);

    [Header("Agujeros")]
    [SerializeField] private int agujeros = 3;
    [Tooltip("Segundos entre que se abre un agujero y el siguiente.")]
    [SerializeField] private float esperaAgujero = 3f;
    [SerializeField] private Vector2 tamAgujero = new Vector2(32f, 10f);

    private static readonly Color Verde = new Color32(72, 181, 111, 255);
    private static readonly Color VerdeOscuro = new Color32(31, 107, 63, 255);
    private static readonly Color Terminal = new Color32(7, 20, 13, 255);

    // Un agujero: su centro y las rayitas de código que tiene dentro.
    private class Agujero
    {
        public Vector2 centro;
        public List<SpriteRenderer> codigo = new List<SpriteRenderer>();
    }

    private bool activo;
    private readonly List<Agujero> abiertos = new List<Agujero>();
    private readonly List<GameObject> piezas = new List<GameObject>();   // Todo lo que hay que borrar al apagar.

    // Cuánto se desplaza de lado la fila "fila" ahora mismo.
    // El seno (Sin) va de -1 a 1 y vuelve, como una ola.
    public float Ola(int fila)
    {
        if (!activo)
        {
            return 0f;
        }
        float lado = fila % 2 == 0 ? 1f : -1f;
        return Mathf.Sin(Time.time * velocidadOla) * desliz * lado;
    }

    public void Encender()
    {
        // En el modo minijuegos (infinito) no hay bug: solo el juego.
        if (Minijuegos.Activo)
        {
            return;
        }
        activo = true;
        StartCoroutine(Tics());
        StartCoroutine(Pelotas());
        StartCoroutine(AbrirAgujeros());
    }

    public void Apagar()
    {
        activo = false;
        StopAllCoroutines();

        foreach (Enemigo e in enjambre.Enemigos)
        {
            e.Normal();
        }
        foreach (GameObject p in piezas)
        {
            Destroy(p);
        }
        piezas.Clear();
        abiertos.Clear();
    }

    private IEnumerator Tics()
    {
        while (true)
        {
            foreach (Enemigo e in enjambre.Enemigos)
            {
                // Primero lo dejamos normal; luego, con suerte, se rompe otra vez.
                e.Normal();
                if (!e.EnSitio)
                {
                    continue;   // "continue" salta al siguiente bicho.
                }

                // Una sola tirada de dado para elegir qué le pasa.
                float dado = Random.value;
                if (dado < probabilidadSalto)
                {
                    Fantasma(e);
                    e.Salto = new Vector2(Random.value < 0.5f ? -salto : salto, 0f);
                }
                else if (dado < probabilidadSalto + probabilidadEstirar)
                {
                    // Ancho y bajito, o estrecho y alto.
                    e.transform.localScale = Random.value < 0.5f
                        ? new Vector3(1.4f, 0.7f, 1f)
                        : new Vector3(0.7f, 1.4f, 1f);
                }
                else if (dado < probabilidadSalto + probabilidadEstirar + probabilidadVerde)
                {
                    e.Dibujo.color = Verde;
                }
            }

            // El código de los agujeros cambia a cada tic.
            foreach (Agujero a in abiertos)
            {
                Escribir(a);
            }

            yield return new WaitForSeconds(ritmo);
        }
    }

    // Deja una copia verde oscura donde estaba el bicho, que se borra enseguida.
    private void Fantasma(Enemigo e)
    {
        SpriteRenderer copia = Piezas.Crear(e.Dibujo.sprite, VerdeOscuro, 1, transform, "Fantasma");
        copia.transform.position = e.transform.position;
        // Destroy con un número espera esos segundos antes de borrar.
        Destroy(copia.gameObject, 0.3f);
    }

    private IEnumerator Pelotas()
    {
        while (true)
        {
            yield return new WaitForSeconds(Random.Range(esperaPelota.x, esperaPelota.y));

            // Elegimos un bicho al azar de los que ya están en su sitio.
            List<Enemigo> listos = new List<Enemigo>();
            foreach (Enemigo e in enjambre.Enemigos)
            {
                if (e.EnSitio)
                {
                    listos.Add(e);
                }
            }
            if (listos.Count > 0)
            {
                Enemigo quien = listos[Random.Range(0, listos.Count)];
                enjambre.LanzarPelota(quien.Posicion);
            }
        }
    }

    private IEnumerator AbrirAgujeros()
    {
        for (int k = 0; k < agujeros; k++)
        {
            // Un sitio al azar en la parte de arriba, que no pise otro agujero.
            Vector2 centro = Vector2.zero;
            for (int intento = 0; intento < 20; intento++)
            {
                centro = new Vector2(Mathf.Round(Random.Range(-200f, 200f)), Mathf.Round(Random.Range(-30f, 110f)));
                bool libre = true;
                foreach (Agujero otro in abiertos)
                {
                    if (Piezas.Choca(centro, tamAgujero * 2f, otro.centro, tamAgujero * 2f))
                    {
                        libre = false;
                    }
                }
                if (libre)
                {
                    break;
                }
            }

            // El marco verde oscuro y el fondo de terminal, detrás de los bichos.
            Agujero a = new Agujero { centro = centro };
            SpriteRenderer marco = Piezas.Crear(cuadrado, VerdeOscuro, -6, transform, "Agujero");
            Piezas.Rectangulo(marco, centro, tamAgujero + new Vector2(2f, 2f));
            SpriteRenderer fondo = Piezas.Crear(cuadrado, Terminal, -5, transform, "Agujero");
            Piezas.Rectangulo(fondo, centro, tamAgujero);
            piezas.Add(marco.gameObject);
            piezas.Add(fondo.gameObject);

            // Cuatro rayitas de código: dos en cada línea.
            for (int i = 0; i < 4; i++)
            {
                SpriteRenderer raya = Piezas.Crear(cuadrado, Verde, -4, transform, "Codigo");
                a.codigo.Add(raya);
                piezas.Add(raya.gameObject);
            }
            Escribir(a);
            abiertos.Add(a);

            yield return new WaitForSeconds(esperaAgujero);
        }
    }

    // Cambia las rayitas de código de un agujero: dos líneas, cada una con
    // dos "palabras" de largo al azar.
    private void Escribir(Agujero a)
    {
        float izquierda = a.centro.x - tamAgujero.x / 2f + 2f;
        for (int linea = 0; linea < 2; linea++)
        {
            float x = izquierda;
            float y = a.centro.y + (linea == 0 ? 2.5f : -1.5f);
            for (int palabra = 0; palabra < 2; palabra++)
            {
                float largo = Random.Range(2, 10);
                SpriteRenderer raya = a.codigo[linea * 2 + palabra];
                Piezas.Rectangulo(raya, new Vector2(x + largo / 2f, y), new Vector2(largo, 1f));
                x += largo + 2f;
            }
        }
    }
}

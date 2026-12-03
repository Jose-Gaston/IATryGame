using System.Collections;   // IEnumerator, para las corrutinas
using UnityEngine;          // Lo básico de Unity

// Lleva el partido de Rebote: cuenta los puntos y hace los saques.
// Cada punto que marcas tú hace que la pelota vaya un poco más rápida.

public class Partido : MonoBehaviour
{
    [SerializeField] private Pelota pelota;

    [Header("Velocidad")]
    [Tooltip("Píxeles por segundo de la pelota al empezar.")]
    [SerializeField] private float velocidadInicial = 180f;


    [Header("Saque")]
    [Tooltip("Segundos de espera antes de cada saque.")]
    [SerializeField] private float esperaSaque = 1f;

    [Header("Marcador")]
    [SerializeField] private Marcador marcadorJugador;
    [SerializeField] private Marcador marcadorRival;

    [Header("Bug")]
    [SerializeField] private FalloRebote fallo;

    [Header("Final")]
    [Tooltip("Puntos que hay que marcar para ganar.")]
    [SerializeField] private int puntosParaGanar = 5;
    [Tooltip("Puntos que te tiene que hacer el rival para quitarte una vida.")]
    [SerializeField] private int puntosParaPerder = 10;
    [SerializeField] private RoturaRival rotura;

    // Los puntos también se ven aquí, en el Inspector, mientras juegas.
    [SerializeField] private int puntosJugador;
    [SerializeField] private int puntosRival;

    // Si Start devuelve IEnumerator, Unity lo ejecuta como una corrutina.
    private IEnumerator Start()
    {
        // En el reto del jefe final basta con un punto.
        if (Reto.En(1))
        {
            puntosParaGanar = 1;
        }

        // En el modo minijuegos no se gana nunca: se juega hasta fallar.
        if (Minijuegos.Activo)
        {
            puntosParaGanar = int.MaxValue;
        }

        pelota.Colocar();

        // Esperamos a que termine de dibujarse el campo: la pelota es lo último
        // que aparece. "while" repite mientras se cumpla la condición.
        while (!pelota.gameObject.activeInHierarchy)
        {
            yield return null;
        }

        // El primer saque va hacia el rival, para que te dé tiempo a situarte.
        yield return Sacar(1f);
    }

    // La llama la pelota cuando se le escapa al rival.
    public void PuntoJugador()
    {
        puntosJugador++;
        ActualizarMarcador();

        // En el reto, al ganar vuelves a la pelea final (sin romper al rival).
        if (Reto.En(1) && puntosJugador >= puntosParaGanar)
        {
            pelota.gameObject.SetActive(false);
            Reto.Ganar();
            return;
        }

        // ¿Has ganado? Entonces no hay más saques: el rival se rompe.
        // "return" sale de la función, así que lo de abajo ya no se hace.
        if (puntosJugador >= puntosParaGanar && rotura != null)
        {
            rotura.Empezar();
            return;
        }

        // Después de marcar tú, saca hacia el rival.
        StartCoroutine(Sacar(1f));
    }

    // La llama la pelota cuando se te escapa a ti.
    public void PuntoRival()
    {
        puntosRival++;

        // Si el rival te hace 10 puntos, pierdes una vida y el marcador
        // vuelve a 0. En el reto del jefe cada punto cuenta como un golpe.
        if (puntosRival >= puntosParaPerder || Reto.En(1) || Minijuegos.Activo
            || Vidas.Modo == Dificultad.Infierno)
        {
            Vidas.Perder();
            puntosJugador = 0;
            puntosRival = 0;
        }

        ActualizarMarcador();

        // Si te marcan, la pelota viene hacia ti.
        StartCoroutine(Sacar(-1f));
    }

    // Pone los puntos de cada uno en su marcador.
    private void ActualizarMarcador()
    {
        // Comprobamos que existan: así el partido funciona aunque falte alguno.
        if (marcadorJugador != null)
        {
            marcadorJugador.Mostrar(puntosJugador);
        }

        if (marcadorRival != null)
        {
            marcadorRival.Mostrar(puntosRival);
        }

        // A partir del punto 2, el juego empieza a romperse.
        if (fallo != null)
        {
            fallo.CambiarNivel(puntosJugador, puntosRival);
        }
    }

    // Coloca la pelota en el centro, espera un poco y la lanza.
    private IEnumerator Sacar(float lado)
    {
        pelota.Colocar();
        yield return new WaitForSeconds(esperaSaque);

        // Cada saque (o sea, después de cada punto, lo marque quien lo marque)
        // vuelve a la velocidad de salida. Lo que acelera es cada toque de
        // pala: eso lo lleva la propia pelota.
        pelota.Sacar(lado, velocidadInicial);
    }
}

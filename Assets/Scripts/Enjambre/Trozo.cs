using UnityEngine;  // Lo básico de Unity

// Un trozo que sale volando y desaparece: las chispas de una explosión
// o las mitades del rinoceronte al partirse. Se mueve solo y se borra solo.

public class Trozo : MonoBehaviour
{
    private Vector2 posicion;   // Dónde está, con decimales.
    private Vector2 velocidad;  // Píxeles por segundo en x y en y.
    private Vector2 tam;        // Lo que mide, para colocarlo en píxeles enteros.
    private float vida;         // Segundos que le quedan. 0 = hasta salir de la pantalla.
    private float gravedad;     // Cuánto cae: se resta a la velocidad en y cada segundo.
    private bool conTiempo;

    // Lo llama quien lo crea, justo después de crearlo.
    public void Lanzar(Vector2 desde, Vector2 velocidadInicial, Vector2 tamano, float segundos, float caida)
    {
        posicion = desde;
        velocidad = velocidadInicial;
        tam = tamano;
        vida = segundos;
        conTiempo = segundos > 0f;
        gravedad = caida;
        transform.position = Piezas.Ajustar(posicion, tam);
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        velocidad.y += gravedad * dt;
        posicion += velocidad * dt;
        transform.position = Piezas.Ajustar(posicion, tam);

        // Se borra cuando se le acaba el tiempo o cuando cae fuera de la pantalla.
        vida -= dt;
        if ((conTiempo && vida <= 0f) || posicion.y < -200f)
        {
            Destroy(gameObject);
        }
    }
}

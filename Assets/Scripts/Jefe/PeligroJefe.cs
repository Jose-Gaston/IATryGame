using UnityEngine;  // Lo básico de Unity

// Las cosas que suelta el caballo y que te hacen daño si te tocan:
//   - Bala: un trozo de código verde que vuela recto hacia donde estabas.
//   - Perrillo: un perrito de madera que corre por el suelo y te salta
//     encima de vez en cuando. Se rompe pisándolo o de un espadazo.
//   - Barril: rueda por el suelo hacia la pared y a veces bota. Se rompe
//     de un espadazo.
// Las tres se mueven solas; Jefe las lleva en una lista para borrarlas
// todas de golpe cuando termina una fase.

public class PeligroJefe : MonoBehaviour
{
    public enum Tipo { Bala, Perrillo, Barril }

    private Jefe jefe;
    private Tipo tipo;
    private SpriteRenderer dibujo;
    private Sprite[] fotogramas;
    private Vector2 posicion;
    private Vector2 vel;
    private Vector2 tam;
    private float reloj;
    private float espera;        // El perrillo: segundos hasta su próximo salto.
    private bool enSuelo;
    private int ultimoGolpe;

    public Tipo Que => tipo;
    public Vector2 Posicion => posicion;
    public Vector2 Tam => tam;

    public void Preparar(Jefe j, Tipo t, Sprite[] dibujos, Color color, Vector2 desde, Vector2 velocidad, Vector2 tamano)
    {
        jefe = j;
        tipo = t;
        fotogramas = dibujos;
        posicion = desde;
        vel = velocidad;
        tam = tamano;
        espera = Random.Range(0.8f, 1.6f);
        dibujo = gameObject.AddComponent<SpriteRenderer>();
        dibujo.sprite = dibujos[0];
        dibujo.color = color;
        dibujo.sortingOrder = 15;
        // La bala es el cuadrado blanco de 4 x 4: la estiramos a su tamaño.
        if (t == Tipo.Bala)
        {
            transform.localScale = new Vector3(tam.x / 4f, tam.y / 4f, 1f);
        }
        Dibujar();
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        reloj += dt;

        if (tipo == Tipo.Bala)
        {
            posicion += vel * dt;
            // Fuera de la pantalla: se acabó.
            if (Mathf.Abs(posicion.x) > 260f || Mathf.Abs(posicion.y) > 150f)
            {
                jefe.Quitar(this, false);
                return;
            }
        }
        else
        {
            Andar(dt);
        }

        // ¿Te toca? El perrillo y las balas, si les caes encima, se rompen
        // y tú rebotas.
        MonitorJefe j = jefe.Jugador;
        if (Piezas.Choca(posicion, tam, j.Posicion, j.Tam))
        {
            bool encima = j.CayendoSobre && j.Posicion.y - j.Tam.y / 2f > posicion.y;
            if ((tipo == Tipo.Perrillo || tipo == Tipo.Bala) && encima)
            {
                j.Rebotar();
                jefe.Quitar(this, true);
                return;
            }
            if (j.Golpe(posicion.x) && tipo == Tipo.Bala)
            {
                jefe.Quitar(this, true);
                return;
            }
        }
        Dibujar();
    }

    // Perrillo y barril: caen, ruedan por el suelo y rebotan en la pared.
    private void Andar(float dt)
    {
        vel.y -= 700f * dt;
        posicion += vel * dt;
        float pie = posicion.y - tam.y / 2f;
        enSuelo = false;
        if (pie <= Jefe.SueloY)
        {
            posicion.y = Jefe.SueloY + tam.y / 2f;
            vel.y = 0f;
            enSuelo = true;
        }

        if (tipo == Tipo.Barril)
        {
            // Rueda hacia la izquierda. Al llegar a la pared se rompe.
            if (enSuelo)
            {
                vel.x = -95f;
                // De vez en cuando bota, para que no siempre baste un salto bajito.
                espera -= dt;
                if (espera <= 0f)
                {
                    espera = Random.Range(1.2f, 2.4f);
                    if (Random.value < 0.4f) vel.y = 170f;
                }
            }
            if (posicion.x < Jefe.ParedX + tam.x / 2f)
            {
                jefe.Quitar(this, true);
            }
            return;
        }

        // El perrillo corre hacia ti y, cuando toca, te salta encima.
        if (enSuelo)
        {
            float haciaTi = Mathf.Sign(jefe.Jugador.Posicion.x - posicion.x);
            vel.x = Mathf.MoveTowards(vel.x, haciaTi * 75f, 300f * dt);
            espera -= dt;
            if (espera <= 0f)
            {
                espera = Random.Range(1.2f, 2.2f);
                vel.y = 230f;
                vel.x = haciaTi * 110f;
            }
        }
        // Las paredes: rebota.
        if (posicion.x < Jefe.ParedX + tam.x / 2f)
        {
            posicion.x = Jefe.ParedX + tam.x / 2f;
            vel.x = Mathf.Abs(vel.x);
        }
        if (posicion.x > Jefe.TopeDerecho + 10f)
        {
            posicion.x = Jefe.TopeDerecho + 10f;
            vel.x = -Mathf.Abs(vel.x);
        }
    }

    // Un espadazo: el perrillo, el barril y las balas se rompen de un golpe.
    public bool Tocado(Vector2 centro, Vector2 tamGolpe, int golpe)
    {
        if (golpe == ultimoGolpe || !Piezas.Choca(centro, tamGolpe, posicion, tam))
        {
            return false;
        }
        ultimoGolpe = golpe;
        jefe.Quitar(this, true);
        return true;
    }

    private void Dibujar()
    {
        if (fotogramas.Length > 1)
        {
            // El barril gira más rápido cuanto más corre; el perrillo menea la cola.
            dibujo.sprite = fotogramas[(int)(reloj * 8f) % fotogramas.Length];
        }
        if (tipo == Tipo.Perrillo)
        {
            dibujo.flipX = vel.x < 0f;   // El dibujo mira a la derecha: si va a la izquierda, se le da la vuelta.
        }
        Vector2 tamDibujo = tipo == Tipo.Bala ? tam : (Vector2)dibujo.sprite.rect.size;
        transform.position = Piezas.Ajustar(posicion, tamDibujo);
    }
}

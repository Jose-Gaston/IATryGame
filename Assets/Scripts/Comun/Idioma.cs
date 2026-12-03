using System.Collections.Generic;      // Dictionary, List
using System.Text;                     // StringBuilder
using UnityEngine;                     // Lo básico de Unity
using UnityEngine.SceneManagement;     // Para saber qué escena se carga
using UnityEngine.UI;                  // Text

// Los idiomas del juego: español, catalán, inglés y sueco.
//
// Todas las traducciones están en una tabla, Resources/Idiomas.csv (se
// rellena en Excel): una fila por texto y una columna por idioma. La clave
// de cada fila es el texto en español, así el código sigue escribiendo los
// textos en español de siempre y basta con pasarlos por Idioma.T():
//
//     Texto(Idioma.T("Volver"), ...)        → "Tornar", "Back", "Tillbaka"...
//     Idioma.F("Te faltan {0} gold.", 30)   → "You need 30 more gold."
//
// Si un texto no está en la tabla (o su casilla está vacía), sale en
// español. Una casilla con "-" quiere decir "en este idioma no se dice nada"
// (la risa del virus en inglés y sueco, por ejemplo).
//
// Para añadir un idioma: una columna nueva en la tabla y su código en Codigos.

public static class Idioma
{
    // El orden de las columnas de idioma en la tabla (después de "id" y "donde").
    public static readonly string[] Codigos = { "es", "ca", "en", "sv" };

    // Cómo se llama cada idioma en su propio idioma (para el menú).
    public static readonly string[] Nombres = { "Español", "Català", "English", "Svenska" };

    private const string Clave = "Idioma";
    private const int PrimeraColumna = 2;   // Las columnas 0 y 1 son "id" y "donde".

    // Texto en español → sus traducciones (una por idioma, en el orden de Codigos).
    private static Dictionary<string, string[]> tabla;

    // Avisa al cambiar de idioma, para volver a dibujar lo que haya en pantalla.
    public static event System.Action Cambio;

    // El idioma elegido (0 = español). Se guarda para la próxima vez.
    public static int Actual
    {
        get { return Mathf.Clamp(PlayerPrefs.GetInt(Clave, 0), 0, Codigos.Length - 1); }
        set
        {
            PlayerPrefs.SetInt(Clave, value);
            PlayerPrefs.Save();
            TraducirEscena();   // Lo que ya está en pantalla, también.
            if (Cambio != null)
            {
                Cambio();
            }
        }
    }

    // Traduce un texto escrito en español al idioma elegido.
    public static string T(string es)
    {
        if (string.IsNullOrEmpty(es) || Actual == 0)
        {
            return es;
        }
        Cargar();
        if (tabla.TryGetValue(Normalizar(es), out string[] fila))
        {
            string t = fila[Actual];
            if (t == "-")
            {
                return "";   // En este idioma esta frase no se dice.
            }
            if (!string.IsNullOrEmpty(t))
            {
                return t;
            }
        }
        return es;
    }

    // Igual, pero con huecos {0}, {1}... para números o nombres. Cada idioma
    // pone el hueco donde le toca ("Te faltan 30 gold" / "You need 30 more gold").
    public static string F(string es, params object[] datos)
    {
        return string.Format(T(es), datos);
    }

    // Un dibujo con texto (las láminas de controles). El de español es el que
    // está puesto en la escena; los demás están en Resources/Controles con el
    // código del idioma al final ("Menu_ControlesPC_en"). Si falta, el de español.
    public static Sprite Dibujo(Sprite espanol)
    {
        if (Actual == 0 || espanol == null)
        {
            return espanol;
        }
        Sprite otro = Resources.Load<Sprite>("Controles/" + espanol.name + "_" + Codigos[Actual]);
        return otro != null ? otro : espanol;
    }

    // Quita los saltos de línea de Windows y los espacios de los bordes, para
    // que el texto de la escena y el de la tabla coincidan.
    private static string Normalizar(string s)
    {
        return s.Replace("\r\n", "\n").Trim();
    }

    // ------------------------------------------------------------------
    // Leer la tabla
    // ------------------------------------------------------------------

    private static void Cargar()
    {
        if (tabla != null)
        {
            return;
        }
        tabla = new Dictionary<string, string[]>();
        TextAsset csv = Resources.Load<TextAsset>("Idiomas");
        if (csv == null)
        {
            return;
        }
        List<List<string>> filas = LeerCsv(csv.text);
        for (int i = 1; i < filas.Count; i++)   // La fila 0 son los títulos.
        {
            List<string> f = filas[i];
            if (f.Count <= PrimeraColumna)
            {
                continue;
            }
            string[] textos = new string[Codigos.Length];
            for (int k = 0; k < Codigos.Length; k++)
            {
                int col = PrimeraColumna + k;
                textos[k] = col < f.Count ? f[col] : "";
            }
            tabla[Normalizar(textos[0])] = textos;
        }
    }

    // Lee un CSV separado por ";". Una casilla entre comillas puede llevar
    // ";", saltos de línea y comillas dobles ("" = una comilla).
    private static List<List<string>> LeerCsv(string texto)
    {
        List<List<string>> filas = new List<List<string>>();
        List<string> fila = new List<string>();
        StringBuilder casilla = new StringBuilder();
        bool entreComillas = false;
        texto = texto.Replace("\r\n", "\n");

        for (int i = 0; i < texto.Length; i++)
        {
            char c = texto[i];
            if (entreComillas)
            {
                if (c == '"' && i + 1 < texto.Length && texto[i + 1] == '"')
                {
                    casilla.Append('"');
                    i++;
                }
                else if (c == '"')
                {
                    entreComillas = false;
                }
                else
                {
                    casilla.Append(c);
                }
            }
            else if (c == '"')
            {
                entreComillas = true;
            }
            else if (c == ';')
            {
                fila.Add(casilla.ToString());
                casilla.Length = 0;
            }
            else if (c == '\n')
            {
                fila.Add(casilla.ToString());
                casilla.Length = 0;
                filas.Add(fila);
                fila = new List<string>();
            }
            else
            {
                casilla.Append(c);
            }
        }
        if (casilla.Length > 0 || fila.Count > 0)
        {
            fila.Add(casilla.ToString());
            filas.Add(fila);
        }
        return filas;
    }

    // ------------------------------------------------------------------
    // Los textos puestos a mano en las escenas
    // ------------------------------------------------------------------

    // El texto en español de cada Text de la escena, para poder volver a
    // traducirlo si cambias de idioma con él en pantalla.
    private static readonly Dictionary<Text, string> originales = new Dictionary<Text, string>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Enganchar()
    {
        SceneManager.sceneLoaded += (escena, modo) =>
        {
            originales.Clear();
            TraducirEscena();
        };
    }

    // Traduce los textos fijos de la escena (botones, títulos...). Los que
    // pone el código ya llegan traducidos.
    private static void TraducirEscena()
    {
        Text[] todos = Object.FindObjectsByType<Text>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (Text t in todos)
        {
            if (!originales.TryGetValue(t, out string es))
            {
                es = t.text;
                originales[t] = es;
            }
            // Solo tocamos los que siguen enseñando el texto de la escena (en
            // cualquier idioma): así no pisamos lo que el código haya escrito
            // después (marcadores, contadores...).
            if (EsVersionDe(es, t.text))
            {
                t.text = T(es);
            }
        }
    }

    // ¿"texto" es el texto en español "es" o alguna de sus traducciones?
    private static bool EsVersionDe(string es, string texto)
    {
        if (texto == es)
        {
            return true;
        }
        Cargar();
        if (tabla.TryGetValue(Normalizar(es), out string[] fila))
        {
            foreach (string t in fila)
            {
                if (t == texto) return true;
            }
        }
        return false;
    }
}

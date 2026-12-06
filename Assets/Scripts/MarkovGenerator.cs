using System;
using System.Collections.Generic;
using System.Linq;
public class MarkovGenerator
{

    //el alfabeto de columnas:
    // 'A' = Suelo plano (altura 2)
    // 'B' = Suelo alto (altura 4)
    // 'C' = Plataforma flotante + mas suelo plano (altura 5)
    // 'D' = Precipicio (vacio)
    // 'E' = Suelo con enemigo
    public static readonly char[] Alfabeto = { 'A', 'B', 'C', 'D', 'E' };

    //lista con todas las columnas observadas en el paso siguiente en el corpus
    private Dictionary<char, List<char>> transiciones;
    private Random rng;

    public MarkovGenerator()
    {
        transiciones = new Dictionary<char, List<char>>();
        rng = new Random();
        EntrenarConEjemplosPorDefecto();
    }

    //fase de aprendizaje desde datos
    //recorre secuencias de niveles diseñados a mano y registra que columna sigue a otra
    public void EntrenarConEjemplosPorDefecto()
    {
        //corpus de entrenamiento: 3 niveles de 30 columnas con patrones jugables de plataformas
        string[] nivelesEjemplo = new string[]
        {
            "AAAABAAAACAAAADAAAEAAAAABAAACA",
            "AAAEAAAABBCBAAADAAAEAAAABCAAAA",
            "AAAAACAAAADAAABBCAAAADAAAEAAAA"
        };

        //inicializa una lista vacia de transiciones para cada simbolo de alfabeto
        transiciones.Clear();
        foreach (char c in Alfabeto)
        {
            transiciones[c] = new List<char>();
        }

        //conteo de pares adyacentes a lo largo de todos los niveles de ejemplo
        foreach (string nivel in nivelesEjemplo)
        {
            for (int i = 0; i < nivel.Length - 1; i++)
            {
                char actual = nivel[i];
                char siguiente = nivel[i + 1];

                //si el simbolo pertenece al alfabeto, registra la transicion
                if (transiciones.ContainsKey(actual))
                {
                    transiciones[actual].Add(siguiente);
                }
            }
        }
    }

    //fase de generacion
    //construye un nuevo arreglo de columnas respetando las celdas bloqueadas por el usuario
    public char[] GenerarNivel(char[] nivelActual, bool[] bloqueadas)
    {
        int ancho = nivelActual.Length;
        //se clona el arreglo para no mutar el orginal directamente hasta terminar
        char[] resultado = (char[])nivelActual.Clone();

        for (int i = 0; i < ancho; i++)
        {
            //si el usuario bloqueo esta columna, markov no la modifica y la conserva intacta
            if (bloqueadas[i]) continue;

            if (i == 0)
            {
                //condicion de borde inicial: la primera columna siempre es 'A'
                //para asegurar un punto de aparicion seguro
                resultado[i] = 'A';
            }
            else
            {
                //propiedad de makov: la probabilidad de la columna 'i' depende
                //unicamente de la columna anterior 'i-1'
                char anterior = resultado[i - 1];
                resultado[i] = MuestrearSiguiente(anterior);
            }
        }

        return resultado;
    }

    //elige aleatoriamente una columna segun la distribucion de frecuencia aprendida
    private char MuestrearSiguiente(char anterior)
    {
        if (transiciones.ContainsKey(anterior) && transiciones[anterior].Count > 0)
        {
            List<char> opciones = transiciones[anterior];
            //las transiciones mas frecuentes en los ejemplos tienen mayor probabilidad de ser elegidas
            return opciones[rng.Next(opciones.Count)];
        }
        return 'A'; //respaldo seguro en caso de estado sin transiciones
    }

}

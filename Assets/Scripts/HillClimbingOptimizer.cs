using System;
using System.Collections.Generic;

public class HillClimbingOptimizer
{
    private MarkovGenerator markov;
    private Random rng;

    //metricas registradas durante la busqueda para analisis cuantitativa
    public List<float> HistorialFitness { get; private set; }
    public int ReiniciosRealizados { get; private set; }

    public HillClimbingOptimizer(MarkovGenerator markovRef)
    {
        markov = markovRef;
        rng = new Random();
        HistorialFitness = new List<float>();
    }

    //ejecuta Random-restart Hill Climbing respetando las columnas bloqueadas
    public char[] Optimizar(char[] nivelInicial, bool[] bloqueadas, float dificultadObjetivo, int maxIteraciones = 300, int limiteEstancamiento = 40)
    {
        HistorialFitness.Clear();
        ReiniciosRealizados = 0;

        //estado candidato actual sobre el que se realizan mutaciones
        char[] actual = (char[])nivelInicial.Clone();
        float fitnessActual = EvaluarFitness(actual, dificultadObjetivo);

        //registro de la mejor solucion historica encontrada a traves de los reinicios
        char[] mejorGlobal = (char[])actual.Clone();
        float mejorFitnessGlobal = fitnessActual;

        int pasosSinMejora = 0;

        //verifica si hay al menos una columna libre para editar
        bool hayLibres = false;
        for (int i = 0; i < bloqueadas.Length; i++)
            if (!bloqueadas[i]) hayLibres = true;

        if (!hayLibres) return mejorGlobal;

        //bucle principal de busqueda local
        for (int iter = 0; iter < maxIteraciones; iter++)
        {
            //clona el estado actual y modifica una columna no bloqueada
            char[] vecino = (char[])actual.Clone();
            int idx = ElegirIndiceLibre(bloqueadas);
            vecino[idx] = ElegirColumnaDistinta(vecino[idx]);

            //evaluacion global del candidato
            float fitnessVecino = EvaluarFitness(vecino, dificultadObjetivo);

            //aceptamos al vecino si mejora o iguala
            if (fitnessVecino >= fitnessActual)
            {
                if (fitnessVecino > fitnessActual) pasosSinMejora = 0;
                else pasosSinMejora++;

                actual = vecino;
                fitnessActual = fitnessVecino;

                //actualiza el optimo global si se supera el record historico
                if (fitnessActual > mejorFitnessGlobal)
                {
                    mejorGlobal = (char[])actual.Clone();
                    mejorFitnessGlobal = fitnessActual;
                }

            }
            else
            {
                //el vecino empeoro el nivel, se descarta el cambio y aumenta el estancamiento
                pasosSinMejora++;
            }

            //se guarda el mejor fitness de esta iteracion para graficar convergencia
            HistorialFitness.Add(mejorFitnessGlobal);

            //Ramdom-Restart
            //si tras limiteEstacamiento pasos ninguna mutacion mejora el nivel, el algoritmo esta atrapado
            //en un optimo local. pide a Markov un nivel nuevo en las celdas libres y se reanuda la escalada
            if (pasosSinMejora >= limiteEstancamiento)
            {
                actual = markov.GenerarNivel(mejorGlobal, bloqueadas);
                fitnessActual = EvaluarFitness(actual, dificultadObjetivo);
                pasosSinMejora = 0;
                ReiniciosRealizados++;
            }
        }
        //retorna la mejor solucion encontrada
        return mejorGlobal;
    }

    // Función de Evaluación Fitness, 100 puntos es el optimo perfecto
    public float EvaluarFitness(char[] nivel, float dificultadObjetivo)
    {
        float puntaje = 100f;
        int precipiciosSeguidos = 0;
        float dificultadCalculada = 0f;

        for (int i = 0; i < nivel.Length; i++)
        {
            char c = nivel[i];

            //calculo de dificultad acumulada segun pesos de diseño en cada elemento
            if (c == 'E') dificultadCalculada += 15f; //enemigo suma +15
            if (c == 'D') dificultadCalculada += 10f; //precipicio suma +10
            if (c == 'B' || c == 'C') dificultadCalculada += 5f; //obstaculos +5

            //Restriccion 1
            //un abismo de 3 o mas columnas (DDD) super el alcance de salto del jugador
            if (c == 'D')
            {
                precipiciosSeguidos++;
                if (precipiciosSeguidos > 2)
                {
                    puntaje -= 35f; //penalizacion grave por nivel injugable
                }
            }
            else
            {
                precipiciosSeguidos = 0;
            }

            //Restriccion 2
            //la primera y ultima columna no pueden ser precipios ni tener enemigos inmediatos
            if ((i == 0 || i == nivel.Length - 1) && (c == 'D' || c == 'E'))
            {
                puntaje -= 25f;
            }

            //Restriccion 3
            //evita colocar un enemigo justo en el borde de aterrizaje tras un precipicio
            if (i > 0 && nivel[i - 1] == 'D' && c == 'E')
            {
                puntaje -= 20f;
            }
        }

        //penalizacion proporcional por alejarse de la dificultad elegida en el slider del usuario
        float diferenciaDificultad = Math.Abs(dificultadObjetivo - dificultadCalculada);
        puntaje -= diferenciaDificultad * 0.5f;

        return puntaje;
    }

    //seleccion al azar el indice de una columna que no este bloqueada por el usuario
    private int ElegirIndiceLibre(bool[] bloqueadas)
    {
        int idx;
        do
        {
            idx = rng.Next(bloqueadas.Length);
        } while (bloqueadas[idx]);
        return idx;
    }

    //devuelve un simbolo del alfabeto distinto al actual para garantizar que la mutacion cambie de estado
    private char ElegirColumnaDistinta(char actual)
    {
        char nueva;
        do
        {
            nueva = MarkovGenerator.Alfabeto[rng.Next(MarkovGenerator.Alfabeto.Length)];
        } while (nueva == actual);
        return nueva;
    }
}

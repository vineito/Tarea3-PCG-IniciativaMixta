using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;
using static UnityEngine.RuleTile.TilingRuleOutput;

//Controlador principal
//separa la representacion 1D, donde opera markov y hill climbing se su renderizado
//espacial en un grilla 2D de  30x10 y gestiona los controles de iniciativa mixra
public class LevelGridController : MonoBehaviour
{
    [Header("Dimensiones del Nivel")]
    public int anchoNivel = 30;
    public int altoNivel = 10;

    [Header("Prefabs Visuales")]
    public GameObject prefabTierra;
    public GameObject prefabPlataforma;
    public GameObject prefabEnemigo;
    public GameObject prefabBloqueo;

    [Header("Parametros de Busqueda")]
    [Range(0f, 200f)]
    public float dificultadObjetivo = 65f;
    public int maxIteracionesHC = 300;
    public int limiteEstancamiento = 40;

    [Header("Referencias UI")]
    public Slider sliderDificultad;
    public TMP_Text textoMetricas;

    //instancia de los dos motores algoritmicos
    private MarkovGenerator markov;
    private HillClimbingOptimizer hillClimbing;

    //estado interno del nivel y mascara de bloqueos
    private char[] nivelActual;
    private bool[] columnasBloqueadas;

    //lista para rastrear y limpiar los GameObjects instanciados al redibujar la grilla
    private List<GameObject> objetosInstanciados = new List<GameObject>();

    void Start()
    {
        //inicializamos los algoritmos y arreglos de estado
        markov = new MarkovGenerator();
        hillClimbing = new HillClimbingOptimizer(markov);

        nivelActual = new char[anchoNivel];
        columnasBloqueadas = new bool[anchoNivel];

        //inicializamos con suelo plano 'A'
        for (int i = 0; i < anchoNivel; i++)
        {
            nivelActual[i] = 'A';
            columnasBloqueadas[i] = false;
        }

        //vinculacion del slider de dificultad en tiempo real
        if (sliderDificultad != null)
        {
            sliderDificultad.value = dificultadObjetivo;
            sliderDificultad.onValueChanged.AddListener(ActualizarDificultad);
        }

        //primera generacion automatica al iniciar la aplicacion
        EjecutarMarkov();
    }

    void Update()
    {
        DetectarClicsMouse();
    }

    //Interaccion con el mouse, Iniciativa mixta
    //convierte las coordenadas de pantalla del mouse a coordenadas enteras en la grilla (colX, filaY)
    //Click izquierdo: edita manualmente el tipo de columna ciclando el albabeto
    //Click derecho: bloquea o desbloquea la columna para protegerla de futuras regeneraciones
    private void DetectarClicsMouse()
    {
        if (Mouse.current == null) return;

        bool clicIzquierdo = Mouse.current.leftButton.wasPressedThisFrame;
        bool clicDerecho = Mouse.current.rightButton.wasPressedThisFrame;

        if (!clicIzquierdo && !clicDerecho) return;

        //proyeccion de coordenadas de pixeles a espacios 2D de Unity
        Vector2 posPantalla = Mouse.current.position.ReadValue();
        Vector3 posMundo = Camera.main.ScreenToWorldPoint(new Vector3(posPantalla.x, posPantalla.y, 10f));

        int colX = Mathf.RoundToInt(posMundo.x);
        int filaY = Mathf.RoundToInt(posMundo.y);

        //verifica que el clic haya sido dentro de la grilla (30x10)
        if (colX >= 0 && colX < anchoNivel && filaY >= 0 && filaY < altoNivel)
        {
            if (clicIzquierdo)
            {
                //edicion manual: avanza al siguiente simbolo ('A' -> 'B' -> 'C' -> 'D' -> 'E')
                int idxActual = System.Array.IndexOf(MarkovGenerator.Alfabeto, nivelActual[colX]);
                int siguienteIdx = (idxActual + 1) % MarkovGenerator.Alfabeto.Length;
                nivelActual[colX] = MarkovGenerator.Alfabeto[siguienteIdx];

                DibujarNivel();
                ActualizarTextoMetricas("Edición manual en col " + colX);
            }
            else if (clicDerecho)
            {
                //bloquear / desbloquear columna
                columnasBloqueadas[colX] = !columnasBloqueadas[colX];
                DibujarNivel();
                ActualizarTextoMetricas(columnasBloqueadas[colX] ? "Columna " + colX + " bloqueada" : "Columna " + colX + " libre");
            }
        }
    }


    //Botones para la interfaz

    //ejecuta unicamente markov sobre las columnas libres
    public void EjecutarMarkov()
    {
        nivelActual = markov.GenerarNivel(nivelActual, columnasBloqueadas);
        DibujarNivel();
        ActualizarTextoMetricas("Generado con Markov");
    }

    //ejecuta random-restart hill climbing sobre el nivel actual y registra metricas de desempeño
    public void EjecutarHillClimbing()
    {
        float fitnessAntes = hillClimbing.EvaluarFitness(nivelActual, dificultadObjetivo);
        float tiempoInicio = Time.realtimeSinceStartup;

        nivelActual = hillClimbing.Optimizar(nivelActual, columnasBloqueadas, dificultadObjetivo, maxIteracionesHC, limiteEstancamiento);

        float tiempoMs = (Time.realtimeSinceStartup - tiempoInicio) * 1000f;
        float fitnessDespues = hillClimbing.EvaluarFitness(nivelActual, dificultadObjetivo);

        DibujarNivel();
        string resumen = $"HC listo ({tiempoMs:F1} ms) | Fitness: {fitnessAntes:F1} -> {fitnessDespues:F1} | Reinicios: {hillClimbing.ReiniciosRealizados}";
        Debug.Log(resumen);
        ActualizarTextoMetricas(resumen);
    }

    //ejecuta el flujo completo, borrador con markov seguido de optimizacion con hill climbing
    public void EjecutarFlujoCompleto()
    {
        EjecutarMarkov();
        EjecutarHillClimbing();
    }

    //libera todas las columnas bloqueadas por el diseñador
    public void DesbloquearTodo()
    {
        for (int i = 0; i < anchoNivel; i++) columnasBloqueadas[i] = false;
        DibujarNivel();
        ActualizarTextoMetricas("Todas las columnas desbloqueadas");
    }

    //callback del slider UI para actualizar la dificultad objetivo en tiempo real
    public void ActualizarDificultad(float nuevoValor)
    {
        dificultadObjetivo = nuevoValor;
        ActualizarTextoMetricas("Dificultad objetivo: " + dificultadObjetivo.ToString("F0"));
    }


    //Renderizado de la grilla 2D

    //limpia la escena anterior e instancia los prefabs correspondientes a cada columna
    public void DibujarNivel()
    {
        //limpiar bloques anteriores
        foreach (GameObject obj in objetosInstanciados)
        {
            Destroy(obj);
        }
        objetosInstanciados.Clear();

        for (int x = 0; x < anchoNivel; x++)
        {
            char tipo = nivelActual[x];

            //traducir cada letra a su estructura vertical en la grilla
            switch (tipo)
            {
                case 'A': //suelo plano (altura 2)
                    InstanciarBloque(prefabTierra, x, 0);
                    InstanciarBloque(prefabTierra, x, 1);
                    break;

                case 'B': //suelo alto (altura 4)
                    for (int y = 0; y < 4; y++) InstanciarBloque(prefabTierra, x, y);
                    break;

                case 'C': //suelo + plataforma flotante
                    InstanciarBloque(prefabTierra, x, 0);
                    InstanciarBloque(prefabTierra, x, 1);
                    InstanciarBloque(prefabPlataforma, x, 5);
                    break;

                case 'D': //precipicio (sin bloques)
                    break;

                case 'E': //suelo + enemigo encima
                    InstanciarBloque(prefabTierra, x, 0);
                    InstanciarBloque(prefabTierra, x, 1);
                    InstanciarBloque(prefabEnemigo, x, 2);
                    break;
            }

            //si la columna esta bloqueada por el usuario, dibuja el indicador visual encima
            if (columnasBloqueadas[x] && prefabBloqueo != null)
            {
                for (int y = 0; y < altoNivel; y++)
                {
                    InstanciarBloque(prefabBloqueo, x, y);
                }
            }
        }
    }

    private void InstanciarBloque(GameObject prefab, int x, int y)
    {
        if (prefab == null) return;
        GameObject obj = Instantiate(prefab, new Vector3(x, y, 0), Quaternion.identity, transform);
        objetosInstanciados.Add(obj);
    }

    //actualiza la barra de estado inferior con el fitness actual y la codificacion 1D del nivel
    private void ActualizarTextoMetricas(string extra)
    {
        float fit = hillClimbing.EvaluarFitness(nivelActual, dificultadObjetivo);
        string msg = $"{extra} | Fitness actual: {fit:F1}/100 | Secuencia: {new string(nivelActual)}";
        if (textoMetricas != null) textoMetricas.text = msg;
    }
}


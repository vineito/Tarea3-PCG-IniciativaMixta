# Tarea 3: Generador de Niveles 2D de Plataformas con Iniciativa Mixta

Herramienta interactiva desarrollada en **Unity 6 (C#)** para la asignatura *Inteligencia Artificial y Generación Procedural de Contenido para Videojuegos*. Combina técnicas de **PCG-ML** (Cadenas de Markov), **SB-PCG** (Random-Restart Hill Climbing) e **Iniciativa Mixta (MI)** para asistir en el diseño de niveles 2D por columnas.

## Enlace Ejecutable Web
* **Jugar en navegador (Itch.io):** [https://vineito.itch.io/generador-de-niveles-2d-iniciativa-mixta-tarea-3](https://vineito.itch.io/generador-de-niveles-2d-iniciativa-mixta-tarea-3)

## Características Principales
* **Generación Probabilística (PCG-ML):** Cadena de Markov de primer orden (N=1) entrenada sobre secuencias de referencia que genera perfiles de columnas (`A`: suelo plano, `B`: suelo alto, `C`: plataforma elevada, `D`: precipicio, `E`: enemigo).
* **Optimización Basada en Búsqueda (SB-PCG):** *Random-Restart Hill Climbing* que muta columnas no bloqueadas para reparar saltos imposibles, proteger inicio/meta y ajustar el nivel a una dificultad objetivo, reiniciando con Markov al detectar óptimos locales.
* **Iniciativa Mixta (MI):**
  * **Clic izquierdo** sobre cualquier columna: edita manualmente su tipo ciclando el alfabeto (`A -> B -> C -> D -> E`).
  * **Clic derecho** sobre cualquier columna: bloquea/desbloquea la columna para mantenerla fija durante regeneraciones u optimizaciones.
  * **Slider de Dificultad Objetivo:** ajusta en tiempo real el puntaje de peligro buscado por Hill Climbing.

## Estructura del Proyecto
* `Assets/Scripts/MarkovGenerator.cs`: Entrenamiento de transiciones y muestreo condicional respetando columnas bloqueadas.
* `Assets/Scripts/HillClimbingOptimizer.cs`: Operador de vecindad, función de evaluación (*fitness*) y mecanismo de reinicio aleatorio.
* `Assets/Scripts/LevelGridController.cs`: Renderizado de la grilla 2D ($30x10$), captura de eventos del mouse e interfaz de usuario.
* `Assets/Prefabs/`: Prefabs visuales para terreno, plataformas, enemigos e indicador de bloqueo.
* `Assets/Scenes/SampleScene.unity`: Escena principal configurada.

## Instalación y Ejecución Local
1. Clonar este repositorio:
   ```bash
   git clone [https://github.com/vineito/Tarea3-PCG-IniciativaMixta.git](https://github.com/vineito/Tarea3-PCG-IniciativaMixta.git)
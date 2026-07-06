# ☕ Basspresso

**Tu dosis diaria de bajo.**

Basspresso es una app de práctica de bajo eléctrico estilo Freeletics: en vez de decidir vos qué practicar cada día, arma una rutina diaria adaptada a tu nivel real, la ajusta según cómo te va, y te lo muestra en sesiones cortas y concretas. Sin videos, sin cursos, sin lecciones — para alguien que ya sabe tocar y quiere una guía de práctica inteligente.

## Qué hace

- **Rutina diaria por cola de sesiones**: no depende del calendario. Si no practicás un día, esa sesión sigue esperando al frente de la cola al día siguiente — nunca se pierde. Solo se generan sesiones para ~1 semana por adelantado; el resto se arma sobre la marcha según tu progreso real.
- **Progresión por categoría**: cada categoría (técnica, fretboard, escalas, arpegios, armonía, ritmo) tiene un nivel dinámico de 1 a 10 que sube o baja semanalmente según tu desempeño real — separado de la dificultad fija de cada ejercicio.
- **Tres tipos de ejercicio**:
  - **Mástil interactivo**: tocás en un diagrama de bajo de 5 cuerdas (con trastes, cejuela e incrustaciones dibujados a mano) para encontrar notas, escalas y arpegios — con validación automática de teoría musical.
  - **Guiado con metrónomo**: para ejercicios que se tocan en el bajo real (calentamiento, técnica, ritmo), con BPM, patrón visual y autoevaluación al terminar.
  - **Quiz de teoría**: preguntas de armonía con validación automática.
- **Desafíos con nombre de café** ☕: combos fijos y cronometrados de 10 ejercicios (Espresso, Cortado, Mocha, Macchiato, Ristretto, Lungo) con mejor marca personal por ejercicio y por desafío completo.
- **Planes**: programas con nombre, objetivo y cantidad fija de sesiones (ej. "Fundamentos de mástil", 24 sesiones) que sesgan qué categorías se practican, sin dejar de elegir los ejercicios dinámicamente.
- **Onboarding**: la primera vez, pide nombre, minutos por día y días de práctica, y te deja elegir objetivos o arrancar directo con un plan.
- **Biblioteca curada**: 100+ ejercicios escritos a mano con una dificultad objetiva asignada (tempo, extensión del mástil, cambios de cuerda, complejidad rítmica), no generados al azar.

## Tecnologías

- **[.NET MAUI](https://learn.microsoft.com/dotnet/maui/)** (.NET 10) — app multiplataforma, target actual: Windows
- **C#** — toda la lógica de negocio y UI
- **[SQLite](https://www.sqlite.org/)** vía [`sqlite-net-pcl`](https://github.com/praeclarum/sqlite-net) — persistencia local, sin backend ni cuenta de usuario
- **[SkiaSharp](https://github.com/mono/SkiaSharp)** — dibujo del mástil interactivo y la silueta de bajo de fondo, todo vectorial y dibujado en código (sin imágenes externas)
- **System.Text.Json** — parseo del contenido semilla (ejercicios, desafíos, planes)

## Estructura del proyecto

```
BassPracticeApp/
├── Models/          Entidades de datos (Exercise, RoutineSession, Plan, Challenge, etc.)
├── Services/         Motores de negocio (RoutineEngine, ProgressionEngine, MusicTheory, etc.)
├── Controls/         Controles custom (mástil interactivo, badges/íconos de categoría, silueta)
├── Pages/            Pantallas de la app (Hoy, Planes, Desafíos, Progreso, Ajustes, Onboarding)
└── Resources/Raw/Seed/   Contenido curado en JSON (ejercicios, desafíos, planes)
```

## Cómo correrla

Requiere el SDK de .NET 10 con el workload de MAUI instalado (`dotnet workload install maui`).

```bash
cd BassPracticeApp
dotnet run -f net10.0-windows10.0.19041.0
```

## Estado

Proyecto personal en desarrollo activo. Pensado para un solo usuario local — no tiene login ni sincronización en la nube.

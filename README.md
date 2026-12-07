# Museo de Filatelia VR (Meta Quest 2)

Micromuseo inmersivo para **Meta Quest 2** hecho en **Unity 6** con **Meta XR SDK** y **OpenXR**. El tema es la filatelia y está inspirado en el Museo de la Filatelia de Oaxaca (MUFI). Desde el punto de inicio alcanzas tres piezas; al seleccionar cada una aparece su ficha, un panel lleva tu progreso sin contar duplicados y, al descubrir las tres, aparece un mensaje de cierre con botón para reiniciar el recorrido.

Proyecto para la materia **Realidad Virtual y Realidad Aumentada**, Ingeniería en Tecnologías de la Información y Negocios Digitales, Universidad Anáhuac Oaxaca (2026).

**Autor:** Carlos Antonio Gomez Morales

- Versión web (A-Frame): [museo-vr-webxr](https://github.com/CharlieMorales13/museo-vr-webxr)
- APK: en [Releases](../../releases)
- Video de la prueba en el visor: _agrega aquí el enlace_

![Inicio del recorrido](Capturas/Final/01_inicio.png)

| Fichas descubiertas | Cierre del recorrido |
|---|---|
| ![Fichas](Capturas/Final/05_fichas.png) | ![Cierre](Capturas/Final/07_cierre.png) |

| Panel de recorrido | Modelo .glb importado |
|---|---|
| ![Panel](Capturas/Final/02_panel_recorrido.png) | ![Buzón](Capturas/Final/04_buzon_glb.png) |

> Capturas renderizadas en Unity desde la altura de los ojos del jugador, con la iluminación horneada.

## Cómo funciona el recorrido

1. **Tema:** filatelia, con un muro de título, hojas de timbres, vitrinas y un friso de grecas.
2. **Tres piezas con información:** timbre monumental, carta por avión y lupa de filatelista. Al seleccionar una, se anima (gira, pulsa y cambia de tono), suena una campana, suelta chispas y aparece su **ficha** con la explicación.
3. **Progreso sin duplicados:** `GestorRecorrido` guarda las piezas descubiertas en un `HashSet<string>`. Si seleccionas otra vez la misma pieza, `Add` regresa `false` y no se cuenta doble. El panel muestra "Piezas descubiertas: X / 3" y la lista de las que ya viste.
4. **Cierre:** al llegar a 3/3 aparece "¡Recorrido completo!" con sonido y confeti.
5. **Reinicio:** los botones "Reiniciar" (panel) y "Volver a empezar" (cierre) limpian el `HashSet`, ocultan las fichas y regresan las piezas a su estado inicial.
6. **Sonido ambiente y silencio:** suena un ambiente en bucle; el botón "Sonido" lo apaga y prende junto con todos los efectos (`AudioListener.volume`).

No hace falta desplazarse: las tres piezas y los dos paneles quedan al alcance del rayo desde el punto de inicio. Quité el teletransporte de la versión anterior porque en la prueba con los visores complicaba justo la selección y la navegación.

## Controles

| Acción | Manos | Controles |
|---|---|---|
| Seleccionar pieza o botón | Apuntar con la mano y pellizcar | Apuntar con el rayo y presionar el gatillo |
| Ver lo demás | Girar la cabeza | Girar la cabeza |

La selección con controles tiene un respaldo propio (`SeleccionControles`): lanza un rayo desde cada control con `OVRInput` y activa lo que toca aunque el rayo del Interaction SDK no responda. Las piezas y los botones ignoran el segundo pulso si los dos sistemas disparan a la vez.

## Ficha técnica

| | |
|---|---|
| Motor | Unity 6.6 (6000.6.12f1), Universal Render Pipeline |
| XR | OpenXR 1.19 con el feature group de Meta, Meta XR All-in-One SDK v209 (Core e Interaction SDK) |
| Dispositivo | Meta Quest 2 (también compatible con Quest Pro, 3 y 3S) |
| Plataforma | Android, IL2CPP, ARM64, API mínima 32, objetivo 34 |
| Paquete | `com.carlosgomez.mimuseovr` |
| Interacción | Rayo de manos y controles (Interaction SDK) + respaldo con `OVRInput` |
| Lógica | `GestorRecorrido` (HashSet, cierre, reinicio, sonido), `ObjetoInteractivo` (pieza y ficha), `BotonVR` |
| Modelo 3D | `Assets/Museo/Modelos/Buzon.glb`, buzón postal propio importado con glTFast 6.21 |
| Shaders propios (HLSL) | `ObraInteractiva` (Blinn-Phong, Fresnel, iridiscencia), `HojaSellos` (hoja de timbres procedural con fluorescencia UV), `AnilloEnergia`, `Particula` |
| Iluminación | Horneada (lightmaps, light probes y reflection probe) con una sola luz en tiempo real |
| Rendimiento | 90 Hz y foveated rendering dinámico (`ConfigQuest`), calidad PC excluida de Android, sin sombras en tiempo real |
| Audio | Ambiente en bucle, campana, sonido de cierre y clic (WAV generados por código) |

## Estructura

```
Assets/
  Scripts/            GestorRecorrido, ObjetoInteractivo, BotonVR, SeleccionControles, ConfigQuest, Rotador
  Museo/Shaders/      Shaders HLSL
  Museo/Modelos/      Buzon.glb
  Museo/Audio/        Ambiente, Campana, Cierre, Clic
  Museo/              Materiales, texturas y mallas generadas
  Editor/             Automatización del proyecto (menú "Museo" del editor)
  Scenes/Museo.unity
Capturas/             Imágenes de revisión
```

El menú **Museo** del editor reconstruye todo: `1` instala Meta XR SDK, `1b` OpenXR, `1c` glTFast, `3` configura el proyecto para Quest, `10` construye la escena final, `9` hornea la luz y `6` compila el APK. Los pasos `4`, `8` y `8b` son las versiones anteriores de la escena y los dejé como historial.

## Instalación en el Quest

1. Activa el modo desarrollador en la app Meta Horizon (requiere una organización en developers.meta.com).
2. Conecta el visor por USB-C y acepta "Permitir depuración USB".
3. Instala el APK con Meta Quest Developer Hub o con:
   ```
   adb install -r MiMuseoVR.apk
   ```
   Si ya había una versión firmada en otra computadora, primero `adb uninstall com.carlosgomez.mimuseovr`.
4. Ábrelo en Biblioteca > Fuentes desconocidas.

## Bitácora

| Fecha | Qué pasó |
|---|---|
| Nov 2026 | Empecé en una laptop con Windows (i3, 8 GB de RAM, disco casi lleno). Instalé Unity y Meta XR SDK. |
| Nov 2026 | El paquete Meta XR Simulator rompió la compilación. Lo quité del `manifest.json` y aprendí a no aceptar su instalación en "Fix All". |
| Nov 2026 | Errores de validación de OpenXR y del nombre de paquete. El override del perfil de build de Meta Quest tenía prioridad sobre Player Settings. |
| Nov 2026 | El primer build se quedó horas compilando más de 46 mil variantes del shader URP/Lit y llenó el disco. Lo resolví excluyendo la calidad PC de Android y activando el stripping de shaders. |
| Nov 2026 | Teletransporte con microgestos funcionando: el hotspot se duplica desde el padre, no desde el hijo del building block. |
| 3 dic 2026 | Migré a una MacBook Pro con Apple Silicon y automaticé la configuración con scripts de editor. Primer APK en la Mac. |
| 3 dic 2026 | Mejoras visuales: shaders HLSL propios, texturas procedurales, iluminación horneada en la GPU de la Mac. |
| 3 dic 2026 | Cambié el tema a filatelia inspirado en el MUFI. Problema: la cara frontal del cubo volteaba la textura 180°; lo corregí rotando la malla. |
| 3 dic 2026 | Instalación: `INSTALL_FAILED_UPDATE_INCOMPATIBLE` porque el visor tenía la versión firmada en Windows; la desinstalé. El modo desarrollador no aparecía porque la cuenta no tenía organización ("null" en el Developer Hub). |
| 3 dic 2026 | Prueba con el profesor en los visores: la selección y el teletransporte no fueron confiables. |
| 6 dic 2026 | Con la retroalimentación: fichas por pieza, progreso con `HashSet`, cierre, reinicio, ambiente con silencio, modelo `.glb`, selección de respaldo con `OVRInput` y recorrido sin desplazamiento. Versión web rehecha en A-Frame. |

## Créditos

- Concepto, tema y dirección: Carlos Antonio Gomez Morales.
- Inspiración: Museo de la Filatelia de Oaxaca (MUFI). Datos usados en el panel: abrió en 1998 con la colección que donó Alfredo Harp Helú y resguarda la colección «Querido Doctorcito» (cartas de Frida Kahlo a Leo Eloesser). No uso imágenes ni logotipos del museo; es un homenaje escolar, no un recorrido oficial.
- Texturas, timbres, hojas de timbres, modelo del buzón (`.glb`) y sonidos: generados por código para este proyecto.
- Herramientas: Unity, Meta XR SDK, OpenXR, glTFast (Apache 2.0) y TextMesh Pro con la fuente Liberation Sans (SIL Open Font License).

## Uso de IA

Usé **Claude (Anthropic)** como asistente durante el proyecto: me ayudó a planear la arquitectura, escribir y depurar los scripts de C# y los shaders HLSL, automatizar la configuración de Unity con scripts de editor, generar por código el modelo `.glb`, las texturas y los sonidos, y redactar esta documentación. Yo elegí el tema y el alcance, revisé el código, probé el resultado en el visor y en el navegador, y decidí qué cambiar después de la retroalimentación.

## Reflexión

Lo que más aprendí es que el núcleo de una experiencia VR es la interacción, no lo visual. Le dediqué mucho tiempo a shaders e iluminación, y agregué teletransporte que nadie pidió; en la prueba con los visores justo eso hizo que la selección y la navegación fallaran. En esta versión simplifiqué: todo queda al alcance desde un punto, la selección tiene un respaldo y la lógica del recorrido (fichas, progreso sin duplicados, cierre y reinicio) es lo que guía la experiencia.

También aprendí que el repositorio tiene que ser la fuente de verdad. Mostré en el video y en LinkedIn una versión que no había subido, y eso pesó más que cualquier mejora. Ahora el repositorio, el APK y las capturas corresponden a la misma versión.

En lo técnico me llevo cómo funciona el pipeline de Quest (OpenXR, firma de APK, modo desarrollador), por qué el número de variantes de shaders importa tanto en hardware móvil, y que hornear la luz en la computadora es la forma de que un visor de este tipo se vea bien sin perder fluidez.

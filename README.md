# Micromuseo del Ajolote

Experiencia breve de realidad virtual para **Meta Quest 2** sobre el ajolote de Xochimilco, en dos implementaciones que comparten concepto, modelos, sonidos y textos:

| Versión | Tecnología | Cómo se usa |
|---|---|---|
| **Unity** (`Unity/`) | Unity 6000.6 + OpenXR + XR Interaction Toolkit 3.7 | APK Android instalada en el visor |
| **Web** (`Web/`) | HTML + JavaScript + A-Frame 1.8 / WebXR | Abrir en el navegador del Quest: **https://antoniogc984-alt.github.io/micromuseo-ajolote/** |

## La experiencia (2 a 3 minutos)

1. **Bienvenida**: panel con instrucciones breves y botón *Comenzar*.
2. **Tres piezas** frente a la persona, accesibles desde una posición fija:
   - **El ajolote**: modelo texturizado del *Ambystoma mexicanum* (neotenia, branquias externas).
   - **Regeneración**: modelo molecular de ADN (regenera patas, cola, corazón y cerebro).
   - **Xochimilco**: trajinera sobre el canal con lirios (hábitat y peligro crítico).

   La sala mide 10 × 9 m y tiene piso de duela, muros con cenefa de talavera, vigas de madera, una ventana a los canales de Xochimilco, cuadros informativos y plantas.
3. Al seleccionar cada pieza, el modelo **vuela en arco al escenario central, se agranda y gira lentamente**. Su **ficha** aparece debajo y una **voz la narra**. Además, el aro del pedestal **se ilumina** y suena un **audio espacial** que sale del propio modelo. Al elegir otra pieza, la anterior regresa a su pedestal.
4. **Progreso**: cada pieza cuenta una sola vez (seleccionarla de nuevo no suma). Cuando termina la narración de la tercera pieza aparece el **cierre**, también narrado.
5. **Atril de control** (siempre visible): progreso *n / 3*, **Reiniciar** y **Silenciar / Activar sonido**.

### Controles

| Acción | Control |
|---|---|
| Apuntar | Mover cualquiera de los dos controles (rayo rosa) |
| Seleccionar | **Gatillo** (índice) |
| Salir | Botón **Meta/Oculus** del control derecho |

No hay desplazamiento: se recorre sentado o de pie en un solo lugar.

## Estructura del repositorio

```
Web/                      Versión WebXR (se publica tal cual en GitHub Pages)
  index.html              Escena A-Frame
  js/componentes.js       Paneles, botones, mural y piezas
  js/museo.js             Lógica: bienvenida, progreso sin duplicados, cierre, reinicio, audio
  assets/contenido.json   Textos (los usa también Unity)
  assets/models/*.glb     Modelos glTF (los mismos que usa Unity)
  assets/img/             Texturas y foto de la ventana
  assets/audio/*.ogg      Sonidos
  assets/voz/*.ogg        Narraciones
Unity/                    Proyecto Unity (sin Library/Temp)
  Assets/Micromuseo/      Scripts, escena, modelos .glb (glTFast), texturas, audio, voz, contenido.json
  Packages/ ProjectSettings/
Recursos/                 Fuentes para regenerar los recursos
  blender/modelos.py      Modelado procedural de la trajinera (Blender 5.2)
  blender/preparar_externos.py  Optimiza los modelos de Sketchfab para el Quest
  texturas/generar.py     Texturas procedurales
  audio-src/sintetizar.py Síntesis de los sonidos (Python + NumPy) → .ogg
  voz/narrar.py           Narraciones a partir de contenido.json
  externos/               Modelos originales de Sketchfab y foto de la ventana
Docs/                     Ficha técnica, bitácora, reflexión y guía de prueba en el visor
```

## Ejecutar

### Web
- **En el Quest 2**: abrir el navegador, ir a la URL de arriba, pulsar **Iniciar experiencia** (habilita el audio y entra a VR) y aceptar el permiso de realidad virtual.
- **En computadora** (solo ensayo): `cd Web && python3 -m http.server 8000` y abrir `http://localhost:8000`. WebXR requiere HTTPS en el visor; localhost sirve para ensayar con el mouse.

### Unity
1. Abrir `Unity/` con **Unity 6000.6.11f1** que tenga **Android Build Support** (OpenJDK, SDK y NDK).
2. Menú **Micromuseo → 1. Configurar proyecto para Quest** (Android, IL2CPP, ARM64, OpenXR con Meta Quest Support y Oculus Touch Controller Profile).
3. Menú **Micromuseo → 2. Construir escena** (genera `Assets/Micromuseo/Escenas/Micromuseo.unity`).
4. Conectar el visor por USB-C con depuración USB aceptada y usar **File → Build And Run**, o **Micromuseo → 3. Generar APK** e instalar con `adb install -r Unity/Builds/MicromuseoAjolote.apk`.

El APK compilado se publica en la sección **Releases** del repositorio.

## Créditos

- Concepto, diseño de la sala, código, trajinera, texturas y sonidos: **[TU NOMBRE COMPLETO]**, con asistencia de IA (ver abajo).
- **«Pet Axolotl»** de [I'mAiden](https://sketchfab.com/aideniscrossing), [Sketchfab](https://sketchfab.com/3d-models/pet-axolotl-a770545d3fd04afdb9649a03bb0f173e), licencia [CC BY 4.0](http://creativecommons.org/licenses/by/4.0/). Modificado: se quitó la peana y se redujeron las texturas.
- **«DNA»** de [Holoxica](https://sketchfab.com/holoxica), [Sketchfab](https://sketchfab.com/3d-models/dna-60e95170b37549e3b45ee490b74bb112), licencia [CC BY 4.0](http://creativecommons.org/licenses/by/4.0/). Modificado: geometría reducida de 408 mil a 35 mil triángulos.
- Trajinera modelada por script en **Blender** (`Recursos/blender/modelos.py`).
- Texturas (duela, aplanado, talavera, mármol, alfombra) generadas con **Python/NumPy** (`Recursos/texturas/generar.py`).
- Sonidos sintetizados con **Python/NumPy** (`Recursos/audio-src/sintetizar.py`).
- Narración generada con la voz neuronal **es-MX-DaliaNeural** (Microsoft) mediante `edge-tts` (`Recursos/voz/narrar.py`).
- Fotografía aérea de Xochimilco en la ventana: **[FUENTE / AUTOR DE LA FOTO]**.
- Bibliotecas: [A-Frame](https://aframe.io) (MIT), Unity XR Interaction Toolkit, OpenXR Plugin y glTFast (Unity Companion License / Apache 2.0), TextMeshPro.
- Datos sobre el ajolote: CONABIO, Lista Roja de la UICN (*Ambystoma mexicanum*, en peligro crítico), Zambrano et al. (2007) sobre la densidad poblacional en Xochimilco y Nowoshilow et al. (2018), *Nature* 554.

## Uso de IA

Se usó un asistente de IA (Claude) para generar el código de modelado procedural en Blender, la síntesis de audio, la escena A-Frame, los scripts de Unity y el borrador de la documentación. Todo se revisó, se probó y se ajustó; las decisiones de diseño, la validación en el visor y la reflexión son propias. Detalle en `Docs/FICHA_TECNICA.md`.

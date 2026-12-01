# Ficha técnica · Micromuseo del Ajolote

**Autor:** [TU NOMBRE COMPLETO] · **Materia:** Realidad Virtual y Aumentada · **Entrega:** 3 de diciembre de 2026
**Repositorio:** https://github.com/antoniogc984-alt/micromuseo-ajolote · **Versión web:** https://antoniogc984-alt.github.io/micromuseo-ajolote/

## Objetivo

Crear un micromuseo inmersivo y breve (de 2 a 3 minutos) donde la persona visitante conozca al ajolote de Xochimilco a través de tres piezas: el animal, su capacidad de regeneración y su hábitat amenazado. Al seleccionar una pieza, esta vuela al centro, se agranda, muestra su ficha debajo y una voz la narra. Se hacen dos implementaciones para el Meta Quest 2: una aplicación Android hecha en Unity y una experiencia WebXR hecha con A-Frame. Ambas comparten diseño, modelos, sonidos y textos.

## Controles

| Acción | Cómo |
|---|---|
| Apuntar | Rayo de cualquiera de los dos controles |
| Seleccionar pieza o botón | Gatillo |
| Comenzar, reiniciar, silenciar | Botones 3D (bienvenida y atril de control) |
| Salir | Botón Meta del control derecho |

Posición fija y sin desplazamiento. Las piezas quedan a unos 2 m, en un arco frente a la persona.

## Versiones de herramientas

| Herramienta | Versión |
|---|---|
| Unity | 6000.6.11f1 con Android Build Support |
| XR Interaction Toolkit | 3.7.0 (Starter Assets: XR Origin, rayo y acciones de entrada) |
| OpenXR Plugin / XR Plug-in Management | 1.19.0 / 4.7.0 (Meta Quest Support y Oculus Touch Controller Profile) |
| Input System / glTFast | 1.20.1 / 6.21.0 (importa los mismos .glb que la web) |
| A-Frame | 1.8.0 (WebXR, `laser-controls`, `sound` posicional) |
| Blender | 5.2.2 LTS (modelado procedural por script) |
| Python + NumPy/SciPy + FFmpeg | Texturas procedurales, síntesis de audio, conversión a OGG Vorbis |
| edge-tts (voz es-MX-DaliaNeural) | Narración de bienvenida, piezas y cierre |
| Visor | Meta Quest 2 (Android, navegador Meta Quest Browser) |
| Hospedaje web | GitHub Pages (HTTPS) mediante GitHub Actions |

## Instrucciones de ejecución

**Unity (APK):** abre `Unity/` en Unity 6000.6.11f1 y usa el menú *Micromuseo → 1. Configurar proyecto para Quest*, luego *2. Construir escena*. Con el visor conectado por USB-C y la depuración USB aceptada, usa *File → Build And Run*. Otra opción es instalar la APK publicada: `adb install -r MicromuseoAjolote.apk`. En el visor, la app aparece en *Biblioteca → Orígenes desconocidos*.

**Web:** en el Quest 2 abre el navegador, ve a la URL de la versión web y pulsa *Iniciar experiencia*. Ese botón habilita el audio y entra a VR; acepta el permiso de realidad virtual.

**Prueba de aceptación (ambas):** lee la bienvenida → *Comenzar* → selecciona las tres piezas (ficha, salto, giro, aro iluminado y sonido) → vuelve a seleccionar una pieza (el progreso no cambia) → aparece el cierre → *Volver a empezar* → repite.

## Arquitectura

- **Contenido compartido:** `contenido.json` (bienvenida, tres fichas, cierre y textos de los controles). Lo leen la web (`fetch`) y Unity (`TextAsset` + `JsonUtility`).
- **Progreso sin duplicados:** un `Set` en JavaScript y un `HashSet<string>` en C#. Una selección repetida no suma, y el cierre aparece solo cuando `visitados.size == 3`.
- **Audio:** ambiente en bucle (no posicional, 35 % de volumen); un sonido **espacial** por pieza que sale del modelo (`positional: true` en la web, `spatialBlend = 1` en Unity); sonidos de clic y de cierre. El botón *Silenciar* pone en cero el volumen maestro (`AudioListener`).
- **Comodidad:** cámara controlada solo por la cabeza, sin locomoción ni movimientos automáticos. Los cambios visuales son suaves (giro de 14 s por vuelta), sin destellos. Textos claros sobre fondo oscuro.
- **Rendimiento:** modelos de 2,300 a 35,000 triángulos, texturas de 512 a 1024 px, tres luces, sin sombras en tiempo real (sombras de contacto pintadas) y textos generados en canvas.

## Créditos

«Pet Axolotl» de I'mAiden y «DNA» de Holoxica (Sketchfab, CC BY 4.0, ambos optimizados). La trajinera, las texturas y los sonidos se crearon por código para este proyecto (`Recursos/`). Voz: es-MX-DaliaNeural (edge-tts). Foto de la ventana: [FUENTE]. A-Frame (MIT); Unity XRI, OpenXR y glTFast. Información: CONABIO, Lista Roja de la UICN y Nowoshilow et al. (2018), *Nature* 554: 50-55.

## Uso de IA

Se usó **Claude** (Anthropic) como asistente de programación para: (1) el script de Blender que modela el ajolote, la hélice de ADN y la trajinera; (2) la síntesis de sonidos; (3) la escena A-Frame y su lógica; (4) los scripts de Unity, incluido el constructor automático de la escena; (5) el borrador de esta documentación. Las propuestas se revisaron con renders y pruebas automatizadas, y se corrigieron (ver la bitácora). La validación en el visor la hice yo.

## Problemas resueltos

| Problema | Solución |
|---|---|
| Cuerpo del ajolote deforme con metaballs | Se reemplazó por un tubo de secciones elípticas medidas a mano |
| Casco de la trajinera mal formado | Se reconstruyó por secciones transversales a lo largo del eje |
| Texto con acentos y «ñ» en A-Frame | Paneles dibujados en `<canvas>` como textura |
| Elementos ocultos seguían recibiendo el rayo | Se quita la clase `.clickable` y se refresca el raycaster |
| El audio web no suena sin interacción | Botón «Iniciar experiencia» que reanuda el `AudioContext` |
| ADN de 408 mil triángulos (demasiado para el Quest) | Reducción a 35 mil con Blender (Decimate) |
| Unity ignoraba la posición de los TextMeshPro 3D | Cada texto va dentro de un contenedor que lleva la posición |
| [Agregar los problemas encontrados al probar en el visor] | |

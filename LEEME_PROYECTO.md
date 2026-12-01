# Micromuseo del Ajolote: qué se hizo, cómo se hizo y qué falta

**Materia:** Realidad Virtual y Aumentada · **Entrega:** jueves 3 de diciembre de 2026 · **Visor:** Meta Quest 2
**Repositorio:** https://github.com/antoniogc984-alt/micromuseo-ajolote
**Versión web:** https://antoniogc984-alt.github.io/micromuseo-ajolote/
**APK:** `Unity/Builds/MicromuseoAjolote.apk` (también en *Releases* del repositorio)

---

## 1. Resumen

Un micromuseo de realidad virtual de 2 a 3 minutos sobre el **ajolote de Xochimilco**, hecho **dos veces**: una app Android en **Unity + OpenXR** y una experiencia web en **A-Frame + WebXR**. Las dos comparten concepto, modelos 3D, texturas, sonidos, narraciones y textos.

La persona entra a una sala de museo, escucha una bienvenida narrada y explora **tres piezas**:

| # | Pieza | Qué enseña |
|---|---|---|
| 1 | **El ajolote** (*Ambystoma mexicanum*) | Neotenia y branquias externas |
| 2 | **Regeneración** (molécula de ADN) | Regenera patas, cola, corazón y cerebro; su genoma es enorme |
| 3 | **Xochimilco** (trajinera sobre el canal) | Su único hogar silvestre y por qué está en peligro crítico |

Al apuntar a una pieza y apretar el gatillo, el modelo **vuela en arco al centro**, se agranda y gira. Debajo aparece su **ficha** y una **voz la lee**. Cada pieza cuenta una sola vez. Al terminar la tercera narración aparece un **cierre** narrado con la opción de **volver a empezar**. Un atril a la derecha muestra el progreso y tiene **Reiniciar** y **Silenciar**.

---

## 2. Qué se hizo

### Versión Unity (`Unity/`)
- Proyecto en **Unity 6000.6.11f1** con **XR Interaction Toolkit 3.7**, **OpenXR 1.19** (Meta Quest Support y Oculus Touch Controller Profile), **Input System 1.20** y **glTFast 6.21**.
- Configurado para **Android**: IL2CPP, ARM64, Vulkan/GLES3, texturas ASTC y API mínima 32.
- **Escena generada por código** (`Assets/Micromuseo/Editor/ConstructorMicromuseo.cs`): la sala, las piezas, los paneles, el audio y el visitante XR se crean con un menú, sin armar nada a mano.
- **Lógica** (`Assets/Micromuseo/Scripts/`):
  - `GestorMuseo.cs`: bienvenida, progreso sin duplicados (`HashSet`), narración, cierre, reinicio y silencio.
  - `Pieza.cs`: selección con el rayo, vuelo al centro, giro y regreso al pedestal.
  - `BotonVR.cs`: botones 3D que se activan con el gatillo.
  - `ContenidoMuseo.cs`: lee los textos del mismo `contenido.json` que usa la web.
- **APK generado, instalado y probado en el Quest 2:** controles, vuelo, narración, cierre y reinicio funcionan.

### Versión web (`Web/`)
- **A-Frame 1.8** con WebXR. La librería está incluida en el proyecto, así que no depende de un CDN.
- `index.html` es la escena. `js/componentes.js` tiene la sala, las plantas, los paneles, los botones y las piezas que vuelan. `js/museo.js` tiene la lógica del recorrido.
- Botón **«Iniciar experiencia»**: habilita el audio (el navegador lo exige) y entra a VR.
- Publicada con **HTTPS en GitHub Pages**. Se actualiza sola con cada cambio mediante GitHub Actions (`.github/workflows/pages.yml`).
- Probada con un navegador automatizado sobre la URL publicada: el recorrido completo funciona sin errores.

### Recursos compartidos (`Recursos/`)
| Recurso | Cómo se obtuvo |
|---|---|
| Ajolote y ADN | Modelos CC-BY de Sketchfab, optimizados para el Quest con Blender (`preparar_externos.py`): al ajolote se le quitó la base y se redujeron sus texturas; el ADN pasó de 408 mil a 35 mil triángulos |
| Trajinera | Modelada por script en Blender (`modelos.py`) |
| Texturas (duela, aplanado, talavera, mármol, alfombra, sombra) | Generadas con Python/NumPy (`texturas/generar.py`) |
| Sonidos (ambiente de canal, burbujas, arpegio, marimba, cierre, clic) | Sintetizados con Python/NumPy (`audio-src/sintetizar.py`) |
| Narraciones | Voz neuronal es-MX-DaliaNeural con `edge-tts`, a partir de `contenido.json` (`voz/narrar.py`) |
| Foto de la ventana | Foto aérea de Xochimilco proporcionada por el autor (`externos/`) |

### Documentación (`Docs/`)
- `FICHA_TECNICA.md`: objetivo, controles, versiones, ejecución, créditos, uso de IA y problemas resueltos.
- `BITACORA.md`: fecha, plataforma, problema, solución y resultado en el visor.
- `GUIA_QUEST.md`: pasos para el día con los lentes.
- `REFLEXION.md`: plantilla con las tres preguntas.
- `PUBLICACION.md`: borrador del post para Medium o LinkedIn.
- `capturas/`: imágenes de ambas versiones.
- `evidencia/dispositivo_reconocido.txt`: salida de `adb devices` con el Quest 2 reconocido.

---

## 3. Cómo se hizo

### Decisiones de diseño
- **Un solo contenido para dos plataformas:** todos los textos viven en `contenido.json`. Cambiar una ficha cambia las dos versiones y las narraciones se regeneran desde ahí.
- **Mismos modelos:** la web usa `.glb` directo y Unity importa esos mismos archivos con glTFast, sin convertir a FBX.
- **Todo reproducible por scripts:** modelos, texturas, sonidos, voz y escena de Unity se regeneran con un comando. Nada depende de pasos manuales en el editor.
- **Comodidad:** posición fija sin locomoción, giros lentos, sin destellos, texto claro sobre fondo oscuro, volumen moderado y botón de silencio.
- **Rendimiento para el Quest 2:** modelos de 2 mil a 35 mil triángulos, texturas de 512 a 1024 px, tres luces, sin sombras en tiempo real (sombras de contacto pintadas) y textos dibujados como textura.

### Disposición de la sala
Sala de 10 × 9 m y 4 m de alto. Piso de duela, muros con cenefa de talavera, vigas de madera, una ventana grande a los canales de Xochimilco, dos cuadros informativos y ocho plantas. Las tres piezas están en arco a 2.8 m de la persona. El escenario central está a 1.5 m y la ficha va debajo del modelo, inclinada hacia la persona.

### Problemas resueltos (resumen; el detalle está en la bitácora)
| Problema | Solución |
|---|---|
| Acentos y «ñ» en los textos de A-Frame | Textos dibujados en `<canvas>` como textura |
| Botones ocultos que seguían recibiendo el rayo en la web | Se quita la clase `.clickable` y se refresca el raycaster |
| El navegador bloquea el audio | Botón «Iniciar experiencia» como acción explícita |
| Textura estirada en la tapa de los pedestales | Cilindros sin tapa |
| ADN demasiado pesado (408 mil triángulos) | Reducción a 35 mil en Blender |
| Unity ignoraba la posición de los textos TextMeshPro 3D | Cada texto va dentro de un contenedor que lleva la posición |
| TextMeshPro no se importaba en modo batch | El paquete se extrae directamente |
| **En el visor:** la persona aparecía debajo del piso | XR Origin en modo *Device* con la vista fija a 1.40 m |
| **En el visor:** los controles no respondían | Se activó el Input System nuevo que usa el XR Interaction Toolkit |

### Uso de IA
Se usó **Claude (Anthropic)** como asistente para escribir los scripts de Blender, texturas, audio y voz, la escena A-Frame, los scripts de Unity y el borrador de la documentación. Todo se revisó con capturas, pruebas automatizadas y pruebas en el visor. La elección del tema, las decisiones de diseño, los modelos de Sketchfab, la foto y la validación en los lentes son del autor.

---

## 4. Cómo ejecutarlo

### En el Quest 2, versión Unity
- **Ya instalada:** botón Meta → **Biblioteca** → filtro **Orígenes desconocidos** → **Micromuseo del Ajolote**. Funciona sin cable.
- **Para instalarla de nuevo:** conecta el visor por USB-C, acepta la depuración USB y ejecuta `./instalar_en_quest.sh` desde la carpeta del proyecto. También sirve `adb install -r Unity/Builds/MicromuseoAjolote.apk`.

### En el Quest 2, versión web
Navegador del Quest → `antoniogc984-alt.github.io/micromuseo-ajolote` → **Iniciar experiencia** → aceptar el permiso de VR.

### Abrir o modificar el proyecto de Unity
1. Abrir `Unity/` con Unity 6000.6.11f1 que tenga Android Build Support (OpenJDK, SDK y NDK). La primera vez tarda porque regenera la carpeta `Library`.
2. Menú **Micromuseo → 1. Configurar proyecto para Quest**. Si avisa que activó el Input System, reinicia Unity.
3. Menú **Micromuseo → 2. Construir escena**.
4. Menú **Micromuseo → 3. Generar APK**, o *File → Build And Run* con el visor conectado.

### Probar la web en la computadora
`cd Web && python3 -m http.server 8000` y abrir `http://localhost:8000` (solo para ensayar con el mouse).

### Regenerar recursos
```bash
blender -b -P Recursos/blender/modelos.py -- Recursos/modelos           # trajinera
python3 Recursos/texturas/generar.py Recursos/texturas/salida            # texturas
python3 Recursos/audio-src/sintetizar.py Recursos/audio                  # sonidos
python3 Recursos/voz/narrar.py Web/assets/contenido.json Recursos/voz/salida   # voz (pip install edge-tts)
```

---

## 5. Estado de validación

| Qué | Computadora | Quest 2 |
|---|---|---|
| Unity: instalación por `adb` | ✅ | ✅ |
| Unity: altura, rayo y gatillo | — | ✅ (después de dos correcciones) |
| Unity: vuelo, ficha, narración, cierre y reinicio | — | ✅ |
| Web: carga desde la URL HTTPS publicada | ✅ | ⏳ pendiente |
| Web: recorrido completo, sin duplicados, cierre y reinicio | ✅ (navegador automatizado) | ⏳ pendiente |

---

## 6. Qué falta por hacer

### Obligatorio para la entrega
- [ ] **Probar la versión web dentro del Quest 2** y anotar el resultado en la bitácora. La rúbrica exige las dos versiones en el visor.
- [ ] **Video de 1 a 2 minutos** con las dos versiones grabadas desde los lentes (guion sugerido en `Docs/GUIA_QUEST.md`). Sin datos de cuenta.
- [ ] **Reflexión** en `Docs/REFLEXION.md`, con tus palabras: qué cambió en el visor, diferencias entre Unity y web, qué mejorarías.
- [ ] **Publicación en Medium o LinkedIn** (borrador en `Docs/PUBLICACION.md`) y su URL.
- [ ] **Nombre completo del autor**: sustituir `[TU NOMBRE COMPLETO]` en `README.md` y `Docs/FICHA_TECNICA.md`.
- [ ] **Fuente de la foto de Xochimilco**: sustituir `[FUENTE / AUTOR DE LA FOTO]`, o cambiar la foto por una con licencia libre.
- [ ] **Ficha técnica en PDF** de máximo dos páginas, a partir de `Docs/FICHA_TECNICA.md`.

### Opcional
- [ ] Ajustar la altura de la vista en Unity si 1.40 m no es cómodo (está en `ConstructorMicromuseo.cs`, `m_CameraYOffset`).
- [ ] Si se quiere usar otra cuenta de GitHub: transferir el repositorio y actualizar los enlaces. El enlace de la web cambia con la cuenta.

---

## 7. Créditos

- «Pet Axolotl» de **I'mAiden** y «DNA» de **Holoxica**, en Sketchfab, licencia **CC BY 4.0** (ambos modificados).
- Trajinera, texturas, sonidos y código: creados para este proyecto.
- Voz: **es-MX-DaliaNeural** (Microsoft) mediante `edge-tts`.
- Foto de la ventana: **[FUENTE / AUTOR DE LA FOTO]**.
- Bibliotecas: A-Frame (MIT); Unity XR Interaction Toolkit, OpenXR Plugin, glTFast y TextMeshPro.
- Información: CONABIO; Lista Roja de la UICN; Zambrano et al. (2007); Nowoshilow et al. (2018), *Nature* 554.

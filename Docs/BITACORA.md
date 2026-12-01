# Bitácora del proyecto

Formato: fecha | plataforma | problema o decisión | solución o cambio | resultado en el visor

| Fecha | Plataforma | Problema o decisión | Solución o cambio | Resultado en el visor |
|---|---|---|---|---|
| 2026-11-29 | Ambas | Elegir tema y piezas | Ajolote de Xochimilco: animal, regeneración (ADN) y hábitat (trajinera) | Pendiente |
| 2026-11-29 | Recursos | Sin modelos con licencia clara | Modelado procedural en Blender por script; exporta .glb (web) y .fbx (Unity) | Pendiente |
| 2026-11-29 | Recursos | El cuerpo del ajolote hecho con metaballs quedó delgado y deforme | Tubo con 15 secciones elípticas medidas a mano y subdivisión; aleta continua como lámina | Pendiente |
| 2026-11-29 | Recursos | El casco de la trajinera salía como dos cajas | Casco construido por secciones transversales a lo largo del eje | Pendiente |
| 2026-11-29 | Recursos | Sonidos sin derechos de autor | Síntesis con NumPy: agua, burbujas, marimba, arpegio; ambiente en bucle sin cortes | Pendiente |
| 2026-11-29 | Web | Acentos y «ñ» en textos 3D | Paneles dibujados en canvas como textura (nítidos y con cualquier carácter) | Pendiente |
| 2026-11-29 | Web | Los botones ocultos seguían recibiendo el rayo | Alternar la clase `.clickable` y refrescar los raycasters | Pendiente |
| 2026-11-29 | Web | El navegador bloquea el audio sin interacción | Botón «Iniciar experiencia» que reanuda el AudioContext y entra a VR | Pendiente |
| 2026-11-29 | Web | La placa «2 · Regeneración» se partía en dos líneas | Placa más ancha y letra más pequeña | Pendiente |
| 2026-11-29 | Web | Publicación con HTTPS | GitHub Pages con GitHub Actions (carpeta `Web/`) | Pendiente |
| 2026-11-29 | Unity | Mantener el mismo diseño que la web | Constructor de escena por script; misma distribución con el eje Z invertido; mismo `contenido.json` | Pendiente |
| 2026-11-29 | Unity | Evitar mareo | Se desactivan locomoción y teletransporte del XR Origin; posición fija | Pendiente |
| 2026-11-29 | Ambas | Rediseño: la sala se sentía plana y angosta | Sala de 10 × 9 m con texturas (duela, aplanado, talavera, mármol), vigas, ventana a Xochimilco, plantas y cuadros | Pendiente |
| 2026-11-29 | Recursos | Modelos de mejor calidad para el ajolote y el ADN | Modelos CC-BY de Sketchfab; al ajolote se le quitó la peana y el ADN se redujo de 408 mil a 35 mil triángulos | Pendiente |
| 2026-11-29 | Ambas | Que la pieza destaque al seleccionarla | El modelo vuela en arco al escenario central, se agranda, gira, y la ficha aparece debajo | Pendiente |
| 2026-11-29 | Ambas | Lectura en voz alta | Narraciones pregrabadas con voz neuronal es-MX; el cierre aparece al terminar la narración de la tercera pieza | Pendiente |
| 2026-11-29 | Unity | Reutilizar los mismos .glb que la web | Paquete glTFast 6.21 en lugar de convertir a FBX | Pendiente |
| 2026-11-29 | Web | Mancha en forma de abanico sobre los pedestales | Cilindro de mármol sin tapas (la textura se estiraba en la tapa) | Pendiente |
| 2026-11-30 | Unity | Primera prueba en el Quest 2: depuración USB aceptada, APK instalado con `adb`, OpenXR inicia bien | — | La sala, las piezas y los paneles se ven en los lentes |
| 2026-11-30 | Unity | **Mejora tras la primera prueba inmersiva:** la persona aparecía debajo del piso (modo de altura «sin especificar» y piso del límite del Quest mal calibrado) | XR Origin en modo *Device* con la vista fija a 1.40 m; se recentra manteniendo el botón Meta | La vista queda a la altura correcta sobre el piso de la sala |
| 2026-11-30 | Unity | El visor detectaba los controles (perfil Oculus Touch activo), pero la app no respondía a ellos | El proyecto tenía solo el sistema de entrada viejo (`activeInputHandler: 0`); se activó el Input System que usa el XR Interaction Toolkit | Rayo, gatillo, vuelo al centro, narración, cierre y reinicio funcionan en el Quest 2 |

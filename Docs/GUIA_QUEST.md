# Guía para el día con el visor

Lista corta para aprovechar el tiempo con el Quest 2 compartido.

## Antes de ponértelo
- [ ] Visor y controles con carga; correas de muñeca puestas.
- [ ] Área despejada a los lados y arriba; límite de seguridad configurado (fijo o sentado).
- [ ] El modo desarrollador lo activa quien administra el visor.
- [ ] Cable **USB-C de datos** (no solo de carga).

## Versión web (no necesita cable)
1. Conecta el visor al wifi.
2. Abre **Navegador** y escribe: `antoniogc984-alt.github.io/micromuseo-ajolote`
3. Pulsa **Iniciar experiencia** y acepta el permiso de VR.
4. Recorrido completo: Comenzar → 3 piezas → volver a seleccionar una (no debe sumar) → cierre → Volver a empezar → Silenciar.

## Versión Unity (con cable): un solo comando
1. Conecta el visor a la computadora con el cable USB-C de datos y ponte los lentes.
2. En la computadora:
   ```bash
   cd ~/Projects/MICROMUSEO-AJOLOTE
   ./instalar_en_quest.sh
   ```
3. Dentro del visor acepta **Permitir depuración USB** (marca «Permitir siempre desde esta computadora»).
4. El script detecta el visor y guarda la evidencia de **dispositivo reconocido** en `Docs/evidencia/dispositivo_reconocido.txt`. Después instala el APK y abre la app. Si no se abre sola, búscala en **Biblioteca → Orígenes desconocidos → Micromuseo del Ajolote**.
5. Haz el recorrido completo.

> La computadora ya tiene la regla USB para el Quest (`/etc/udev/rules.d/51-meta-quest.rules`). En otra computadora, el APK también se puede descargar desde la sección *Releases* del repositorio e instalar con `adb install -r MicromuseoAjolote.apk`.

## Grabar la evidencia (video de 1 a 2 minutos)
- **En el visor:** botón Meta → barra universal → **Cámara → Grabar video**. Se guarda en el visor; se baja con `adb pull /sdcard/Oculus/VideoShots/ .`
- Graba las dos versiones y muestra: instrucciones, las tres piezas, una selección repetida, el cierre y el reinicio.
- No muestres datos de la cuenta ni contraseñas.

## Qué anotar en la bitácora
- Si el texto se lee bien a esa distancia.
- Si el volumen es cómodo y si se distingue de dónde viene el sonido de cada pieza.
- Si apuntar a las piezas y botones es fácil.
- Cualquier mareo o incomodidad, y la mejora que hagas después.

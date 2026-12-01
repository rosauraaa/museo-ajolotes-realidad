#!/usr/bin/env bash
# Instala y abre el Micromuseo del Ajolote en un Meta Quest 2 conectado por USB-C.
# Uso:  ./instalar_en_quest.sh            (usa Unity/Builds/MicromuseoAjolote.apk)
#       ./instalar_en_quest.sh otra.apk
set -euo pipefail

cd "$(dirname "$0")"
APK="${1:-Unity/Builds/MicromuseoAjolote.apk}"
PAQUETE="com.antoniogc.micromuseoajolote"
ADB="$(command -v adb || echo "$HOME/Unity/Hub/Editor/6000.6.11f1/Editor/Data/PlaybackEngines/AndroidPlayer/SDK/platform-tools/adb")"
EVIDENCIA="Docs/evidencia"

if [ ! -f "$APK" ]; then
  echo "No encuentro $APK. Descárgalo de la sección Releases del repositorio o genera el APK en Unity."
  exit 1
fi

echo "1) Buscando el visor…  (si es la primera vez, ponte el visor y acepta «Permitir depuración USB»)"
"$ADB" start-server >/dev/null
for i in $(seq 1 60); do
  ESTADO="$("$ADB" devices | awk 'NR>1 && $2!="" {print $2; exit}')"
  [ "$ESTADO" = "device" ] && break
  [ "$ESTADO" = "unauthorized" ] && [ $((i % 5)) -eq 1 ] && echo "   El visor pide permiso: acepta la depuración USB dentro de los lentes."
  sleep 2
done
if [ "${ESTADO:-}" != "device" ]; then
  echo "No se detectó el visor. Revisa el cable USB-C de datos y que el modo desarrollador esté activo."
  exit 1
fi

# Evidencia de «dispositivo reconocido» para la entrega (sin datos de cuenta)
mkdir -p "$EVIDENCIA"
{
  echo "Fecha: $(date '+%Y-%m-%d %H:%M')"
  echo "\$ adb devices -l"
  "$ADB" devices -l
  echo "Modelo: $("$ADB" shell getprop ro.product.model | tr -d '\r')"
  echo "Android: $("$ADB" shell getprop ro.build.version.release | tr -d '\r')"
} | tee "$EVIDENCIA/dispositivo_reconocido.txt"

echo "2) Instalando $APK…"
"$ADB" install -r "$APK"

echo "3) Abriendo la aplicación en el visor…"
"$ADB" shell monkey -p "$PAQUETE" -c android.intent.category.LAUNCHER 1 >/dev/null 2>&1 || true

echo
echo "Listo. Ponte el visor: la app también aparece en Biblioteca → Orígenes desconocidos."
echo "Para grabar el video desde la computadora:  $ADB shell screenrecord /sdcard/micromuseo.mp4  (Ctrl+C para parar)"
echo "y luego:  $ADB pull /sdcard/micromuseo.mp4 $EVIDENCIA/"

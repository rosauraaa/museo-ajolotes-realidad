"""Genera las narraciones a partir de contenido.json con una voz neuronal (edge-tts, es-MX-DaliaNeural).

Uso:  python3 narrar.py <contenido.json> <carpeta_salida>     (requiere: pip install edge-tts, ffmpeg)
Salida: voz_<id>.ogg en mono, normalizado, listo para Web y Unity.
"""
import asyncio, json, os, subprocess, sys
import edge_tts

VOZ = "es-MX-DaliaNeural"
contenido = json.load(open(sys.argv[1], encoding="utf-8"))
out = sys.argv[2]
os.makedirs(out, exist_ok=True)

textos = {"bienvenida": contenido["bienvenida"]["texto"], "cierre": contenido["cierre"]["titulo"] + " " + contenido["cierre"]["texto"]}
for p in contenido["piezas"]:
    textos[p["id"]] = f'{p["titulo"]}. {p["subtitulo"]}. {p["texto"]}'


async def main():
    for clave, texto in textos.items():
        mp3 = os.path.join(out, f"voz_{clave}.mp3")
        await edge_tts.Communicate(texto.replace("«", "").replace("»", ""), VOZ, rate="-5%").save(mp3)
        ogg = mp3[:-4] + ".ogg"
        subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-i", mp3, "-ac", "1", "-af", "loudnorm=I=-18:TP=-2",
                        "-c:a", "libvorbis", "-q:a", "4", ogg], check=True)
        os.remove(mp3)
        dur = float(subprocess.run(["ffprobe", "-v", "error", "-show_entries", "format=duration", "-of", "csv=p=0", ogg],
                                   capture_output=True, text=True).stdout)
        print(f"[voz] {clave}: {dur:.1f} s")

asyncio.run(main())

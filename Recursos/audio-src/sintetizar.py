"""Sintetiza los sonidos del Micromuseo del Ajolote (todos originales, sin licencias externas).

Uso:  python3 sintetizar.py <carpeta_salida>
Genera WAV y los convierte a OGG Vorbis con ffmpeg.
Los efectos de objetos son mono (para audio espacial); el ambiente es estéreo y hace bucle.
"""
import os, subprocess, sys
import numpy as np
from scipy.io import wavfile
from scipy.signal import butter, sosfilt

SR = 44100
OUT = sys.argv[1] if len(sys.argv) > 1 else "audio"
os.makedirs(OUT, exist_ok=True)
rng = np.random.default_rng(7)


def t(dur):
    return np.arange(int(SR * dur)) / SR


def filtro(x, tipo, f):
    return sosfilt(butter(2, f, btype=tipo, fs=SR, output="sos"), x)


def env(n, ataque=0.005, caida=0.3):
    tt = np.arange(n) / SR
    e = np.minimum(1, tt / ataque) * np.exp(-tt / caida)
    return e


def marimba(f, dur=1.2, vol=1.0):
    tt = t(dur)
    x = (np.sin(2 * np.pi * f * tt) + 0.35 * np.sin(2 * np.pi * f * 4 * tt) * np.exp(-tt / 0.05)
         + 0.12 * np.sin(2 * np.pi * f * 10 * tt) * np.exp(-tt / 0.015))
    return vol * x * env(len(tt), 0.002, 0.35)


def burbuja(f0=500, dur=0.12, vol=0.6):
    tt = t(dur)
    f = f0 * (1 + 2.2 * tt / dur)  # las burbujas suben de tono
    fase = 2 * np.pi * np.cumsum(f) / SR
    return vol * np.sin(fase) * env(len(tt), 0.004, dur / 3)


def mezclar(dst, src, inicio):
    i = int(inicio * SR)
    n = min(len(src), len(dst) - i)
    dst[i:i + n] += src[:n]


def normalizar(x, pico=0.8):
    return x / (np.max(np.abs(x)) + 1e-9) * pico


def guardar(nombre, x, pico=0.8):
    x = normalizar(x, pico)
    wav = os.path.join(OUT, nombre + ".wav")
    wavfile.write(wav, SR, (x * 32767).astype(np.int16))
    ogg = os.path.join(OUT, nombre + ".ogg")
    subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-i", wav, "-c:a", "libvorbis", "-q:a", "5", ogg], check=True)
    print(f"[audio] {nombre}: {len(x) / SR:.1f} s, {'estéreo' if x.ndim == 2 else 'mono'}")


# --------------------------------------------- ambiente: canal de Xochimilco
def ambiente(dur=48.0):
    n = int(SR * dur)
    canales = []
    for c in range(2):
        ruido = rng.standard_normal(n)
        # corriente de agua: ruido filtrado con oleaje lento
        agua = filtro(filtro(ruido, "lowpass", 900), "highpass", 120)
        tt = np.arange(n) / SR
        ola = 0.55 + 0.25 * np.sin(2 * np.pi * tt / 8 + c) + 0.2 * np.sin(2 * np.pi * tt / 3.1 + 2 * c)
        x = agua * ola * 0.5
        # burbujas ocasionales
        for _ in range(int(dur * 1.2)):
            mezclar(x, burbuja(rng.uniform(350, 900), rng.uniform(0.06, 0.14), rng.uniform(0.05, 0.15)),
                    rng.uniform(0, dur - 0.3))
        canales.append(x)
    x = np.stack(canales, axis=1)
    # colchón armónico suave (acorde de Re mayor con 9ª, muy bajo)
    tt = np.arange(n) / SR
    pad = sum(np.sin(2 * np.pi * f * tt + i) for i, f in enumerate((146.83, 220.0, 293.66, 369.99, 329.63)))
    pad *= 0.5 + 0.5 * np.sin(2 * np.pi * tt / 12) ** 2
    pad = filtro(pad, "lowpass", 600)
    x += np.stack([pad, pad], axis=1) * 0.02
    # bucle sin cortes: el final se funde con el inicio
    fx = int(SR * 3)
    rampa = np.linspace(0, 1, fx)[:, None]
    x[:fx] = x[:fx] * rampa + x[-fx:] * (1 - rampa)
    return x[:-fx]


# ------------------------------------------------- respuesta de cada objeto
def sonido_ajolote():
    x = np.zeros(int(SR * 1.4))
    for i, (f, dt) in enumerate([(420, 0.0), (520, 0.12), (610, 0.22), (480, 0.36), (700, 0.48), (820, 0.6)]):
        mezclar(x, burbuja(f, 0.11 + 0.02 * (i % 2), 0.7), dt)
    mezclar(x, marimba(587.33, 0.9, 0.5), 0.75)  # re: "¡hola!"
    mezclar(x, marimba(880.0, 0.7, 0.4), 0.9)
    return x


def sonido_adn():
    # arpegio cristalino ascendente: la regeneración
    x = np.zeros(int(SR * 2.0))
    notas = [523.25, 659.25, 783.99, 1046.5, 1318.5, 1568.0]
    for i, f in enumerate(notas):
        tt = t(1.2)
        tono = (np.sin(2 * np.pi * f * tt) + 0.3 * np.sin(2 * np.pi * f * 2.76 * tt)) * env(len(tt), 0.003, 0.4)
        mezclar(x, tono * 0.6, i * 0.09)
    brillo = filtro(rng.standard_normal(len(x)), "highpass", 6000) * env(len(x), 0.4, 0.5) * 0.08
    return x + brillo


def sonido_trajinera():
    x = np.zeros(int(SR * 2.4))
    # chapoteo de remo
    ch = filtro(rng.standard_normal(int(SR * 0.5)), "bandpass", [300, 2500]) * env(int(SR * 0.5), 0.01, 0.12)
    mezclar(x, ch * 0.6, 0.0)
    # frase de marimba
    for f, dt in [(392.0, 0.3), (493.88, 0.48), (587.33, 0.66), (659.25, 0.84), (587.33, 1.02), (783.99, 1.2)]:
        mezclar(x, marimba(f, 1.0, 0.7), dt)
    return x


def sonido_cierre():
    x = np.zeros(int(SR * 3.6))
    frase = [(587.33, 0.0), (739.99, 0.16), (880.0, 0.32), (1174.66, 0.5), (880.0, 0.75), (1174.66, 0.92)]
    for f, dt in frase:
        mezclar(x, marimba(f, 1.4, 0.8), dt)
        mezclar(x, marimba(f / 2, 1.4, 0.3), dt)
    for f in (587.33, 739.99, 880.0, 1174.66):  # acorde final con trémolo
        for k in range(10):
            mezclar(x, marimba(f, 0.6, 0.25 * (1 - k / 10)), 1.3 + k * 0.08)
    return x


def sonido_clic():
    tt = t(0.08)
    return np.sin(2 * np.pi * 1200 * tt) * env(len(tt), 0.001, 0.015) + 0.3 * np.sin(2 * np.pi * 2400 * tt) * env(len(tt), 0.001, 0.008)


guardar("ambiente", ambiente(), 0.5)
guardar("ajolote", sonido_ajolote())
guardar("adn", sonido_adn())
guardar("trajinera", sonido_trajinera())
guardar("cierre", sonido_cierre())
guardar("clic", sonido_clic(), 0.5)

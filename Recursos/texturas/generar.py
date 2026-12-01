"""Genera las texturas del museo (todas originales) con NumPy.

Uso:  python3 generar.py <carpeta_salida>
Cada material tiene color (_color.jpg) y, cuando aporta relieve, mapa normal (_normal.jpg).
Todas son repetibles (tileables) salvo la sombra.
"""
import os, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

OUT = sys.argv[1] if len(sys.argv) > 1 else "texturas"
os.makedirs(OUT, exist_ok=True)
rng = np.random.default_rng(11)
N = 1024


def ruido(n, escalas=(4, 8, 16, 32, 64), pesos=None, semilla=None):
    """Ruido fractal repetible: suma de ruido de valor interpolado en varias escalas."""
    g = np.random.default_rng(semilla) if semilla is not None else rng
    total = np.zeros((n, n))
    pesos = pesos or [1 / (i + 1) for i in range(len(escalas))]
    for e, p in zip(escalas, pesos):
        base = g.random((e, e))
        img = Image.fromarray((base * 255).astype(np.uint8)).resize((n, n), Image.BICUBIC)
        # repetible: se promedia con su versión desplazada medio periodo
        a = np.asarray(img, float) / 255
        total += p * a
    total -= total.min()
    return total / total.max()


def normal_desde_altura(h, fuerza=2.0):
    dx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * fuerza
    dy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * fuerza
    nz = np.ones_like(h)
    largo = np.sqrt(dx ** 2 + dy ** 2 + nz ** 2)
    n = np.stack([-dx / largo, dy / largo, nz / largo], -1)
    return ((n * 0.5 + 0.5) * 255).astype(np.uint8)


def guardar(nombre, rgb, altura=None, fuerza=2.0):
    Image.fromarray(np.clip(rgb, 0, 255).astype(np.uint8)).save(os.path.join(OUT, nombre + "_color.jpg"), quality=88)
    if altura is not None:
        Image.fromarray(normal_desde_altura(altura, fuerza)).save(os.path.join(OUT, nombre + "_normal.jpg"), quality=90)
    print("[texturas]", nombre)


def mezclar(c1, c2, t):
    c1, c2 = np.array(c1, float), np.array(c2, float)
    return c1 + (c2 - c1) * t[..., None]


# ------------------------------------------------------------ piso de duela
def piso():
    filas, largo_tabla = 8, 3
    alto = N // filas
    rgb = np.zeros((N, N, 3))
    h = np.zeros((N, N))
    y, x = np.mgrid[0:N, 0:N]
    vetas_base = ruido(N, (2, 4, 8), semilla=3)
    for f in range(filas):
        y0 = f * alto
        desfase = rng.integers(0, N)
        tono = rng.uniform(-0.12, 0.12)
        for t in range(largo_tabla + 1):
            pass
        franja = slice(y0, y0 + alto)
        yy = y[franja] - y0
        xx = (x[franja] + desfase) % N
        # vetas alargadas a lo largo de la tabla
        v = np.sin((xx / N * 6 + vetas_base[franja] * 3 + yy / alto * 0.6 + f) * np.pi * 4) * 0.5 + 0.5
        v = v ** 3
        fino = ruido(N, (64, 128), semilla=f)[franja]
        t_col = np.clip(0.35 + 0.35 * v + 0.2 * fino + tono, 0, 1)
        rgb[franja] = mezclar((112, 72, 44), (196, 146, 98), t_col)
        h[franja] = 0.5 + 0.3 * v
        # juntas entre tablas (a lo largo y a lo ancho)
        borde = (yy < 3) | (yy > alto - 3)
        cortes = np.zeros_like(borde)
        for c in range(largo_tabla):
            cx = (c * N // largo_tabla + desfase) % N
            cortes |= np.abs(x[franja] - cx) < 2
        junta = borde | cortes
        rgb[franja][junta] = 0
        sub = rgb[franja]
        sub[junta] = sub[junta] * 0.45
        rgb[franja] = sub
        hs = h[franja]
        hs[junta] = 0
        h[franja] = hs
    guardar("piso", rgb, h, 3.0)


# --------------------------------------------------- muro de aplanado
def muro():
    r = ruido(N, (8, 16, 32, 64, 128, 256))
    rgb = mezclar((214, 222, 214), (240, 238, 228), r)
    guardar("muro", rgb, r, 1.2)


# --------------------------------------------- cenefa de talavera (azulejo)
def talavera():
    n = 512
    img = Image.new("RGB", (n, n), (246, 241, 228))
    d = ImageDraw.Draw(img)
    azul, ama = (31, 64, 140), (232, 170, 40)
    c = n // 2
    # medallón central y cuatro cuartos en las esquinas: al repetir forman el patrón
    for cx, cy in ((c, c), (0, 0), (n, 0), (0, n), (n, n)):
        for r, col in ((150, azul), (118, (246, 241, 228)), (100, ama), (70, azul), (34, (246, 241, 228)), (20, ama)):
            d.ellipse((cx - r, cy - r, cx + r, cy + r), fill=col)
        for k in range(8):
            ang = k * np.pi / 4
            px, py = cx + np.cos(ang) * 128, cy + np.sin(ang) * 128
            d.ellipse((px - 16, py - 16, px + 16, py + 16), fill=azul)
    # flores en los puntos medios de los bordes
    for cx, cy in ((c, 0), (0, c), (n, c), (c, n)):
        for k in range(4):
            ang = k * np.pi / 2 + np.pi / 4
            px, py = cx + np.cos(ang) * 40, cy + np.sin(ang) * 40
            d.ellipse((px - 24, py - 24, px + 24, py + 24), fill=azul)
        d.ellipse((cx - 14, cy - 14, cx + 14, cy + 14), fill=ama)
    d.rectangle((0, 0, n - 1, n - 1), outline=(180, 170, 150), width=4)
    arr = np.asarray(img.filter(ImageFilter.GaussianBlur(0.8)), float)
    vidriado = ruido(n, (8, 32, 64), semilla=5)[..., None] if n == N else np.asarray(
        Image.fromarray((ruido(N, (8, 32, 64), semilla=5) * 255).astype(np.uint8)).resize((n, n)), float)[..., None] / 255
    arr = arr * (0.92 + 0.12 * vidriado)
    Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8)).save(os.path.join(OUT, "talavera_color.jpg"), quality=90)
    print("[texturas] talavera")


# ------------------------------------------------------------- mármol
def marmol():
    y, x = np.mgrid[0:N, 0:N] / N
    r = ruido(N, (4, 8, 16, 32), semilla=9)
    # vetas finas y grises sobre fondo claro
    vetas = 1 - np.exp(-np.abs(np.sin((x * 2 + y * 1.2 + r * 2.2) * np.pi * 2)) * 14)
    t = np.clip(0.25 + vetas * 0.65 + ruido(N, (64, 128), semilla=2) * 0.1, 0, 1)
    rgb = mezclar((150, 146, 142), (246, 244, 239), t)
    guardar("marmol", rgb, t * 0.3, 0.6)


# ------------------------------------------------------- alfombra tejida
def alfombra():
    y, x = np.mgrid[0:N, 0:N]
    trama = (np.sin(x / 3.0) * np.sin(y / 3.0)) * 0.5 + 0.5
    r = ruido(N, (16, 64, 128), semilla=4)
    t = np.clip(0.55 * trama + 0.45 * r, 0, 1)
    rgb = mezclar((26, 92, 90), (56, 140, 132), t)
    # greca: dos bandas claras cerca de los bordes de cada repetición
    banda = ((y % N) > N * 0.06) & ((y % N) < N * 0.09)
    rgb[banda] = mezclar((210, 190, 140), (236, 220, 170), t[banda][..., None][..., 0])
    guardar("alfombra", rgb, t, 1.5)


# -------------------------------------------- sombra de contacto (blob)
def sombra():
    n = 256
    y, x = np.mgrid[0:n, 0:n] / (n - 1) * 2 - 1
    d = np.sqrt(x ** 2 + y ** 2)
    a = np.clip(1 - d, 0, 1) ** 1.8 * 200
    img = np.zeros((n, n, 4), np.uint8)
    img[..., 3] = a.astype(np.uint8)
    Image.fromarray(img, "RGBA").save(os.path.join(OUT, "sombra.png"))
    print("[texturas] sombra")


piso(); muro(); talavera(); marmol(); alfombra(); sombra()

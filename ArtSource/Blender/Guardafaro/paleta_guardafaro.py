# Faro a la Deriva - Guardafaro: celdas comunes de las 4 paletas (Guardafaro_Paleta_P*.png, 64x64, celdas de 16 px).
#
# Uso (Python con Pillow, desde la raiz del repositorio):  python ArtSource/Blender/Guardafaro/paleta_guardafaro.py
# Escribe las celdas 2-9 (iguales en las cuatro variantes) y deja magenta las libres (10-15). No toca las celdas
# 0 (abrigo) y 1 (sombrero): son las que cambian por jugador. Colores segun docs/design/style.md (sin amarillo,
# cian, azul oscuro ni gris oscuro).

import os
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
TEX = os.path.join(HERE, "..", "..", "..", "Assets", "_Game", "Art", "Characters", "Guardafaro", "Textures")
IDS = ["P1_Rojo", "P2_Verde", "P3_Violeta", "P4_Hueso"]
COMMON = {
    2: "#3B3F47",   # pantalon, suelas, ojos
    3: "#4A3528",   # cuero: botas, cinturon, cinta del sombrero, tapa del morral, boca
    4: "#8F7650",   # laton: hebillas, botones, insignia, llave
    5: "#C68E6A",   # piel
    6: "#3A2A21",   # pelo, cejas y barba
    7: "#7A5236",   # cuero claro: morral y cordones
    8: "#CDBB9A",   # lana cruda: bufanda
    9: "#A8714F",   # piel en sombra: concha de las orejas
}
FREE = "#FF00FF"


def rgb(h):
    h = h.lstrip("#")
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4)) + (255,)


for vid in IDS:
    path = os.path.join(TEX, "Guardafaro_Paleta_%s.png" % vid)
    im = Image.open(path).convert("RGBA")
    for c in range(2, 16):
        col = rgb(COMMON.get(c, FREE))
        x0, y0 = (c % 4) * 16, (c // 4) * 16
        for y in range(y0, y0 + 16):
            for x in range(x0, x0 + 16):
                im.putpixel((x, y), col)
    im.save(path)
    print(vid, ["#%02X%02X%02X" % im.getpixel(((c % 4) * 16 + 8, (c // 4) * 16 + 8))[:3] for c in range(16)])

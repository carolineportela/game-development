"""
Gerador de sprites pixel-art do jogo Sugar Rush Girl.
Todos os sprites são ORIGINAIS, desenhados por código (PIL), 32 pixels por unidade.
Uso: python gen_sprites.py <pasta_destino>
"""
import os
import sys
import math
import random
from PIL import Image, ImageDraw

OUT = sys.argv[1] if len(sys.argv) > 1 else "out"

# ---------------- Paleta ----------------
OUTLINE = (74, 36, 72, 255)
SKIN = (255, 218, 192, 255)
HAIR = (128, 72, 54, 255)
HAIR_L = (164, 100, 72, 255)
BOW = (255, 84, 158, 255)
BOW_L = (255, 150, 200, 255)
DRESS = (255, 138, 198, 255)
DRESS_D = (226, 96, 164, 255)
WHITE = (255, 255, 255, 255)
EYE = (52, 30, 56, 255)
BLUSH = (255, 150, 170, 255)
SHOE = (150, 62, 124, 255)
CHOC = (120, 66, 46, 255)
CHOC_D = (92, 48, 34, 255)
CHOC_L = (150, 88, 60, 255)
FROST = (255, 160, 205, 255)
FROST_L = (255, 205, 230, 255)
YELLOW = (255, 214, 64, 255)
YELLOW_L = (255, 244, 170, 255)
ORANGE = (240, 150, 40, 255)
PURPLE = (160, 92, 230, 255)
PURPLE_L = (210, 170, 255, 255)
PURPLE_D = (110, 56, 170, 255)
RED = (235, 64, 90, 255)
RED_L = (255, 140, 150, 255)
MINT = (120, 220, 190, 255)
CLEAR = (0, 0, 0, 0)


def new(w=32, h=32):
    return Image.new("RGBA", (w, h), CLEAR)


def add_outline(img, color=OUTLINE):
    """Desenha um contorno de 1px em volta de tudo que não é transparente."""
    w, h = img.size
    src = img.load()
    out = img.copy()
    dst = out.load()
    for y in range(h):
        for x in range(w):
            if src[x, y][3] != 0:
                continue
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                nx, ny = x + dx, y + dy
                if 0 <= nx < w and 0 <= ny < h and src[nx, ny][3] != 0 and src[nx, ny] != color:
                    dst[x, y] = color
                    break
    return out


def save(img, name):
    path = os.path.join(OUT, name)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    img.save(path)


def save_anim(frames, name):
    """Salva cada frame da animação como um PNG separado: nome_0.png, nome_1.png..."""
    base = name[:-4]
    for i, f in enumerate(frames):
        save(f, f"{base}_{i}.png")


def strip(frames):
    """Junta frames lado a lado numa sprite sheet horizontal."""
    w, h = frames[0].size
    sheet = Image.new("RGBA", (w * len(frames), h), CLEAR)
    for i, f in enumerate(frames):
        sheet.paste(f, (i * w, 0))
    return sheet


# ---------------- Personagem: a garotinha ----------------
def girl(legs=(0, 0), arms="down", bob=0, eyes="open", leg_lift=(0, 0), tint=None):
    """
    legs: deslocamento horizontal (esq, dir) das pernas
    leg_lift: quanto cada perna sobe (pixels)
    arms: down | swing_a | swing_b | up | out | climb_a | climb_b
    bob: deslocamento vertical do corpo (respiração)
    """
    img = new()
    d = ImageDraw.Draw(img)
    b = bob

    # pernas
    for i, (lx, lift) in enumerate(zip(legs, leg_lift)):
        x = (13 if i == 0 else 17) + lx
        d.rectangle([x, 26 - lift, x + 1, 28 - lift], fill=SKIN)
        d.rectangle([x - 1 + (0 if i == 0 else 1), 29 - lift, x + 1 + (0 if i == 0 else 1), 30 - lift], fill=SHOE)

    # braços
    def arm(x0, y0, x1, y1):
        d.rectangle([x0, y0, x1, y1], fill=SKIN)

    if arms == "down":
        arm(10, 18 + b, 11, 23 + b); arm(20, 18 + b, 21, 23 + b)
    elif arms == "swing_a":
        arm(9, 18 + b, 10, 22 + b); arm(21, 19 + b, 22, 23 + b)
    elif arms == "swing_b":
        arm(9, 19 + b, 10, 23 + b); arm(21, 18 + b, 22, 22 + b)
    elif arms == "up":
        arm(9, 12 + b, 10, 18 + b); arm(21, 12 + b, 22, 18 + b)
    elif arms == "out":
        arm(6, 17 + b, 10, 18 + b); arm(21, 17 + b, 25, 18 + b)
    elif arms == "climb_a":
        arm(9, 11 + b, 10, 18 + b); arm(21, 17 + b, 22, 22 + b)
    elif arms == "climb_b":
        arm(9, 17 + b, 10, 22 + b); arm(21, 11 + b, 22, 18 + b)

    # vestido (trapézio) com babado
    d.polygon([(12, 17 + b), (19, 17 + b), (23, 26), (8, 26)], fill=DRESS)
    d.line([(9, 25), (22, 25)], fill=DRESS_D)
    for x in range(9, 23, 2):
        d.point((x, 26), fill=WHITE)
    d.rectangle([14, 17 + b, 17, 18 + b], fill=WHITE)  # golinha
    d.point((15, 21 + b), fill=BOW_L); d.point((16, 22 + b), fill=BOW_L)

    # cabelo + maria-chiquinhas
    d.ellipse([3, 6 + b, 9, 15 + b], fill=HAIR)
    d.ellipse([22, 6 + b, 28, 15 + b], fill=HAIR)
    d.point((5, 8 + b), fill=HAIR_L); d.point((24, 8 + b), fill=HAIR_L)
    d.ellipse([8, 2 + b, 23, 17 + b], fill=HAIR)
    # rosto
    d.ellipse([10, 6 + b, 21, 17 + b], fill=SKIN)
    d.rectangle([10, 5 + b, 21, 8 + b], fill=HAIR)  # franja
    d.point((12, 9 + b), fill=HAIR); d.point((16, 9 + b), fill=HAIR); d.point((19, 9 + b), fill=HAIR)
    d.point((11, 4 + b), fill=HAIR_L); d.point((12, 4 + b), fill=HAIR_L)

    # olhos
    if eyes == "open":
        for ex in (13, 18):
            d.rectangle([ex, 11 + b, ex, 13 + b], fill=EYE)
            d.point((ex, 11 + b), fill=WHITE)
    elif eyes == "closed":
        for ex in (13, 18):
            d.line([(ex - 1, 12 + b), (ex + 1, 12 + b)], fill=EYE)
    elif eyes == "hurt":
        for ex in (13, 18):
            d.point((ex - 1, 11 + b), fill=EYE); d.point((ex + 1, 13 + b), fill=EYE)
            d.point((ex, 12 + b), fill=EYE)
            d.point((ex + 1, 11 + b), fill=EYE); d.point((ex - 1, 13 + b), fill=EYE)
    d.point((12, 14 + b), fill=BLUSH); d.point((19, 14 + b), fill=BLUSH)
    d.point((15, 15 + b), fill=EYE); d.point((16, 15 + b), fill=EYE)  # boquinha

    # laço gigante no topo
    d.polygon([(10, 0 + b), (15, 3 + b), (10, 6 + b)], fill=BOW)
    d.polygon([(21, 0 + b), (16, 3 + b), (21, 6 + b)], fill=BOW)
    d.rectangle([14, 2 + b, 17, 4 + b], fill=BOW_L)
    d.point((11, 2 + b), fill=BOW_L); d.point((20, 2 + b), fill=BOW_L)

    img = add_outline(img)
    if tint:
        px = img.load()
        for y in range(32):
            for x in range(32):
                r, g, bl, a = px[x, y]
                if a:
                    px[x, y] = (min(255, (r + tint[0]) // 2), min(255, (g + tint[1]) // 2), min(255, (bl + tint[2]) // 2), a)
    return img


def make_player():
    frames = {
        "idle": [girl(), girl(bob=1), girl(), girl(eyes="closed")],
        "run": [
            girl(legs=(-2, 2), leg_lift=(0, 1), arms="swing_a"),
            girl(legs=(0, 0), leg_lift=(1, 0), arms="down", bob=1),
            girl(legs=(2, -2), leg_lift=(1, 0), arms="swing_b"),
            girl(legs=(0, 0), leg_lift=(0, 1), arms="down", bob=1),
        ],
        "jump": [girl(legs=(-1, 1), leg_lift=(2, 2), arms="up")],
        "fall": [girl(legs=(-2, 2), leg_lift=(0, 0), arms="out")],
        "climb": [
            girl(arms="climb_a", leg_lift=(2, 0)),
            girl(arms="climb_b", leg_lift=(0, 2)),
        ],
        "hurt": [girl(eyes="hurt", arms="out", tint=(255, 80, 80)), girl(eyes="hurt", arms="out")],
    }
    for name, fr in frames.items():
        save_anim(fr, f"Player/player_{name}.png")


# ---------------- Inimigos ----------------
def cupcake(step=0, squash=False):
    img = new()
    d = ImageDraw.Draw(img)
    if squash:
        d.polygon([(7, 24), (24, 24), (22, 30), (9, 30)], fill=CHOC_L)
        for x in range(9, 23, 3):
            d.line([(x, 25), (x, 29)], fill=CHOC)
        d.ellipse([5, 19, 26, 26], fill=FROST)
        d.line([(11, 22), (13, 22)], fill=EYE); d.line([(18, 22), (20, 22)], fill=EYE)
        return add_outline(img)
    # pézinhos
    d.rectangle([10 + step, 29, 12 + step, 30], fill=CHOC_D)
    d.rectangle([19 - step, 29, 21 - step, 30], fill=CHOC_D)
    # forminha listrada
    d.polygon([(7, 17), (24, 17), (22, 28), (9, 28)], fill=CHOC_L)
    for x in range(9, 24, 3):
        d.line([(x, 18), (x - (1 if x < 16 else -1), 27)], fill=CHOC)
    # cobertura em camadas
    d.ellipse([5, 11, 26, 20], fill=FROST)
    d.ellipse([8, 6, 23, 15], fill=FROST)
    d.ellipse([11, 3, 20, 10], fill=FROST_L)
    # granulado
    for (sx, sy, c) in ((9, 15, YELLOW), (14, 12, MINT), (20, 14, PURPLE), (23, 17, YELLOW), (17, 9, MINT)):
        d.point((sx, sy), fill=c)
    # cereja
    d.ellipse([14, 0, 18, 4], fill=RED)
    d.point((15, 1), fill=RED_L)
    # olhos bravos
    d.line([(10, 13), (13, 15)], fill=EYE); d.line([(21, 13), (18, 15)], fill=EYE)
    d.rectangle([11, 16, 12, 18], fill=EYE); d.rectangle([19, 16, 20, 18], fill=EYE)
    d.line([(13, 23), (18, 23)], fill=EYE)
    d.point((13, 22), fill=EYE); d.point((18, 22), fill=EYE)
    return add_outline(img)


GHOST = (236, 190, 255, 230)
GHOST_L = (250, 232, 255, 240)


def ghost(phase=0, bob=0):
    img = new()
    d = ImageDraw.Draw(img)
    y = bob
    d.ellipse([5, 3 + y, 26, 24 + y], fill=GHOST)
    d.rectangle([5, 13 + y, 26, 25 + y], fill=GHOST)
    # barra ondulada
    for i in range(4):
        x = 5 + i * 6 + (3 if phase else 0)
        if x + 5 <= 31:
            d.pieslice([x, 22 + y, x + 5, 29 + y], 0, 180, fill=GHOST)
    d.ellipse([8, 6 + y, 13, 10 + y], fill=GHOST_L)
    # rostinho
    d.ellipse([10, 12 + y, 13, 16 + y], fill=EYE); d.ellipse([18, 12 + y, 21, 16 + y], fill=EYE)
    d.point((11, 13 + y), fill=WHITE); d.point((19, 13 + y), fill=WHITE)
    d.point((9, 17 + y), fill=BLUSH); d.point((22, 17 + y), fill=BLUSH)
    d.ellipse([14, 17 + y, 17, 20 + y], fill=(150, 60, 120, 255))
    return add_outline(img, (120, 70, 150, 255))


def make_enemies():
    save_anim(([cupcake(0), cupcake(1)]), "Enemies/cupcake_walk.png")
    save(cupcake(squash=True), "Enemies/cupcake_squash.png")
    save_anim(([ghost(0, 0), ghost(1, 1), ghost(0, 2), ghost(1, 1)]), "Enemies/ghost_float.png")


# ---------------- Coletáveis (16x16) ----------------
def star_points(cx, cy, r1, r2, sx=1.0):
    pts = []
    for i in range(10):
        ang = -math.pi / 2 + i * math.pi / 5
        r = r1 if i % 2 == 0 else r2
        pts.append((cx + math.cos(ang) * r * sx, cy + math.sin(ang) * r))
    return pts


def star(sx=1.0):
    img = new(16, 16)
    d = ImageDraw.Draw(img)
    d.polygon(star_points(7.5, 8, 7, 3.2, sx), fill=YELLOW)
    if sx > 0.5:
        d.polygon(star_points(7.5, 8, 3.5, 1.6, sx), fill=YELLOW_L)
    return add_outline(img, ORANGE)


def heart(big=True):
    img = new(16, 16)
    d = ImageDraw.Draw(img)
    s = 0 if big else 1
    d.ellipse([1 + s, 2 + s, 8, 9], fill=RED)
    d.ellipse([7, 2 + s, 14 - s, 9], fill=RED)
    d.polygon([(1 + s, 6), (14 - s, 6), (7.5, 14 - s)], fill=RED)
    d.point((4, 4 + s), fill=RED_L); d.point((5, 4 + s), fill=RED_L); d.point((4, 5 + s), fill=RED_L)
    return add_outline(img, (130, 20, 50, 255))


def gem(shine=0):
    img = new(16, 16)
    d = ImageDraw.Draw(img)
    d.polygon([(3, 5), (6, 2), (10, 2), (13, 5), (8, 14)], fill=PURPLE)
    d.polygon([(3, 5), (13, 5), (8, 14)], fill=PURPLE_D)
    d.polygon([(6, 5), (10, 5), (8, 12)], fill=PURPLE)
    d.line([(6, 3), (9, 3)], fill=PURPLE_L)
    if shine:
        d.point((5, 4), fill=WHITE); d.point((11, 7), fill=WHITE); d.point((11, 6), fill=PURPLE_L)
    return add_outline(img, (70, 30, 110, 255))


def magic_bow(phase=0):
    """Power-up: Laço Mágico (libera o pulo duplo)."""
    img = new(16, 16)
    d = ImageDraw.Draw(img)
    c = BOW if phase == 0 else BOW_L
    d.polygon([(1, 3), (7, 7), (1, 12)], fill=c)
    d.polygon([(14, 3), (8, 7), (14, 12)], fill=c)
    d.rectangle([6, 6, 9, 9], fill=YELLOW)
    d.point((3, 6), fill=WHITE); d.point((12, 6), fill=WHITE)
    return add_outline(img)


def sparkle(size=8):
    img = new(size, size)
    d = ImageDraw.Draw(img)
    c = size // 2
    d.line([(c, 0), (c, size - 1)], fill=WHITE)
    d.line([(0, c), (size - 1, c)], fill=WHITE)
    d.point((c, c), fill=YELLOW_L)
    return img


def make_collectibles():
    save_anim(([star(1.0), star(0.6), star(0.15), star(0.6)]), "Collectibles/star_spin.png")
    save_anim(([heart(True), heart(False)]), "Collectibles/heart_pulse.png")
    save_anim(([gem(0), gem(1)]), "Collectibles/gem_shine.png")
    save_anim(([magic_bow(0), magic_bow(1)]), "Collectibles/magicbow.png")
    save(sparkle(), "FX/sparkle.png")
    # poeira de aterrissagem
    dust = new(8, 8)
    ImageDraw.Draw(dust).ellipse([1, 1, 6, 6], fill=(255, 240, 250, 200))
    save(dust, "FX/dust.png")


# ---------------- Tiles e objetos do cenário ----------------
rnd = random.Random(7)


def ground_fill():
    img = new()
    d = ImageDraw.Draw(img)
    d.rectangle([0, 0, 31, 31], fill=CHOC)
    for _ in range(14):
        x, y = rnd.randint(1, 30), rnd.randint(1, 30)
        d.point((x, y), fill=CHOC_D)
    for x, y, c in ((5, 6, FROST), (20, 10, MINT), (12, 22, YELLOW), (26, 25, FROST_L), (8, 15, PURPLE_L)):
        d.line([(x, y), (x + 2, y + 1)], fill=c)
    d.line([(0, 31), (31, 31)], fill=CHOC_D)
    return img


def ground_top():
    img = ground_fill()
    d = ImageDraw.Draw(img)
    d.rectangle([0, 0, 31, 7], fill=FROST)
    d.line([(0, 1), (31, 1)], fill=FROST_L)
    # gotas de cobertura escorrendo
    for x, h in ((3, 11), (10, 9), (17, 13), (25, 10)):
        d.rectangle([x, 7, x + 3, h], fill=FROST)
        d.ellipse([x, h - 2, x + 3, h + 1], fill=FROST)
    d.point((6, 3), fill=WHITE); d.point((21, 4), fill=WHITE)
    d.line([(0, 0), (31, 0)], fill=(214, 96, 160, 255))
    return img


def cookie_platform():
    img = new()
    d = ImageDraw.Draw(img)
    d.rectangle([0, 2, 31, 13], fill=(226, 170, 100, 255))
    d.line([(0, 2), (31, 2)], fill=(250, 210, 150, 255))
    d.line([(0, 13), (31, 13)], fill=(170, 110, 60, 255))
    for x in (5, 15, 25):
        d.point((x, 7), fill=(170, 110, 60, 255)); d.point((x + 1, 8), fill=(170, 110, 60, 255))
    d.rectangle([0, 0, 31, 1], fill=WHITE)
    return img


def ladder():
    img = new()
    d = ImageDraw.Draw(img)
    for x in (6, 23):  # trilhos de bengala doce
        d.rectangle([x, 0, x + 3, 31], fill=WHITE)
        for y in range(-4, 32, 8):
            d.polygon([(x, y), (x + 3, y + 3), (x + 3, y + 6), (x, y + 3)], fill=RED)
    for y in (5, 15, 25):  # degraus
        d.rectangle([10, y, 22, y + 2], fill=(255, 190, 120, 255))
        d.line([(10, y), (22, y)], fill=YELLOW_L)
    return img


def spikes():
    img = new()
    d = ImageDraw.Draw(img)
    cols = [(170, 230, 255, 255), (220, 190, 255, 255)]
    for i in range(4):
        x = i * 8
        d.polygon([(x, 31), (x + 4, 16), (x + 7, 31)], fill=cols[i % 2])
        d.line([(x + 4, 17), (x + 4, 29)], fill=WHITE)
    return add_outline(img, (90, 80, 150, 255))


def jelly(squash=0):
    img = new()
    d = ImageDraw.Draw(img)
    top = 16 + squash
    d.rounded_rectangle([2, top, 29, 31], radius=6, fill=(110, 230, 140, 230))
    d.line([(6, top + 2), (12, top + 2)], fill=(220, 255, 230, 255))
    d.point((10, top + 7), fill=EYE); d.point((21, top + 7), fill=EYE)
    d.line([(14, top + 9), (17, top + 9)], fill=EYE)
    return add_outline(img, (40, 130, 70, 255))


def moving_platform():
    img = new(96, 16)
    d = ImageDraw.Draw(img)
    d.rounded_rectangle([0, 1, 95, 15], radius=7, fill=(255, 250, 252, 255))
    d.line([(6, 3), (89, 3)], fill=WHITE)
    d.line([(6, 13), (89, 13)], fill=(230, 205, 225, 255))
    for x in (16, 48, 80):  # listrinhas de marshmallow torcido
        d.line([(x - 4, 4), (x + 4, 12)], fill=FROST)
    return add_outline(img, (200, 140, 190, 255))


def lollipop_goal():
    img = new(32, 64)
    d = ImageDraw.Draw(img)
    d.rectangle([14, 26, 17, 63], fill=WHITE)
    d.ellipse([2, 0, 29, 27], fill=FROST)
    for r, c in ((11, YELLOW), (8, MINT), (5, BOW), (2, WHITE)):
        d.ellipse([15.5 - r, 13.5 - r, 15.5 + r, 13.5 + r], outline=c, width=2)
    return add_outline(img)


def checkpoint(active):
    img = new(32, 32)
    d = ImageDraw.Draw(img)
    d.rectangle([7, 4, 8, 31], fill=WHITE)
    c = BOW if active else (170, 160, 175, 255)
    d.polygon([(9, 4), (26, 9), (9, 15)], fill=c)
    d.ellipse([5, 1, 10, 6], fill=YELLOW if active else (200, 200, 200, 255))
    return add_outline(img)


def make_tiles():
    save(ground_top(), "Tiles/ground_top.png")
    save(ground_fill(), "Tiles/ground_fill.png")
    save(cookie_platform(), "Tiles/cookie_platform.png")
    save(ladder(), "Tiles/ladder.png")
    save(spikes(), "Tiles/spikes.png")
    save_anim(([jelly(0), jelly(6)]), "Props/jelly.png")
    save(moving_platform(), "Props/marshmallow_platform.png")
    save(lollipop_goal(), "Props/lollipop_goal.png")
    save_anim(([checkpoint(False), checkpoint(True)]), "Props/checkpoint.png")


# ---------------- Fundo (parallax) ----------------
def lerp(a, b, t):
    return tuple(int(a[i] + (b[i] - a[i]) * t) for i in range(4))


def background():
    w, h = 640, 360
    sky = Image.new("RGBA", (w, h))
    px = sky.load()
    top, bottom = (196, 170, 255, 255), (255, 206, 232, 255)
    for y in range(h):
        c = lerp(top, bottom, y / (h - 1))
        for x in range(w):
            px[x, y] = c
    d = ImageDraw.Draw(sky)
    r2 = random.Random(3)
    for _ in range(40):  # estrelinhas
        x, y = r2.randint(0, w), r2.randint(0, 140)
        d.point((x, y), fill=(255, 255, 255, 200))
    d.ellipse([470, 40, 540, 110], fill=(255, 246, 200, 255))  # sol amanteigado
    save(sky, "Background/bg_sky.png")

    # nuvens de algodão doce (camada do meio, repetível na horizontal)
    clouds = Image.new("RGBA", (w, h), CLEAR)
    d = ImageDraw.Draw(clouds)
    for cx, cy, s in ((60, 90, 1.0), (250, 60, 0.8), (420, 120, 1.1), (590, 70, 0.7)):
        for ox, oy, r in ((0, 0, 22), (24, -8, 26), (50, 0, 20), (22, 8, 22)):
            rr = r * s
            d.ellipse([cx + ox * s - rr, cy + oy * s - rr, cx + ox * s + rr, cy + oy * s + rr], fill=(255, 236, 248, 235))
    save(clouds, "Background/bg_clouds.png")

    # colinas de doces (camada da frente, repetível)
    hills = Image.new("RGBA", (w, h), CLEAR)
    d = ImageDraw.Draw(hills)
    for i, (cx, r, col) in enumerate(((80, 150, (240, 150, 200, 255)), (300, 190, (220, 140, 230, 255)),
                                      (520, 160, (240, 150, 200, 255)), (720, 150, (240, 150, 200, 255)))):
        d.ellipse([cx - r, 300 - r * 0.7, cx + r, 300 + r * 0.7 + 200], fill=col)
    d.rectangle([0, 300, w, h], fill=(220, 140, 210, 255))
    # pirulitos e bengalas ao fundo
    for x in (150, 380, 600):
        d.rectangle([x - 2, 200, x + 2, 300], fill=(255, 255, 255, 255))
        d.ellipse([x - 22, 165, x + 22, 209], fill=(255, 200, 120, 255))
        d.ellipse([x - 14, 173, x + 14, 201], fill=(255, 120, 170, 255))
        d.ellipse([x - 6, 181, x + 6, 193], fill=(255, 255, 255, 255))
    save(hills, "Background/bg_hills.png")


# ---------------- UI ----------------
def ui_button():
    img = new(48, 48)
    d = ImageDraw.Draw(img)
    d.rounded_rectangle([0, 2, 47, 47], radius=14, fill=(200, 80, 150, 255))
    d.rounded_rectangle([0, 0, 47, 43], radius=14, fill=(255, 130, 190, 255))
    d.rounded_rectangle([4, 3, 43, 12], radius=5, fill=(255, 180, 215, 255))
    save(img, "UI/ui_button.png")
    panel = new(48, 48)
    d = ImageDraw.Draw(panel)
    d.rounded_rectangle([0, 0, 47, 47], radius=16, fill=(255, 245, 250, 240))
    d.rounded_rectangle([3, 3, 44, 44], radius=13, outline=(255, 150, 200, 255), width=3)
    save(panel, "UI/ui_panel.png")


def logo_girl():
    """Versão grande da personagem para o menu (escala 6x, sem suavização)."""
    g = girl()
    save(g.resize((192, 192), Image.NEAREST), "UI/menu_girl.png")


if __name__ == "__main__":
    make_player()
    make_enemies()
    make_collectibles()
    make_tiles()
    background()
    ui_button()
    logo_girl()
    print("Sprites gerados em", OUT)

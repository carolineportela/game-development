"""
Gera os mapas ASCII das fases do Sugar Rush Girl (Assets/Levels/levelN.txt).
O script de editor (GameBuilder.cs) lê esses mapas e monta as cenas com Tilemaps e Prefabs.

Legenda:
  #  chão de bolo (solid)          =  plataforma de biscoito (one-way)
  H  escada de bengala doce         ^  cristais de açúcar (espinhos)
  *  estrela (+10)                  g  gema roxa (+50)
  h  coração (+1 vida)              D  Laço Mágico (libera pulo duplo)
  c  cupcake malvado (pisável)      o  fantasminha (não pisável)
  J  gelatina que quica             M  plataforma móvel horizontal (5 tiles)
  V  plataforma móvel vertical (6 tiles)
  C  checkpoint                     G  pirulito gigante (fim da fase)
  P  início da personagem           .  vazio
Coordenadas: x cresce para a direita, y cresce para cima (y=0 é a linha de baixo).
"""
import os
import sys

OUT = sys.argv[1] if len(sys.argv) > 1 else "levels"
H = 16


class Level:
    def __init__(self, width):
        self.w = width
        self.g = [["." for _ in range(width)] for _ in range(H)]

    def put(self, x, y, ch):
        assert 0 <= x < self.w and 0 <= y < H, (x, y, ch)
        if ch != "#" and self.g[y][x] == "#":
            raise ValueError(f"'{ch}' em cima de chão sólido em ({x},{y})")
        self.g[y][x] = ch

    def ground(self, x0, x1, top):
        """Chão sólido de y=0 até y=top (a superfície onde se pisa fica em top+1)."""
        for x in range(x0, x1 + 1):
            for y in range(0, top + 1):
                self.g[y][x] = "#"

    def block(self, x0, x1, y0, y1):
        for x in range(x0, x1 + 1):
            for y in range(y0, y1 + 1):
                self.g[y][x] = "#"

    def plat(self, x0, x1, y):
        for x in range(x0, x1 + 1):
            self.put(x, y, "=")

    def ladder(self, x, y0, y1):
        for y in range(y0, y1 + 1):
            self.put(x, y, "H")

    def row(self, x0, x1, y, ch, step=1):
        for x in range(x0, x1 + 1, step):
            self.put(x, y, ch)

    def dump(self, name):
        os.makedirs(OUT, exist_ok=True)
        lines = ["".join(self.g[y]) for y in range(H - 1, -1, -1)]
        with open(os.path.join(OUT, name), "w", encoding="utf-8") as f:
            f.write("\n".join(lines) + "\n")
        return lines


def level1():
    """Vale do Chocolate: andar, correr, pular, pisar em cupcakes."""
    L = Level(110)
    L.ground(0, 20, 2)
    L.put(2, 3, "P")
    for x, y in ((5, 4), (6, 5), (7, 5), (8, 4)):
        L.put(x, y, "*")
    L.ground(21, 30, 3)
    L.row(23, 29, 5, "*", 2)
    L.ground(33, 50, 3)  # buraco de 2 tiles (31-32)
    L.put(31, 6, "*"); L.put(32, 6, "*")
    L.plat(36, 39, 5)
    L.row(37, 39, 6, "*")
    L.put(36, 6, "g")
    L.put(45, 4, "c")
    L.ground(54, 70, 2)  # buraco de 3 tiles (51-53)
    L.row(51, 53, 6, "*")
    L.put(56, 3, "C")
    L.ground(59, 60, 3)
    L.ground(61, 62, 4)
    L.put(62, 7, "g")
    L.put(67, 3, "c")
    L.ground(74, 109, 2)  # buraco de 3 tiles (71-73)
    L.plat(77, 80, 4)
    L.put(78, 5, "h")
    L.row(79, 80, 5, "*")
    L.put(85, 3, "c")
    L.plat(88, 91, 5)
    L.row(88, 91, 6, "*")
    L.put(95, 3, "c")
    L.put(100, 6, "g")
    L.row(97, 103, 4, "*", 3)
    L.put(105, 3, "G")
    return L


def level2():
    """Torres de Bengala: escadas, espinhos e o Laço Mágico (pulo duplo)."""
    L = Level(120)
    L.ground(0, 16, 2)
    L.put(2, 3, "P")
    L.row(5, 9, 4, "*", 2)
    L.ground(17, 24, 8)          # torre alta: só dá para subir pela escada
    L.ladder(16, 3, 9)
    L.row(18, 23, 10, "*")
    L.ground(25, 44, 2)
    L.row(29, 30, 3, "^")        # espinhos de 2 tiles
    L.row(29, 30, 6, "*")
    L.put(36, 3, "D")            # Laço Mágico!
    L.ground(45, 48, 6)          # parede de 4 de altura: exige pulo duplo
    L.row(42, 44, 7, "*")
    L.put(47, 9, "g")
    L.ground(53, 75, 2)          # buraco de 4 tiles (49-52)
    L.row(49, 52, 9, "*")
    L.put(55, 3, "C")
    L.put(60, 3, "c")
    L.row(64, 66, 3, "^")        # espinhos de 3 tiles
    L.put(65, 6, "*")
    L.put(71, 3, "c")
    L.ground(76, 119, 2)
    L.ladder(76, 3, 11)
    L.block(77, 84, 10, 10)      # plataforma suspensa, alcançada pela escada
    L.put(80, 11, "g")
    L.row(78, 84, 12, "*", 2)
    L.plat(88, 91, 8)
    L.put(89, 9, "h")
    L.row(95, 97, 3, "^")
    L.row(95, 97, 6, "*")
    L.put(102, 3, "c")
    L.plat(108, 111, 5)
    L.put(110, 6, "g")
    L.row(104, 112, 4, "*", 4)
    L.put(115, 3, "G")
    return L


def level3():
    """Nuvens de Algodão-Doce: plataformas móveis, gelatinas e fantasminhas."""
    L = Level(130)
    L.ground(0, 12, 2)
    L.put(2, 3, "P")
    L.row(5, 10, 4, "*", 2)
    L.put(15, 3, "M")            # plataforma móvel sobre o buraco 13-23
    L.row(15, 20, 5, "*", 2)
    L.ground(24, 36, 2)
    L.put(31, 6, "o")
    L.row(26, 29, 3, "*")
    L.put(35, 3, "J")            # gelatina: quica até as plataformas altas
    L.plat(38, 41, 8)
    L.row(38, 41, 9, "*")
    L.plat(44, 47, 8)
    L.put(45, 10, "g")
    L.ground(50, 64, 4)
    L.put(52, 5, "C")
    L.put(58, 8, "o")
    L.put(61, 5, "c")
    L.put(66, 4, "V")            # elevador de marshmallow até o topo da torre
    L.ground(69, 75, 10)
    L.put(73, 12, "g")
    L.row(70, 74, 11, "*", 2)
    L.ground(76, 96, 2)
    L.put(78, 3, "C")
    L.plat(80, 83, 6)
    L.put(82, 7, "g")
    L.put(84, 3, "c")
    L.plat(86, 89, 8)
    L.put(87, 9, "h")
    L.put(88, 9, "*")
    L.put(88, 12, "o")
    L.put(92, 3, "c")
    L.put(98, 4, "M")            # segunda plataforma móvel (buraco 97-106)
    L.row(99, 104, 7, "*", 2)
    L.ground(107, 129, 2)
    L.put(112, 6, "o")
    L.put(116, 3, "J")
    L.row(116, 116, 9, "*")
    L.put(119, 3, "c")
    L.put(124, 3, "G")
    return L


def level4():
    """Castelo de Caramelo: fase final, junta todas as mecânicas."""
    L = Level(150)
    L.ground(0, 10, 2)
    L.put(2, 3, "P")
    L.ground(11, 30, 2)
    L.row(13, 15, 3, "^")
    L.row(13, 15, 6, "*")
    L.row(20, 23, 3, "^")        # 4 tiles: precisa correr ou pulo duplo
    L.row(20, 23, 7, "*")
    L.put(26, 3, "c")
    L.ground(31, 36, 9)
    L.ladder(30, 3, 10)
    L.put(35, 10, "h")
    L.put(34, 13, "o")
    L.put(38, 9, "M")            # buraco 37-46 com plataforma móvel alta
    L.row(39, 44, 12, "*", 2)
    L.ground(47, 60, 5)
    L.put(49, 6, "C")
    L.put(54, 6, "c")
    L.put(58, 6, "c")
    L.put(60, 6, "J")
    L.plat(63, 66, 12)
    L.put(64, 13, "g")
    L.plat(70, 73, 11)
    L.row(70, 73, 12, "*")
    L.put(68, 9, "o")
    L.ground(74, 84, 2)
    L.put(80, 3, "c")
    L.ground(85, 95, 1)          # fosso de espinhos
    L.row(85, 95, 2, "^")
    L.put(86, 4, "M")
    L.put(88, 8, "g")
    L.ground(96, 104, 2)
    L.put(98, 3, "C")
    L.ground(105, 112, 2)
    L.ladder(105, 3, 10)
    L.block(106, 112, 9, 9)
    L.put(109, 10, "g")
    L.put(110, 13, "o")
    L.row(107, 111, 11, "*", 2)
    L.ground(113, 130, 2)
    L.put(116, 3, "c")
    L.put(118, 3, "^")
    L.put(121, 3, "c")
    L.put(124, 3, "^")
    L.put(126, 3, "c")
    L.put(128, 6, "h")
    L.ground(131, 133, 4)
    L.ground(134, 136, 6)
    L.ground(137, 149, 6)
    L.row(138, 142, 8, "*", 2)
    L.put(144, 7, "G")
    return L


if __name__ == "__main__":
    for i, fn in enumerate((level1, level2, level3, level4), start=1):
        lines = fn().dump(f"level{i}.txt")
        print(f"level{i}: {len(lines[0])}x{len(lines)}")
        for ln in lines:
            print("  " + ln)

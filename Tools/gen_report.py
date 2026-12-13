"""
Gera o Relatório Teórico (PDF) do Sugar Rush Girl.
Uso (na raiz do repositório): python Tools/gen_report.py [saida.pdf]
"""
import glob
import os
import sys
import tempfile

from PIL import Image as PILImage
from reportlab.lib import colors
from reportlab.lib.enums import TA_CENTER, TA_JUSTIFY
from reportlab.lib.pagesizes import A4
from reportlab.lib.styles import ParagraphStyle, getSampleStyleSheet
from reportlab.lib.units import cm
from reportlab.platypus import (Image, KeepTogether, PageBreak, Paragraph, Preformatted, SimpleDocTemplate,
                                Spacer, Table, TableStyle)
from reportlab.graphics.shapes import Drawing, Rect, String, Line, Polygon

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(ROOT, "Docs", "Relatorio_Teorico_SugarRushGirl.pdf")
TMP = tempfile.mkdtemp()

PINK = colors.HexColor("#E2559A")
PLUM = colors.HexColor("#6B2A5E")
LIGHT = colors.HexColor("#FDE8F2")
LILAC = colors.HexColor("#EADCFB")

ss = getSampleStyleSheet()
body = ParagraphStyle("body", parent=ss["BodyText"], fontName="Helvetica", fontSize=10.5, leading=15, alignment=TA_JUSTIFY, spaceAfter=6)
h1 = ParagraphStyle("h1", parent=ss["Heading1"], fontName="Helvetica-Bold", fontSize=17, textColor=PINK, spaceBefore=6, spaceAfter=10)
h2 = ParagraphStyle("h2", parent=ss["Heading2"], fontName="Helvetica-Bold", fontSize=12.5, textColor=PLUM, spaceBefore=8, spaceAfter=5)
caption = ParagraphStyle("cap", parent=body, fontSize=8.5, textColor=colors.grey, alignment=TA_CENTER, spaceAfter=10)
bullet = ParagraphStyle("bul", parent=body, leftIndent=14, bulletIndent=4, spaceAfter=3)
code = ParagraphStyle("code", fontName="Courier", fontSize=7.8, leading=9.6, backColor=colors.HexColor("#F6F1F8"),
                      borderColor=colors.HexColor("#D9C7E6"), borderWidth=0.5, borderPadding=6, leftIndent=4, spaceAfter=10)
cell = ParagraphStyle("cell", parent=body, fontSize=9, leading=12, alignment=0, spaceAfter=0)
cellb = ParagraphStyle("cellb", parent=cell, fontName="Helvetica-Bold", textColor=colors.white)

story = []


def P(text, style=body):
    story.append(Paragraph(text, style))


def bullets(items):
    for it in items:
        story.append(Paragraph(it, bullet, bulletText="•"))


def table(rows, widths, header=True):
    data = [[Paragraph(str(c), cellb if (header and i == 0) else cell) for c in r] for i, r in enumerate(rows)]
    t = Table(data, colWidths=widths, repeatRows=1 if header else 0)
    style = [("GRID", (0, 0), (-1, -1), 0.4, colors.HexColor("#D9C7E6")),
             ("VALIGN", (0, 0), (-1, -1), "TOP"),
             ("ROWBACKGROUNDS", (0, 1), (-1, -1), [colors.white, LIGHT]),
             ("LEFTPADDING", (0, 0), (-1, -1), 5), ("RIGHTPADDING", (0, 0), (-1, -1), 5)]
    if header:
        style.append(("BACKGROUND", (0, 0), (-1, 0), PINK))
    t.setStyle(TableStyle(style))
    story.append(t)
    story.append(Spacer(1, 8))


def img(path, width, cap=None):
    if not os.path.exists(path):
        return False
    w, h = PILImage.open(path).size
    story.append(Image(path, width=width, height=width * h / w))
    if cap:
        P(cap, caption)
    return True


def code_block(text):
    story.append(Preformatted(text.strip("\n"), code))


def read_snippet(rel, start_marker, lines):
    path = os.path.join(ROOT, rel)
    if not os.path.exists(path):
        return ""
    src = open(path, encoding="utf-8").read().splitlines()
    for i, l in enumerate(src):
        if start_marker in l:
            return "\n".join(src[i:i + lines])
    return ""


# ---------------- imagens auxiliares ----------------
COLORS = {"#": (120, 66, 46), "=": (226, 170, 100), "H": (235, 64, 90), "^": (150, 200, 255), "*": (255, 214, 64),
          "g": (160, 92, 230), "h": (255, 70, 110), "D": (255, 84, 158), "c": (255, 140, 200), "o": (200, 160, 255),
          "J": (110, 230, 140), "M": (255, 255, 255), "V": (255, 255, 255), "C": (255, 120, 180), "G": (255, 200, 60),
          "P": (40, 160, 255)}


def minimap(level_file, out_png, scale=6):
    lines = [l.rstrip("\n") for l in open(level_file, encoding="utf-8") if l.strip()]
    h, w = len(lines), len(lines[0])
    im = PILImage.new("RGB", (w * scale, h * scale), (236, 222, 252))
    px = im.load()
    for y, line in enumerate(lines):
        for x, ch in enumerate(line):
            col = COLORS.get(ch)
            if not col:
                continue
            ext = 3 if ch in "MV" else 1
            for dx in range(scale * ext if ch in "MV" else scale):
                for dy in range(scale if ch not in "MV" else scale // 2):
                    xx = x * scale + dx - (scale if ch in "MV" else 0)
                    if 0 <= xx < w * scale:
                        px[xx, y * scale + dy] = col
    im.save(out_png)
    return out_png


def sprite_sheet(out_png):
    files = sorted(glob.glob(os.path.join(ROOT, "Assets", "Art", "*", "*.png")))
    files = [f for f in files if "Background" not in f and "menu_girl" not in f and "ui_" not in f]
    scale, W = 3, 1100
    ims = [PILImage.open(f).convert("RGBA") for f in files]
    x = y = rowh = 0
    pos = []
    for im in ims:
        w, h = im.size[0] * scale, im.size[1] * scale
        if x + w > W:
            x, y, rowh = 0, y + rowh + 8, 0
        pos.append((x, y)); x += w + 8; rowh = max(rowh, h)
    canvas = PILImage.new("RGBA", (W, y + rowh), (255, 244, 250, 255))
    for im, (px_, py_) in zip(ims, pos):
        canvas.alpha_composite(im.resize((im.size[0] * scale, im.size[1] * scale), PILImage.NEAREST), (px_, py_))
    canvas.convert("RGB").save(out_png)
    return out_png


def box(d, x, y, w, h, text, fill=LIGHT, size=8):
    d.add(Rect(x, y, w, h, rx=6, ry=6, fillColor=fill, strokeColor=PLUM, strokeWidth=0.8))
    lines = text.split("\n")
    for i, ln in enumerate(lines):
        d.add(String(x + w / 2, y + h / 2 + (len(lines) / 2 - i - 0.75) * (size + 2), ln, fontName="Helvetica-Bold",
                     fontSize=size, fillColor=PLUM, textAnchor="middle"))


def arrow(d, x1, y1, x2, y2):
    d.add(Line(x1, y1, x2, y2, strokeColor=PINK, strokeWidth=1.4))
    import math
    a = math.atan2(y2 - y1, x2 - x1)
    s = 5
    d.add(Polygon([x2, y2, x2 - s * math.cos(a - 0.45), y2 - s * math.sin(a - 0.45),
                   x2 - s * math.cos(a + 0.45), y2 - s * math.sin(a + 0.45)], fillColor=PINK, strokeColor=PINK))


def gameplay_loop_diagram():
    d = Drawing(460, 150)
    pts = [(20, 85, "Explorar\n(andar/correr)"), (130, 85, "Superar desafio\n(pular, escalar)"), (240, 85, "Coletar /\nderrotar"),
           (350, 85, "Recompensa\n(pontos, vida,\nhabilidade)")]
    for x, y, t in pts:
        box(d, x, y, 95, 50, t, LILAC if "Recompensa" in t else LIGHT)
    for i in range(3):
        arrow(d, pts[i][0] + 95, 110, pts[i + 1][0], 110)
    d.add(Line(397, 85, 397, 40, strokeColor=PINK, strokeWidth=1.4))
    d.add(Line(397, 40, 67, 40, strokeColor=PINK, strokeWidth=1.4))
    arrow(d, 67, 40, 67, 85)
    d.add(String(232, 26, "nova fase / novo obstáculo usa a habilidade aprendida", fontName="Helvetica-Oblique",
                 fontSize=8, fillColor=PLUM, textAnchor="middle"))
    return d


def unity_loop_diagram():
    d = Drawing(460, 170)
    steps = [(10, "Awake()\nreferências"), (100, "Start()\nestado inicial"), (190, "FixedUpdate()\nfísica 50x/s"),
             (280, "Update()\nentrada, lógica"), (370, "LateUpdate()\ncâmera, parallax")]
    for x, t in steps:
        box(d, x, 100, 82, 46, t)
    for i in range(4):
        arrow(d, steps[i][0] + 82, 123, steps[i + 1][0], 123)
    d.add(Line(411, 100, 411, 60, strokeColor=PINK, strokeWidth=1.4))
    d.add(Line(411, 60, 231, 60, strokeColor=PINK, strokeWidth=1.4))
    arrow(d, 231, 60, 231, 100)
    d.add(String(320, 46, "repete a cada quadro (game loop)", fontName="Helvetica-Oblique", fontSize=8, fillColor=PLUM, textAnchor="middle"))
    box(d, 10, 8, 200, 32, "Eventos de física: OnCollisionEnter2D,\nOnTriggerEnter2D (coleta, dano)", colors.HexColor("#E6F7EE"), 7.5)
    box(d, 250, 8, 200, 32, "Render: SpriteRenderer, Tilemap,\nCanvas (HUD)", colors.HexColor("#E8F0FF"), 7.5)
    return d


def animator_diagram():
    d = Drawing(460, 175)
    box(d, 175, 120, 110, 40, "Locomotion\n(Blend Tree: Speed)", LILAC)
    box(d, 20, 60, 90, 34, "Jump")
    box(d, 20, 5, 90, 34, "Fall")
    box(d, 185, 40, 90, 34, "Climb\n(speed = ClimbSpeed)")
    box(d, 350, 60, 90, 34, "Hurt")
    box(d, 350, 125, 90, 30, "Any State", colors.HexColor("#EEEEEE"))
    arrow(d, 175, 130, 110, 90); d.add(String(115, 118, "!Grounded & VelY>0", fontSize=6.5, fillColor=PLUM))
    arrow(d, 65, 60, 65, 39); d.add(String(70, 48, "VelY<0", fontSize=6.5, fillColor=PLUM))
    arrow(d, 110, 25, 200, 120); d.add(String(150, 60, "Grounded", fontSize=6.5, fillColor=PLUM))
    arrow(d, 395, 125, 395, 94); d.add(String(400, 108, "Hurt (trigger)", fontSize=6.5, fillColor=PLUM))
    arrow(d, 360, 130, 275, 70); d.add(String(300, 103, "Climbing", fontSize=6.5, fillColor=PLUM))
    arrow(d, 350, 80, 285, 125); d.add(String(300, 85, "fim do clipe", fontSize=6.5, fillColor=PLUM))
    return d


def difficulty_chart():
    d = Drawing(460, 140)
    d.add(Line(40, 20, 440, 20, strokeColor=PLUM)); d.add(Line(40, 20, 40, 130, strokeColor=PLUM))
    vals = [(1, 25), (2, 50), (3, 72), (4, 98)]
    prev = None
    for lvl, v in vals:
        x = 40 + lvl * 90
        y = 20 + v
        d.add(Rect(x - 18, 20, 36, v, fillColor=PINK if lvl == 4 else colors.HexColor("#F2A3C8"), strokeColor=None))
        d.add(String(x, 8, f"Fase {lvl}", fontSize=8, textAnchor="middle", fillColor=PLUM))
        prev = (x, y)
    d.add(String(12, 75, "dificuldade", fontSize=8, fillColor=PLUM, textAnchor="middle"))
    labels = ["andar/pular", "+ escada, espinho,\npulo duplo", "+ plataformas móveis,\ngelatina, fantasmas", "tudo junto,\nmenos margem"]
    for i, lab in enumerate(labels):
        for j, part in enumerate(lab.split("\n")):
            d.add(String(130 + i * 90, 20 + vals[i][1] + 14 - j * 9, part, fontSize=6.8, textAnchor="middle", fillColor=PLUM))
    return d


# =====================================================================
def cover():
    story.append(Spacer(1, 3.5 * cm))
    P("<font size=30 color='#E2559A'><b>Sugar Rush Girl</b></font>", ParagraphStyle("c1", parent=body, alignment=TA_CENTER, leading=36))
    P("<font size=15 color='#6B2A5E'>Lila e o Laço Mágico</font>", ParagraphStyle("c2", parent=body, alignment=TA_CENTER, leading=22))
    story.append(Spacer(1, 0.6 * cm))
    P("<font size=13><b>Relatório Teórico — Jogo de Plataforma 2D na Unity</b></font>", ParagraphStyle("c3", parent=body, alignment=TA_CENTER))
    story.append(Spacer(1, 0.8 * cm))
    girl = os.path.join(ROOT, "Assets", "Art", "UI", "menu_girl.png")
    if os.path.exists(girl):
        story.append(Image(girl, width=5 * cm, height=5 * cm))
    story.append(Spacer(1, 1.2 * cm))
    for line in ("Disciplina: Game Development", "Instituição: UniFECAF", "Aluna: Caroline Portela",
                 "Engine: Unity 6 (6000.3 LTS) • Linguagem: C#", "Dezembro de 2026"):
        P(line, ParagraphStyle("c4", parent=body, alignment=TA_CENTER, fontSize=11.5, leading=18))
    story.append(PageBreak())


def sumario():
    P("Sumário", h1)
    items = ["1. Introdução e visão geral do jogo", "2. Princípios de jogos de plataforma 2D", "3. Planejamento do projeto e mecânicas propostas",
             "4. Design de níveis e progressão de dificuldade", "5. Interatividade, HUD e feedback", "6. Assets, sprites e animações na Unity",
             "7. Lógica de programação em C# e estrutura do game loop", "8. Áudio e efeitos sonoros", "9. Conexão entre teoria e prática",
             "10. Conclusão", "Referências"]
    for it in items:
        P(it, ParagraphStyle("s", parent=body, fontSize=11.5, leading=20))
    story.append(PageBreak())


def sec1():
    P("1. Introdução e visão geral do jogo", h1)
    P("Este relatório apresenta os fundamentos teóricos e as decisões de projeto do <b>Sugar Rush Girl</b>, um jogo de plataforma 2D "
      "desenvolvido na Unity com scripts em C#. O objetivo foi construir uma experiência curta, completa e polida, que possa ser usada "
      "como peça de portfólio: quatro fases com dificuldade crescente, menu, telas de fim de jogo e vitória, HUD, trilha sonora e efeitos.")
    P("<b>Narrativa.</b> O Reino Açucarado está em perigo: a Bruxa Azeda roubou o Laço Mágico da pequena confeiteira <b>Lila</b> e "
      "enfeitiçou os cupcakes e os fantasminhas de algodão-doce. A jogadora atravessa o Vale do Chocolate, as Torres de Bengala, as "
      "Nuvens de Algodão-Doce e o Castelo de Caramelo para recuperar o laço. A história é simples, mas dá contexto a cada elemento: "
      "o laço é o power-up que libera o pulo duplo, os inimigos são doces enfeitiçados e o objetivo de cada fase é um pirulito gigante.")
    table([["Item", "Definição"],
           ["Gênero", "Plataforma 2D de ação (side-scroller)"],
           ["Público", "Casual, todas as idades; estética kawaii (rosa, lilás e dourado)"],
           ["Plataforma", "PC Windows (executável), controles por teclado"],
           ["Duração", "4 fases, cerca de 10 a 15 minutos para terminar"],
           ["Pilares", "Movimento responsivo • Aprender fazendo • Feedback fofo e claro"]],
          [3.5 * cm, 12.5 * cm])
    img(os.path.join(ROOT, "Screenshots", "01_menu.png"), 15 * cm, "Figura 1 — Menu principal do jogo.")


def sec2():
    P("2. Princípios de jogos de plataforma 2D", h1)
    P("Jogos de plataforma têm como núcleo o <b>deslocamento do personagem pelo espaço</b>: correr, pular entre plataformas, evitar "
      "perigos e alcançar um objetivo. O desafio vem do domínio do movimento, por isso o controle precisa ser previsível e responsivo. "
      "Alguns princípios guiaram o projeto:")
    bullets([
        "<b>Controle responsivo (game feel):</b> o personagem deve reagir imediatamente à entrada. Usamos aceleração alta, entrada "
        "\"crua\" (<i>GetAxisRaw</i>) e técnicas consagradas como <b>coyote time</b> (alguns milissegundos para pular depois de sair "
        "da beirada) e <b>jump buffer</b> (o pulo apertado pouco antes de tocar o chão é aceito).",
        "<b>Pulo variável:</b> segurar o botão gera um pulo alto; soltar corta a subida. Isso dá precisão e expressão ao jogador.",
        "<b>Altura de pulo calibrada:</b> a altura máxima (cerca de 2,7 tiles) define quais plataformas são alcançáveis. As fases "
        "usam degraus de até 2 tiles no pulo simples e paredes de 4 tiles quando o pulo duplo já foi liberado, permitindo alcançar "
        "plataformas específicas sem tornar o jogo fácil demais.",
        "<b>Leitura clara do cenário:</b> chão sólido, plataformas atravessáveis por baixo (one-way), perigos com cor e forma "
        "diferentes (cristais azulados) e itens que brilham e flutuam.",
        "<b>Risco e recompensa:</b> gemas e corações ficam em locais que exigem um pulo mais arriscado ou um desvio de caminho.",
        "<b>Ensinar sem tutorial longo:</b> cada mecânica é apresentada num local seguro antes de ser cobrada em situação perigosa "
        "(princípio de \"introduzir, praticar, combinar\").",
    ])
    P("<b>Loop de gameplay.</b> O loop central é: explorar, superar um desafio de movimento, coletar ou derrotar e receber uma "
      "recompensa (pontos, vida ou habilidade). Esse ciclo curto se repete em toda a fase e mantém o jogador engajado; a cada fase o "
      "ciclo é renovado com um novo obstáculo que usa a habilidade aprendida antes.")
    story.append(gameplay_loop_diagram())
    P("Figura 2 — Loop de gameplay do Sugar Rush Girl.", caption)
    P("<b>Agência e progressão.</b> A jogadora escolhe quando correr, se arrisca buscar uma gema ou se pula sobre um inimigo. O sistema "
      "de progressão (fases que liberam a próxima, o pulo duplo conquistado na fase 2, recorde salvo) cria um senso contínuo de realização.")


def sec3():
    P("3. Planejamento do projeto e mecânicas propostas", h1)
    P("O planejamento começou por um mini documento de design (GDD) com conceito, público, estética, mecânicas e escopo. O escopo foi "
      "dimensionado para ser concluído com qualidade: quatro fases, dois tipos de inimigo, quatro coletáveis e seis tipos de obstáculo. "
      "O desenvolvimento seguiu etapas incrementais:")
    table([["Etapa", "Entregas"],
           ["1. Pré-produção", "Conceito, narrativa, paleta de cores, lista de mecânicas, esboço das fases em papel quadriculado"],
           ["2. Protótipo", "Movimento da personagem (andar, correr, pular), câmera e um nível de teste com Tilemap"],
           ["3. Produção", "Sprites, animações, inimigos, coletáveis, HUD, menus, áudio e as quatro fases"],
           ["4. Polimento", "Feedback visual e sonoro, ajuste de números (pulo, velocidades), checkpoints, recorde"],
           ["5. Entrega", "Build Windows, prints, README, repositório GitHub, relatório e vídeo pitch"]],
          [3.3 * cm, 12.7 * cm])
    P("Mecânicas propostas e implementadas", h2)
    table([["Mecânica", "Como funciona", "Implementação"],
           ["Andar / correr", "A/D ou setas; Shift aumenta de 5 para 8,5 unidades/s", "Rigidbody2D + MoveTowards (aceleração)"],
           ["Pular", "Espaço; pulo variável, coyote time e jump buffer", "velocidade vertical + temporizadores"],
           ["Pulo duplo", "Liberado pelo Laço Mágico na fase 2", "flag HasDoubleJump no GameManager"],
           ["Escalar", "W/S perto de escadas de bengala", "OverlapBox na camada Ladder, gravidade 0"],
           ["Pisar em inimigos", "Cair sobre o cupcake o derrota e dá impulso", "normal do contato em OnCollisionEnter2D"],
           ["Dano e vidas", "Espinhos/inimigos tiram 1 vida; invencibilidade temporária", "IgnoreLayerCollision + piscar"],
           ["Queda", "Cair no buraco tira 1 vida e volta ao checkpoint", "kill zone (altura mínima)"],
           ["Plataformas", "One-way, móveis e gelatina que quica", "PlatformEffector2D, Kinematic RB, BouncePad"],
           ["Coletáveis", "Estrela +10, gema +50, coração +1 vida", "OnTriggerEnter2D + CompareTag(\"Player\")"]],
          [3.1 * cm, 6.6 * cm, 6.3 * cm])


def sec4():
    P("4. Design de níveis e progressão de dificuldade", h1)
    P("As fases foram projetadas como <b>mapas em texto (ASCII)</b>, em que cada caractere representa um elemento (<i>#</i> chão, "
      "<i>=</i> plataforma, <i>H</i> escada, <i>^</i> espinho, <i>c</i> cupcake etc.). Um script de editor lê esses mapas e monta a cena "
      "com Tilemaps e Prefabs. Assim, o design de níveis é iterativo: alterar um mapa e regenerar a cena leva segundos.")
    P("A progressão segue a regra <b>introduzir → praticar → combinar</b>. Cada fase apresenta novidades num trecho seguro e depois "
      "as cobra junto com as habilidades das fases anteriores:")
    table([["Fase", "Novidade", "Como é ensinada", "Como é cobrada"],
           ["1. Vale do Chocolate", "Andar, correr, pular, pisar", "Buracos de 2 tiles e degraus baixos no início", "Buracos de 3 tiles, cupcakes no caminho"],
           ["2. Torres de Bengala", "Escada, espinhos, pulo duplo", "Torre que só se sobe pela escada; laço num trecho calmo", "Parede de 4 tiles logo depois do laço; espinhos de 3 tiles"],
           ["3. Nuvens de Algodão-Doce", "Plataformas móveis, gelatina, fantasmas", "Primeira plataforma móvel sobre buraco largo", "Elevador até uma torre alta; fantasmas perto de plataformas"],
           ["4. Castelo de Caramelo", "Combinação de tudo", "—", "Fosso de espinhos com plataforma móvel, escadas, gelatina alta, sequência de inimigos"]],
          [3.2 * cm, 3.4 * cm, 4.7 * cm, 4.7 * cm])
    story.append(difficulty_chart())
    P("Figura 3 — Curva de dificuldade planejada.", caption)
    P("Os checkpoints ficam logo após os trechos mais difíceis, para que uma queda não obrigue a repetir a fase inteira. Corações "
      "aparecem antes de áreas perigosas, e as gemas premiam a exploração de caminhos alternativos.")
    lv = os.path.join(ROOT, "Assets", "Levels")
    for i, name in enumerate(["Vale do Chocolate", "Torres de Bengala", "Nuvens de Algodão-Doce", "Castelo de Caramelo"], 1):
        f = os.path.join(lv, f"level{i}.txt")
        if os.path.exists(f):
            story.append(KeepTogether([Image(minimap(f, os.path.join(TMP, f"mm{i}.png")), width=16 * cm, height=16 * cm * 16 / (len(open(f).readline().strip()))),
                                       Paragraph(f"Figura {3 + i} — Mapa da fase {i} ({name}). Marrom: chão; bege: plataforma; vermelho: escada; "
                                                 "azul-claro: espinhos; amarelo: estrelas; roxo: gemas; rosa: inimigos; branco: plataforma móvel.", caption)]))
    level_gallery()


def level_gallery():
    shots = [os.path.join(ROOT, "Screenshots", f) for f in
             ("03_fase1_parte2.png", "04_fase2_parte2.png", "05_fase3_parte2.png", "06_fase4_parte3.png")]
    if not all(os.path.exists(f) for f in shots):
        return
    w = 7.8 * cm
    cells = [Image(f, width=w, height=w * 9 / 16) for f in shots]
    t = Table([[cells[0], cells[1]], [cells[2], cells[3]]], colWidths=[w + 0.2 * cm] * 2)
    t.setStyle(TableStyle([("ALIGN", (0, 0), (-1, -1), "CENTER"), ("BOTTOMPADDING", (0, 0), (-1, -1), 4)]))
    story.append(KeepTogether([t, Paragraph("Figura 8 — Prints das fases 1 a 4 no executável final.", caption)]))


def sec5():
    P("5. Interatividade, HUD e feedback", h1)
    P("A interface foi pensada para ser <b>simples, legível e sempre visível</b>, sem atrapalhar a ação. O HUD usa um Canvas da UGUI em "
      "modo <i>Screen Space - Camera</i> com <i>Canvas Scaler</i> (referência 1920x1080), então se adapta a qualquer resolução.")
    bullets(["<b>Canto superior esquerdo:</b> vidas (coração), estrelas, gemas da fase (ex.: 2/3) e o ícone do Laço Mágico quando o pulo duplo está ativo.",
             "<b>Topo central:</b> número e nome da fase. <b>Canto superior direito:</b> pontuação com seis dígitos.",
             "<b>Centro:</b> mensagens contextuais que desaparecem sozinhas (dica da fase, checkpoint salvo, laço recuperado).",
             "<b>Pausa (Esc/P):</b> painel com os controles e botões Continuar/Menu; o tempo do jogo para com <i>Time.timeScale = 0</i>.",
             "<b>Fim de fase, fim de jogo e vitória:</b> resumo da partida (pontos, estrelas, gemas, inimigos e recorde)."])
    P("Feedback visual e sonoro", h2)
    P("Toda ação importante tem resposta imediata, o que confirma para o jogador que a entrada foi entendida e torna o jogo mais satisfatório:")
    table([["Ação", "Feedback visual", "Feedback sonoro"],
           ["Pular / pulo duplo", "Animação de pulo; brilhos rosados no pulo duplo", "\"boing\" ascendente (dois timbres)"],
           ["Coletar item", "Explosão de brilhos na cor do item; contador do HUD \"pula\"", "Plim (estrela), arpejo (gema, coração)"],
           ["Pisar em inimigo", "Cupcake amassado + brilhos; personagem quica", "Batida grave (stomp)"],
           ["Levar dano", "Personagem pisca, é empurrada; câmera treme", "Som descendente com ruído"],
           ["Aterrissar de altura", "Nuvenzinha de poeira nos pés", "—"],
           ["Checkpoint / fim de fase", "Bandeira muda de cor; painel \"Fase concluída\"", "Sininho / fanfarra"]],
          [3.6 * cm, 7.2 * cm, 5.2 * cm])
    img(os.path.join(ROOT, "Screenshots", "03_fase1_parte1.png"), 15 * cm, "Figura 9 — HUD durante a fase 1.")


def sec6():
    P("6. Uso de assets, sprites e animações na Unity", h1)
    P("Toda a arte do jogo é <b>original</b>: os sprites foram desenhados em pixel art (32 pixels por unidade) com scripts Python "
      "(biblioteca Pillow), o que garante estilo consistente e nenhum problema de licença. Cada quadro de animação é um PNG separado. "
      "Na Unity, os sprites usam filtro <i>Point</i> (sem borrar os pixels), sem compressão e com pivô central.")
    sheet = sprite_sheet(os.path.join(TMP, "sheet.png"))
    img(sheet, 16 * cm, "Figura 10 — Sprites originais: personagem (parada, correndo, pulando, caindo, escalando, dano), inimigos, itens, tiles e objetos.")
    P("<b>Tilemap.</b> O cenário usa a ferramenta <i>Tilemap</i>: um Grid com camadas para chão, plataformas one-way, escadas e espinhos. "
      "O chão usa <i>Tilemap Collider 2D</i> combinado num <i>Composite Collider 2D</i>, que gera automaticamente as áreas de colisão de "
      "cada tile e une tudo numa forma só (evita que a personagem \"enganche\" entre tiles). As plataformas usam um <i>Platform Effector 2D</i>.")
    P("<b>Prefabs.</b> Personagem, inimigos, itens, plataformas móveis, gelatina, checkpoint e pirulito são Prefabs, reutilizados com a "
      "mesma configuração em todas as fases; alterar o Prefab atualiza todas as cópias.")
    P("<b>Animações.</b> Cada animação é um <i>Animation Clip</i> com quadros-chave de sprite, organizado em <i>Animator Controllers</i>. "
      "O da Lila usa parâmetros (Speed, VelY, Grounded, Climbing, ClimbSpeed e o trigger Hurt) e um <b>Blend Tree</b> 1D que mistura "
      "as animações de parada, andando e correndo conforme a velocidade. Inimigos e itens têm seus próprios controladores "
      "(o cupcake tem a transição para \"amassado\" pelo trigger Die).")
    story.append(animator_diagram())
    P("Figura 11 — Máquina de estados do Animator da personagem.", caption)
    P("<b>Cenário com parallax.</b> O fundo tem três camadas (céu, nuvens e colinas de doces) que se movem em velocidades diferentes "
      "em relação à câmera, criando profundidade. As camadas usam o modo <i>Tiled</i> do SpriteRenderer para se repetir na horizontal.")


def sec7():
    P("7. Lógica de programação em C# e estrutura do game loop", h1)
    P("A Unity executa os scripts dentro de um <b>game loop</b>: a cada quadro ela lê a entrada, atualiza a lógica, simula a física e "
      "desenha a cena. Cada <i>MonoBehaviour</i> participa desse ciclo pelos métodos de ciclo de vida:")
    story.append(unity_loop_diagram())
    P("Figura 12 — Ciclo de vida dos scripts usado no projeto.", caption)
    bullets(["<b>Update()</b> roda a cada quadro: lê o teclado (<i>Input.GetAxisRaw</i>, <i>GetButtonDown</i>), conta os temporizadores "
             "de coyote time e jump buffer e atualiza os parâmetros do Animator.",
             "<b>FixedUpdate()</b> roda em passo fixo, sincronizado com a física: aplica velocidade ao Rigidbody2D, verifica o chão com "
             "<i>OverlapBox</i> e faz o Raycast2D da aterrissagem suave.",
             "<b>LateUpdate()</b> roda depois de tudo: a câmera segue a personagem com <i>SmoothDamp</i> e as camadas de parallax se ajustam.",
             "<b>Eventos de física</b>: <i>OnTriggerEnter2D</i> trata coleta, checkpoint, espinhos e fantasmas; <i>OnCollisionEnter2D</i> "
             "decide se a Lila pisou no cupcake ou foi atingida."])
    P("Arquitetura", h2)
    table([["Script", "Responsabilidade"],
           ["PlayerController", "Movimento, pulo, pulo duplo, escalada, dano, queda, animações da Lila"],
           ["GameManager", "Singleton com DontDestroyOnLoad: vidas, pontos, itens, checkpoint, troca de cenas (SceneManager.LoadScene), recorde (PlayerPrefs)"],
           ["AudioManager", "Singleton que carrega os clipes de Resources/Audio e toca música e efeitos"],
           ["LevelInfo", "Dados da fase: nome, dica, música, kill zone e total de gemas"],
           ["HUDController / MainMenu / EndScreen", "Interface; botões ligados pelo evento OnClick() da UI"],
           ["EnemyPatrol / GhostEnemy", "IA dos inimigos (patrulha com Raycast2D; perseguição por distância)"],
           ["Collectible, Checkpoint, LevelGoal, MovingPlatform, BouncePad", "Objetos interativos da fase"],
           ["CameraFollow / ParallaxLayer", "Câmera com suavização, limites, look-ahead, tremor; fundo em camadas"],
           ["GameBuilder (Editor)", "Monta tiles, animações, prefabs e cenas a partir dos assets e mapas; gera o build"]],
          [5.2 * cm, 10.8 * cm])
    P("Trechos de código", h2)
    P("Leitura da entrada e pulo com <i>jump buffer</i> e <i>coyote time</i> (PlayerController.cs):")
    code_block(read_snippet("Assets/Scripts/Player/PlayerController.cs", "void TryJump()", 21) or "// ver PlayerController.cs")
    P("Coleta de itens com gatilho e verificação de tag (Collectible.cs):")
    code_block(read_snippet("Assets/Scripts/Gameplay/Collectible.cs", "void OnTriggerEnter2D", 16) or "// ver Collectible.cs")
    P("Aterrissagem suave com Raycast2D e limite de velocidade de queda (PlayerController.cs):")
    code_block(read_snippet("Assets/Scripts/Player/PlayerController.cs", "lowestAirVelocity = Mathf.Min", 10) or "// ver PlayerController.cs")


def sec8():
    P("8. Estratégias de inserção de áudio e efeitos sonoros", h1)
    P("O áudio reforça a atmosfera fofa e dá feedback das ações. Todas as trilhas e efeitos foram <b>sintetizados por código</b> (Python + "
      "NumPy) no estilo chiptune, com ondas quadradas e triangulares, combinando com a pixel art.")
    table([["Tipo", "Arquivos", "Uso"],
           ["Trilhas (loop)", "music_menu (calma, 100 BPM), music_level (alegre, Dó maior, 140 BPM), music_castle (Lá menor, 150 BPM)",
            "Menu; fases 1 a 3; fase final (mais tensa)"],
           ["Movimento", "jump, double_jump, bounce, fall", "Pulos, gelatina e queda em buraco"],
           ["Coleta", "star, gem, heart, powerup", "Cada item tem som próprio, do mais simples ao mais especial"],
           ["Combate", "stomp, hurt, ghost", "Pisar no cupcake, levar dano, fantasma percebe a personagem"],
           ["Progresso / UI", "checkpoint, level_complete, game_over, click", "Checkpoint, fim de fase, fim de jogo, botões"]],
          [3 * cm, 7.5 * cm, 5.5 * cm])
    bullets(["<b>AudioManager centralizado</b> com duas fontes de áudio (AudioSource): uma para a música em loop e outra para efeitos com "
             "<i>PlayOneShot</i>, que permite sobrepor vários sons.",
             "<b>Variação de tom</b> aleatória (±6%) nos efeitos repetitivos (pulo, estrela) para evitar cansaço auditivo.",
             "<b>Hierarquia de volume:</b> música mais baixa que os efeitos, para o feedback ser sempre ouvido.",
             "<b>Importação:</b> músicas em streaming e efeitos descomprimidos na memória (resposta instantânea), compressão Vorbis.",
             "<b>Música por contexto:</b> a música muda no menu, nas fases e na fase final; para no fim de fase para destacar a fanfarra.",
             "Tecla <b>M</b> liga e desliga o som (acessibilidade)."])


def sec9():
    P("9. Conexão entre teoria e prática", h1)
    P("O quadro abaixo resume como cada conceito estudado na disciplina foi aplicado no jogo:")
    table([["Conceito teórico", "Aplicação no Sugar Rush Girl"],
           ["Loop de gameplay", "Explorar → desafio → coletar/derrotar → recompensa, renovado a cada fase"],
           ["Agência do jogador", "Escolher rotas, correr ou não, arriscar-se por gemas, pisar ou desviar dos inimigos"],
           ["Progressão", "Fases desbloqueadas em sequência, pulo duplo conquistado, pontuação e recorde"],
           ["Ritmo", "Trechos calmos de coleta alternados com trechos de tensão (espinhos, fantasmas); checkpoints no meio"],
           ["Altura do pulo e pulo duplo", "Calibrados para alcançar plataformas específicas; paredes de 4 tiles exigem o pulo duplo"],
           ["Zona de impacto nos pés / Raycast2D", "OverlapBox nos pés para detectar o chão; Raycast2D para aterrissagem suave e IA do cupcake"],
           ["Input.GetAxis", "GetAxisRaw (-1 a 1) para movimento lateral com aceleração própria, mais responsivo"],
           ["Animator, SetTrigger, Blend Tree", "Parâmetros e transições; SetTrigger(\"Hurt\") e (\"Die\"); Blend Tree por velocidade"],
           ["Tilemap Collider 2D", "Colisão automática de cada tile, unida por Composite Collider 2D"],
           ["Prefabs", "Todos os objetos reutilizáveis das fases"],
           ["Sprite Renderer", "Exibe todos os sprites; flipX para virar a personagem"],
           ["Update / FixedUpdate", "Entrada no Update, física no FixedUpdate, câmera no LateUpdate"],
           ["OnTriggerEnter2D + CompareTag", "Coleta de itens, checkpoints, espinhos, fantasmas"],
           ["SceneManager.LoadScene / DontDestroyOnLoad", "Troca de fases e menus; GameManager e AudioManager persistem entre cenas"],
           ["UI: Button OnClick, Slider/Text", "Botões do menu e da pausa ligados por OnClick; HUD com Text atualizado pelo script"],
           ["Multiplataforma", "Build Windows pela Build Profiles; o mesmo projeto pode gerar para outras plataformas"]],
          [5.3 * cm, 10.7 * cm])
    P("Desafios técnicos e soluções", h2)
    bullets(["<b>Personagem enganchando entre tiles:</b> resolvido com Composite Collider 2D e material físico sem atrito.",
             "<b>Pulo que \"falhava\" na beirada:</b> coyote time e jump buffer tornaram o controle mais justo.",
             "<b>Ficar em cima de plataformas móveis:</b> a personagem soma a velocidade da plataforma à própria velocidade.",
             "<b>Subir no topo da escada:</b> um pequeno impulso ao sair da escada pelo alto evita que a personagem escorregue de volta.",
             "<b>Dano repetido:</b> invencibilidade temporária com IgnoreLayerCollision entre as camadas Player e Enemy.",
             "<b>Iterar fases rapidamente:</b> mapas em texto e um script de editor que reconstrói as cenas automaticamente."])
    P("Testes automáticos", h2)
    P("Para garantir que as mecânicas funcionam no executável final, foi criado um modo de teste (<i>-autotest</i>) que simula o "
      "teclado e mede o resultado de cada ação. Resultado da última execução:")
    tl = os.path.join(ROOT, "Screenshots", "autotest_log.txt")
    if os.path.exists(tl):
        rows = [["Resultado", "Teste", "Medição"]]
        for ln in open(tl, encoding="utf-8"):
            ln = ln.strip()
            if ln.startswith(("PASSOU", "FALHOU")):
                status, rest = ln.split("  ", 1)
                name, _, detail = rest.partition("  ")
                rows.append([status, name, detail])
        table(rows, [2.2 * cm, 8.3 * cm, 5.5 * cm])


def sec10():
    P("10. Conclusão", h1)
    P("O Sugar Rush Girl reúne em um projeto completo os conteúdos da disciplina: princípios de design de jogos de plataforma, "
      "planejamento de escopo, design de níveis com progressão, interface e feedback, produção e animação de sprites, programação em C# "
      "sobre o ciclo de vida da Unity e áudio. O resultado é um jogo curto, coeso e com identidade visual própria, adequado como peça de "
      "portfólio. Como próximos passos, o projeto poderia ganhar suporte a controle (gamepad), um chefe final, seleção de fases e uma "
      "versão para navegador (WebGL) ou celular, aproveitando o suporte multiplataforma da Unity.")
    P("Referências", h1)
    for ref in ["UNITY TECHNOLOGIES. <i>Unity Manual</i> (versão 6). Disponível em: https://docs.unity3d.com/Manual/. Acesso em: dez. 2026.",
                "UNITY TECHNOLOGIES. <i>Unity Learn — Get Started</i>. Disponível em: https://unity.com/pt/learn/get-started.",
                "SENTRY. <i>Unity tutorial: developing your first Unity game</i>. Disponível em: https://blog.sentry.io/unity-tutorial-developing-your-first-unity-game-part-1/.",
                "SCHELL, Jesse. <i>A arte de game design: o livro original</i>. Rio de Janeiro: Elsevier, 2011.",
                "SWINK, Steve. <i>Game Feel: a game designer's guide to virtual sensation</i>. Burlington: Morgan Kaufmann, 2009.",
                "ROGERS, Scott. <i>Level Up! The guide to great video game design</i>. 2. ed. Chichester: Wiley, 2014.",
                "Material didático da disciplina Game Development — UniFECAF."]:
        P(ref, ParagraphStyle("ref", parent=body, leftIndent=12, firstLineIndent=-12, alignment=0))


def on_page(c, doc):
    if doc.page == 1:
        return
    c.saveState()
    c.setFillColor(PINK)
    c.rect(0, A4[1] - 0.5 * cm, A4[0], 0.5 * cm, fill=1, stroke=0)
    c.setFont("Helvetica", 8)
    c.setFillColor(colors.grey)
    c.drawString(2 * cm, 1.2 * cm, "Sugar Rush Girl — Relatório Teórico • Game Development • UniFECAF")
    c.drawRightString(A4[0] - 2 * cm, 1.2 * cm, f"{doc.page}")
    c.restoreState()


def main():
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    doc = SimpleDocTemplate(OUT, pagesize=A4, leftMargin=2.5 * cm, rightMargin=2.5 * cm, topMargin=2.2 * cm, bottomMargin=2 * cm,
                            title="Sugar Rush Girl - Relatório Teórico", author="Caroline Portela")
    cover(); sumario()
    for s in (sec1, sec2, sec3, sec4, sec5, sec6, sec7, sec8, sec9, sec10):
        s()
        if s is not sec10:
            story.append(PageBreak())
    doc.build(story, onFirstPage=on_page, onLaterPages=on_page)
    print("PDF gerado:", OUT)


if __name__ == "__main__":
    main()

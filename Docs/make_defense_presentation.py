# -*- coding: utf-8 -*-
import os
from pptx import Presentation
from pptx.util import Inches, Pt, Emu
from pptx.dml.color import RGBColor
from pptx.enum.text import PP_ALIGN, MSO_ANCHOR
from pptx.enum.shapes import MSO_SHAPE
from PIL import Image

ROOT = r"C:\Addons\Work\Unity\Projects\Not_Ori"
SHOTS = os.path.join(ROOT, "Docs", "screenshots")
OUT = os.path.join(ROOT, "Docs", "Not_Ori_Defense.pptx")

W, H = 13.333, 7.5
TEXT = RGBColor(0xE9, 0xF7, 0xF1)
DIM = RGBColor(0x9A, 0xBA, 0xAF)
ACCENT = RGBColor(0x9B, 0xE8, 0xD8)
CYAN = RGBColor(0x6B, 0xE0, 0xFF)
MOSS = RGBColor(0x6F, 0xC4, 0x8A)
GOLD = RGBColor(0xFF, 0xC4, 0x6B)
PURPLE = RGBColor(0xC0, 0x5C, 0xE0)
DANGER = RGBColor(0xE4, 0x57, 0x4C)
PANEL = RGBColor(0x0B, 0x20, 0x22)
PANEL2 = RGBColor(0x0E, 0x2A, 0x2C)
BORDER = RGBColor(0x1E, 0x4F, 0x52)
INK = RGBColor(0x07, 0x10, 0x0F)

TITLE_FONT = "Georgia"
BODY_FONT = "Segoe UI"
MONO_FONT = "Consolas"

prs = Presentation()
prs.slide_width = Inches(W)
prs.slide_height = Inches(H)
BLANK = prs.slide_layouts[6]


def add_bg(slide, filename):
    slide.shapes.add_picture(os.path.join(SHOTS, filename), 0, 0, width=prs.slide_width, height=prs.slide_height)


def rect(slide, x, y, w, h, fill, line=None, radius=0.08, shape=MSO_SHAPE.ROUNDED_RECTANGLE):
    shp = slide.shapes.add_shape(shape, Inches(x), Inches(y), Inches(w), Inches(h))
    shp.fill.solid()
    shp.fill.fore_color.rgb = fill
    if line is None:
        shp.line.fill.background()
    else:
        shp.line.color.rgb = line
        shp.line.width = Pt(1)
    if shape == MSO_SHAPE.ROUNDED_RECTANGLE:
        try:
            shp.adjustments[0] = radius
        except Exception:
            pass
    shp.shadow.inherit = False
    return shp


def text(slide, value, x, y, w, h, size=18, color=TEXT, font=BODY_FONT, bold=False,
         align=PP_ALIGN.LEFT, anchor=MSO_ANCHOR.TOP, line=1.05, italic=False):
    box = slide.shapes.add_textbox(Inches(x), Inches(y), Inches(w), Inches(h))
    tf = box.text_frame
    tf.word_wrap = True
    tf.margin_left = 0
    tf.margin_right = 0
    tf.margin_top = 0
    tf.margin_bottom = 0
    tf.vertical_anchor = anchor
    p = tf.paragraphs[0]
    p.alignment = align
    p.line_spacing = line
    run = p.add_run()
    run.text = value
    run.font.name = font
    run.font.size = Pt(size)
    run.font.bold = bold
    run.font.italic = italic
    run.font.color.rgb = color
    return box


def kicker(slide, value, x=0.78, y=0.38):
    text(slide, value.upper(), x, y, 8.0, 0.3, size=10.5, color=ACCENT, font=BODY_FONT, bold=True)


def title(slide, value, x=0.75, y=0.72, size=40, w=11.5):
    text(slide, value, x, y, w, 0.85, size=size, color=TEXT, font=TITLE_FONT, bold=True, line=0.98)
    rect(slide, x + 0.02, y + 0.82, 0.95, 0.035, GOLD, None, 0.0, MSO_SHAPE.RECTANGLE)


def footer(slide, number):
    text(slide, "NOT ORI · ДУХ ЛЕСА", 0.78, 7.08, 4.5, 0.22, size=8.5, color=DIM)
    text(slide, "231-339", 5.8, 7.08, 2.0, 0.22, size=8.5, color=DIM, align=PP_ALIGN.CENTER)
    text(slide, f"{number:02d} / 14", 11.65, 7.08, 0.9, 0.22, size=8.5, color=DIM, align=PP_ALIGN.RIGHT)


def panel(slide, x, y, w, h, fill=PANEL, border=BORDER, radius=0.06):
    return rect(slide, x, y, w, h, fill, border, radius)


def bullets(slide, items, x, y, w, size=16, gap=0.58, color=TEXT, marker=ACCENT):
    cy = y
    for item in items:
        rect(slide, x, cy + 0.09, 0.08, 0.08, marker, None, 0.02, MSO_SHAPE.DIAMOND)
        text(slide, item, x + 0.22, cy, w - 0.22, gap, size=size, color=color, line=1.02)
        cy += gap


def pic_fit(slide, filename, x, y, w, h, border=True):
    path = os.path.join(SHOTS, filename)
    im = Image.open(path)
    iw, ih = im.size
    target = w / h
    src = iw / ih
    pic = slide.shapes.add_picture(path, Inches(x), Inches(y), Inches(w), Inches(h))
    if src > target:
        crop = (1 - target / src) / 2
        pic.crop_left = crop
        pic.crop_right = crop
    elif src < target:
        crop = (1 - src / target) / 2
        pic.crop_top = crop
        pic.crop_bottom = crop
    if border:
        frame = slide.shapes.add_shape(MSO_SHAPE.ROUNDED_RECTANGLE, Inches(x), Inches(y), Inches(w), Inches(h))
        frame.fill.background()
        frame.line.color.rgb = BORDER
        frame.line.width = Pt(1.2)
        try:
            frame.adjustments[0] = 0.04
        except Exception:
            pass
    return pic


def chip(slide, x, y, w, h, glyph, label, note, color=ACCENT):
    panel(slide, x, y, w, h, PANEL2, BORDER, 0.08)
    text(slide, glyph, x + 0.18, y + 0.12, 0.55, 0.55, size=22, color=color, font=TITLE_FONT)
    text(slide, label, x + 0.72, y + 0.16, w - 0.85, 0.3, size=13, color=TEXT, bold=True)
    text(slide, note, x + 0.72, y + 0.5, w - 0.85, h - 0.55, size=10.5, color=DIM, line=1.0)


# ---------------------------------------------------------------- 01 title
s = prs.slides.add_slide(BLANK)
add_bg(s, "bg_title.png")
text(s, "ЗАЩИТА ПРОЕКТА · 2026", 0.82, 0.55, 6.0, 0.3, size=11, color=ACCENT, bold=True)
text(s, "NOT ORI", 0.78, 1.55, 7.2, 1.1, size=72, color=TEXT, font=TITLE_FONT, bold=True, line=0.9)
text(s, "Д У Х   Л Е С А", 0.85, 2.55, 6.0, 0.5, size=24, color=GOLD, font=BODY_FONT, bold=True)
rect(s, 0.86, 3.18, 1.1, 0.04, ACCENT, None, 0, MSO_SHAPE.RECTANGLE)
text(s, "2D-метроидвания о духе, который возвращает жизнь умирающему лесу.\nИсследование, платформинг, способности и один большой Страж.",
     0.85, 3.42, 6.4, 1.0, size=17, color=DIM, line=1.15)
text(s, "Группа 231-339", 0.85, 5.55, 4.0, 0.3, size=13, color=GOLD, bold=True)
text(s, "Нагорнов А.В. · Иргит Я.В. · Заречнев Н.В. · Громов С.С.", 0.85, 5.92, 6.4, 0.35, size=12.5, color=TEXT)
text(s, "Unity 6.4 · URP 2D · Windows x64", 0.85, 6.35, 5.0, 0.3, size=10.5, color=DIM)

# circular player portrait on title
s.shapes.add_picture(os.path.join(SHOTS, "avatar_nagornov.png"), Inches(8.0), Inches(1.35), width=Inches(4.35), height=Inches(4.35))
text(s, "ДУХ ЛЕСА", 8.05, 5.82, 4.2, 0.3, size=10, color=ACCENT, align=PP_ALIGN.CENTER, bold=True)
footer(s, 1)

# ---------------------------------------------------------------- 02 team
s = prs.slides.add_slide(BLANK)
add_bg(s, "bg_section.png")
kicker(s, "КОМАНДА")
title(s, "Кто делал лес")
team = [
    ("avatar_nagornov.png", "Нагорнов А.В.", "Тимлид · геймдизайн", "Игровой цикл, архитектура,\nнарратив, сборка и защита", ACCENT),
    ("avatar_irgit.png", "Иргит Я.В.", "Художник · аниматор · звук", "Процедурные модели, анимации,\nвизуал и музыка", GOLD),
    ("avatar_zarechnev.png", "Заречнев Н.В.", "Левел-дизайн · UI/UX", "Биом, маршрут, карта,\nинтерфейс и баланс", MOSS),
    ("avatar_gromov.png", "Громов С.С.", "AI · DevOps", "Враги, босс, сохранения,\nтесты и Windows-билд", PURPLE),
]
xs = [0.62, 3.72, 6.82, 9.92]
for (avatar, name, role, desc, color), x in zip(team, xs):
    panel(s, x, 1.9, 2.85, 4.72, PANEL, BORDER, 0.06)
    s.shapes.add_picture(os.path.join(SHOTS, avatar), Inches(x + 0.42), Inches(2.1), width=Inches(2.0), height=Inches(2.0))
    text(s, name, x + 0.2, 4.25, 2.45, 0.3, size=15, color=TEXT, bold=True, align=PP_ALIGN.CENTER)
    text(s, role, x + 0.2, 4.63, 2.45, 0.28, size=10.5, color=color, bold=True, align=PP_ALIGN.CENTER)
    text(s, desc, x + 0.2, 5.02, 2.45, 0.8, size=10.5, color=DIM, align=PP_ALIGN.CENTER, line=1.05)
text(s, "Четыре роли, один вертикальный срез: код, арт, уровень и звук делались параллельно.",
     0.8, 6.78, 11.7, 0.28, size=11.5, color=DIM, align=PP_ALIGN.CENTER)
footer(s, 2)

# ---------------------------------------------------------------- 03 goal/tasks
s = prs.slides.add_slide(BLANK)
add_bg(s, "bg_section.png")
kicker(s, "ЦЕЛЬ И ЗАДАЧИ")
title(s, "Собрать цельный вертикальный срез")
panel(s, 0.72, 1.85, 5.1, 4.95, PANEL, BORDER, 0.05)
text(s, "ЦЕЛЬ", 1.0, 2.05, 1.2, 0.25, size=10, color=GOLD, bold=True)
text(s, "Один биом,\nкоторый проходится\nза 15–25 минут", 1.0, 2.42, 4.5, 1.55, size=27, color=TEXT, font=TITLE_FONT, bold=True, line=0.98)
text(s, "От старта до босса: с прогрессией, сохранениями, картой и готовым Windows-билдом. Не «демо-сцена», а законченный игровой цикл.",
     1.0, 4.25, 4.4, 1.7, size=14, color=DIM, line=1.15)
text(s, "Критерий приёмки: играбельно без Unity, стабильные 60 FPS, нет блокеров.",
     1.0, 6.02, 4.4, 0.55, size=10.5, color=ACCENT, line=1.05)

text(s, "МИНИМУМ", 6.35, 1.95, 2.4, 0.25, size=10, color=ACCENT, bold=True)
mini = ["Полный цикл: меню → биом → босс", "6 способностей и 3 колодца", "4 врага + босс с 3 фазами",
        "HUD, карта, пауза, настройки", "Сохранение через Soul Link", "Windows x64 билд"]
bullets(s, mini, 6.35, 2.36, 2.85, size=12.5, gap=0.47)

text(s, "МАКСИМУМ", 9.55, 1.95, 2.4, 0.25, size=10, color=GOLD, bold=True)
maxi = ["5 биомов и 21 враг", "4–5 боссов", "Крафт «Осколков Духа»", "Достижения", "Локализация"]
bullets(s, maxi, 9.55, 2.36, 3.1, size=12.5, gap=0.52, marker=GOLD)
text(s, "В MVP вошёл минимум;\nмаксимум — план развития.", 9.55, 5.35, 3.0, 0.6, size=10.5, color=DIM, line=1.1)
footer(s, 3)

# ---------------------------------------------------------------- 04 relevance
s = prs.slides.add_slide(BLANK)
add_bg(s, "bg_section.png")
kicker(s, "АКТУАЛЬНОСТЬ")
title(s, "Короткая, но цельная")
bullets(s, [
    "Метроидвании популярны, но крупные проекты делаются годами, а небольшие часто остаются набором механик без цельного маршрута.",
    "Наша ниша — законченный 15–25-минутный срез на русском: понятная прогрессия, запоминающийся биом и босс.",
    "Всё собрано на процедурном арте и звуке: проект не зависит от закупки ассетов и легко масштабируется.",
], 0.78, 1.9, 6.2, size=14.5, gap=1.12)

panel(s, 7.35, 1.85, 5.25, 4.9, PANEL, BORDER, 0.05)
text(s, "ЧЕМ ОТЛИЧАЕМСЯ", 7.65, 2.05, 3.0, 0.25, size=10, color=ACCENT, bold=True)
rows = [("15–25", "минут — полный проход"), ("6", "способностей в одном биоме"), ("5", "элементов платформинга"), ("3", "колодца Soul Link")]
for i, (num, label) in enumerate(rows):
    yy = 2.52 + i * 1.0
    text(s, num, 7.65, yy, 1.0, 0.5, size=27, color=GOLD, font=TITLE_FONT, bold=True)
    text(s, label, 8.75, yy + 0.1, 3.4, 0.35, size=12.5, color=TEXT)
    rect(s, 7.65, yy + 0.78, 4.45, 0.015, BORDER, None, 0, MSO_SHAPE.RECTANGLE)
text(s, "Hollow Knight · Ori · Celeste — ориентиры по ощущению, а не по масштабу.", 7.65, 6.15, 4.5, 0.4, size=9.5, color=DIM, line=1.05)
footer(s, 4)

# ---------------------------------------------------------------- 05 tools
s = prs.slides.add_slide(BLANK)
add_bg(s, "bg_section.png")
kicker(s, "ИНСТРУМЕНТЫ РАЗРАБОТКИ")
title(s, "Всё собрано в Unity 6.4")
cards = [
    ("◈", "Unity 6.4", "Редактор, сцены, сборка"),
    ("▧", "URP 2D", "Спрайты, свет, камера"),
    ("{ }", "C#", "Игровая логика и состояния"),
    ("⌨", "Input System", "Клавиатура и геймпад"),
    ("⑂", "Git / GitHub", "Ветки, ревью, история"),
    ("✦", "Procedural", "Арт, звук, уровень кодом"),
]
for i, (glyph, name, note) in enumerate(cards):
    col, row = i % 3, i // 3
    x = 0.85 + col * 4.05
    y = 1.9 + row * 1.95
    panel(s, x, y, 3.7, 1.65, PANEL2, BORDER, 0.07)
    text(s, glyph, x + 0.22, y + 0.18, 0.6, 0.55, size=22, color=ACCENT, font=TITLE_FONT)
    text(s, name, x + 0.95, y + 0.25, 2.5, 0.3, size=15, color=TEXT, bold=True)
    text(s, note, x + 0.95, y + 0.65, 2.5, 0.3, size=11, color=DIM)
    why = ["быстрый прототип 2D", "свет и слои", "быстрые итерации",
           "ПК и геймпад", "ветки под задачи", "ноль внешних ассетов"][i]
    text(s, why, x + 0.95, y + 1.08, 2.5, 0.25, size=8.5, color=ACCENT)
text(s, "Ни одного внешнего ассета: спрайты, анимации, звуки и геометрия биома генерируются кодом.",
     0.85, 6.62, 11.6, 0.3, size=11.5, color=ACCENT, align=PP_ALIGN.CENTER)
footer(s, 5)

# ---------------------------------------------------------------- 06 world
s = prs.slides.add_slide(BLANK)
add_bg(s, "bg_section.png")
kicker(s, "ПРОТОТИП · МИР")
title(s, "Один биом, 10 связанных комнат")
text(s, "МАРШРУТ", 0.8, 1.9, 2.0, 0.25, size=10, color=GOLD, bold=True)
route = ["Лесная колыбель", "Мшистый колодец", "Кривой сук", "Ветви-мосты", "Древо-хранитель",
         "Сердце леса", "Затонувшая роща", "Терновый алтарь", "Корни", "Логово Стража"]
for i, r in enumerate(route):
    yy = 2.3 + i * 0.42
    text(s, f"{i+1:02d}", 0.8, yy, 0.35, 0.25, size=9, color=DIM)
    text(s, r, 1.18, yy - 0.02, 2.5, 0.28, size=11.5, color=TEXT)
text(s, "10 комнат · 3 колодца · 5 элементов\nплатформинга · 4 врага + босс", 0.8, 6.6, 3.0, 0.55, size=9.5, color=DIM, line=1.05)

panel(s, 4.25, 1.85, 8.35, 4.3, PANEL, BORDER, 0.04)
pic_fit(s, "map.png", 4.45, 2.02, 7.95, 3.95, border=False)
text(s, "Карта в игре: открытые комнаты, колодцы, босс и маркер игрока", 4.5, 6.14, 7.8, 0.3, size=9.5, color=DIM, align=PP_ALIGN.CENTER)
footer(s, 6)

# ---------------------------------------------------------------- 07 gameplay
s = prs.slides.add_slide(BLANK)
add_bg(s, "bg_section.png")
kicker(s, "ПРОТОТИП · ЯДРО")
title(s, "Шесть способностей, один маршрут")
panel(s, 0.72, 1.85, 7.0, 4.7, PANEL, BORDER, 0.04)
pic_fit(s, "gameplay_models.png", 0.9, 2.05, 6.65, 4.25, border=False)
text(s, "Стартовая роща: дух, колодец, святыня и первый враг", 0.9, 6.38, 6.65, 0.25, size=9, color=DIM, align=PP_ALIGN.CENTER)

abilities = [("⤒", "Двойной прыжок", "вертикальные маршруты"), ("✦", "Лазание по мху", "стены и шахты"),
             ("»", "Рывок", "8 направлений, 2 заряда"), ("⌁", "Парение", "планирование и перелёты"),
             ("◉", "Bash", "отражение снарядов"), ("◎", "Крюк-кошка", "Swing и Pull")]
for i, (g, name, note) in enumerate(abilities):
    col, row = i % 2, i // 2
    x = 8.05 + col * 2.55
    y = 1.88 + row * 1.35
    panel(s, x, y, 2.4, 1.2, PANEL2, BORDER, 0.08)
    text(s, g, x + 0.14, y + 0.14, 0.4, 0.4, size=17, color=ACCENT, font=TITLE_FONT)
    text(s, name, x + 0.55, y + 0.12, 1.75, 0.3, size=10.5, color=TEXT, bold=True)
    text(s, note, x + 0.55, y + 0.46, 1.75, 0.45, size=8.5, color=DIM, line=1.0)
text(s, "Способности открываются святынями и сохраняются в прогрессе; каждая меняет доступный маршрут.",
     8.05, 6.1, 4.9, 0.55, size=9.5, color=ACCENT, line=1.05)
footer(s, 7)

# ---------------------------------------------------------------- 08 platforming
s = prs.slides.add_slide(BLANK)
add_bg(s, "bg_section.png")
kicker(s, "ПРОТОТИП · ПЛАТФОРМИНГ")
title(s, "Пять элементов платформинга")
elements = [
    ("⌁", "Пропадающие\nплатформы", "Мост исчезает под ногами —\nдвигайся без паузы.", GOLD),
    ("↯", "Антигравитация", "Верх и низ меняются местами:\nпрыжок, рывок и крюк работают.", PURPLE),
    ("↑", "Потоки и батуты", "Ветер несёт вперёд,\nбатут выбрасывает вверх.", CYAN),
    ("❄", "Лёд и мёд", "Лёд разгоняет, мёд тормозит\nи меняет прыжок.", ACCENT),
    ("◎", "Крюки-кошки", "Swing для катания,\nPull — для подтягивания.", MOSS),
]
for i, (glyph, name, note, color) in enumerate(elements):
    x = 0.66 + i * 2.52
    panel(s, x, 1.92, 2.32, 4.65, PANEL2, BORDER, 0.06)
    text(s, glyph, x + 0.18, 2.12, 0.7, 0.7, size=26, color=color, font=TITLE_FONT)
    text(s, name, x + 0.18, 2.95, 1.95, 0.65, size=13.5, color=TEXT, bold=True, line=1.0)
    text(s, note, x + 0.18, 3.75, 1.95, 1.4, size=9.5, color=DIM, line=1.12)
    where = ["Ветви-мосты / Сердце", "Древо-хранитель", "Кривой сук / Роща",
             "Ветви-мосты / Башня", "Ветви-мосты / Алтарь"][i]
    text(s, "ГДЕ: " + where.upper(), x + 0.18, 5.65, 1.95, 0.45, size=7.2, color=color, bold=True, line=1.0)
text(s, "Элементы расставлены в биоме и подписаны в сцене-превью; проходимость проверена аудитом.",
     0.8, 6.72, 11.8, 0.25, size=10, color=DIM, align=PP_ALIGN.CENTER)
footer(s, 8)

# ---------------------------------------------------------------- 09 characters
s = prs.slides.add_slide(BLANK)
add_bg(s, "bg_section.png")
kicker(s, "ПРОТОТИП · ОБИТАТЕЛИ")
title(s, "Дух и четыре стража")
# player card
panel(s, 0.7, 1.85, 4.15, 4.7, PANEL, BORDER, 0.05)
pic_fit(s, "gameplay_player.png", 0.85, 2.0, 3.85, 3.2, border=False)
text(s, "ДУХ ЛЕСА", 0.9, 5.38, 3.75, 0.25, size=10, color=ACCENT, bold=True)
text(s, "Многослойный силуэт, плащ, шарф,\nглаза, squash и шлейф", 0.9, 5.68, 3.75, 0.6, size=9.5, color=DIM, line=1.05)

enemies = [("models_crawler.png", "Мшистый жук"), ("models_spitter.png", "Плевун"),
           ("models_charger.png", "Рогач"), ("models_flyer.png", "Мотылёк")]
for i, (img, name) in enumerate(enemies):
    col, row = i % 2, i // 2
    x = 5.1 + col * 3.0
    y = 1.85 + row * 2.35
    panel(s, x, y, 2.8, 2.15, PANEL2, BORDER, 0.06)
    pic_fit(s, img, x + 0.12, y + 0.12, 2.56, 1.55, border=False)
    text(s, name, x + 0.14, y + 1.75, 2.5, 0.25, size=10.5, color=TEXT, bold=True)

panel(s, 11.1, 1.85, 1.55, 4.7, PANEL, BORDER, 0.06)
# boss vertical crop card
pic_fit(s, "models_boss.png", 11.2, 1.98, 1.35, 3.25, border=False)
text(s, "ДРЕВНИЙ\nСТРАЖ", 11.1, 5.38, 1.55, 0.6, size=9.5, color=PURPLE, bold=True, align=PP_ALIGN.CENTER, line=1.0)
text(s, "3 фазы", 11.1, 6.05, 1.55, 0.25, size=9, color=DIM, align=PP_ALIGN.CENTER)
footer(s, 9)

# ---------------------------------------------------------------- 10 architecture
s = prs.slides.add_slide(BLANK)
add_bg(s, "bg_section.png")
kicker(s, "АРХИТЕКТУРА")
title(s, "Одна сцена, собранная из кода")
panel(s, 0.7, 1.85, 8.1, 4.85, PANEL, BORDER, 0.04)
# diagram boxes
b1 = rect(s, 3.0, 2.1, 3.4, 0.55, PANEL2, ACCENT, 0.08)
text(s, "GameBootstrap", 3.0, 2.18, 3.4, 0.3, size=13, color=ACCENT, bold=True, align=PP_ALIGN.CENTER)
boxes = [
    ("GameManager", 1.25, 3.15, 2.25, "состояния, прогресс, сцены"),
    ("LevelBuilder", 3.75, 3.15, 2.25, "10 комнат, враги, декор"),
    ("UIRoot", 6.25, 3.15, 2.25, "HUD, меню, карта, навыки"),
    ("Player", 1.25, 4.45, 2.25, "Controller · Motor · Health"),
    ("SaveSystem", 3.75, 4.45, 2.25, "JSON в persistentDataPath"),
    ("Audio / VFX", 6.25, 4.45, 2.25, "процедурные звуки и частицы"),
]
for name, x, y, w, note in boxes:
    rect(s, x, y, w, 0.9, PANEL2, BORDER, 0.08)
    text(s, name, x + 0.1, y + 0.12, w - 0.2, 0.28, size=11, color=TEXT, bold=True, align=PP_ALIGN.CENTER)
    text(s, note, x + 0.1, y + 0.45, w - 0.2, 0.3, size=8, color=DIM, align=PP_ALIGN.CENTER)
# connectors
for x in (4.7, 4.7, 4.7):
    pass
rect(s, 4.62, 2.68, 0.02, 0.42, BORDER, None, 0, MSO_SHAPE.RECTANGLE)
rect(s, 1.2, 2.82, 5.95, 0.02, BORDER, None, 0, MSO_SHAPE.RECTANGLE)
rect(s, 4.62, 3.68, 0.02, 0.72, BORDER, None, 0, MSO_SHAPE.RECTANGLE)
rect(s, 1.2, 4.02, 5.95, 0.02, BORDER, None, 0, MSO_SHAPE.RECTANGLE)

text(s, "ПРИНЦИПЫ", 9.15, 1.95, 2.5, 0.25, size=10, color=GOLD, bold=True)
bullets(s, [
    "Forest.unity содержит только Game + GameBootstrap",
    "Мир строится в Awake — сцена не хранит километры YAML",
    "Player FSM: Normal, Dash, WallSlide, Climb, Grapple, Bash",
    "События связывают здоровье, UI и сохранения",
    "Один ScriptableObject с числами движения",
], 9.15, 2.38, 3.45, size=10.5, gap=0.78)
text(s, "Assets/Scripts/Core · Level · Player · Combat · World · UI",
     9.15, 6.32, 3.5, 0.3, size=8, color=DIM)
footer(s, 10)

# ---------------------------------------------------------------- 11 save/progress
s = prs.slides.add_slide(BLANK)
add_bg(s, "bg_section.png")
kicker(s, "СИСТЕМА ПРОГРЕССА")
title(s, "Soul Link: смерть — не конец")
panel(s, 0.72, 1.85, 5.2, 4.9, RGBColor(0x07, 0x15, 0x17), BORDER, 0.04)
text(s, "save.json", 0.95, 2.0, 2.0, 0.25, size=9, color=GOLD, bold=True)
code = '''{
  "health": 5,
  "maxHealth": 5,
  "energy": 100,
  "abilities": 63,
  "spawnX": 91,
  "spawnY": 14.2,
  "checkpointId": "wind",
  "flags": [
    "checkpoint:wind",
    "shrine:dash",
    "wall:boss_gate"
  ],
  "rooms": ["start", "shaft", "..."]
}'''
text(s, code, 0.95, 2.35, 4.65, 3.9, size=10.5, color=RGBColor(0xC9, 0xE8, 0xD9), font=MONO_FONT, line=1.08)

bullets(s, [
    "Три Духовных Колодца: старт, сердце леса, затонувшая роща",
    "Флаги мира: святыни, стены, босс, открытые комнаты",
    "Смерть возвращает к последнему колодцу без потери прогресса",
    "Файл лежит в Application.persistentDataPath",
], 6.35, 1.95, 6.0, size=12.5, gap=0.78)
pic_fit(s, "skill_tree.png", 6.4, 4.85, 5.95, 1.55, border=True)
text(s, "Древо навыков: атака, фокус, Bash", 6.45, 6.48, 5.8, 0.25, size=8.5, color=DIM)
footer(s, 11)

# ---------------------------------------------------------------- 12 performance/QA
s = prs.slides.add_slide(BLANK)
add_bg(s, "bg_section.png")
kicker(s, "ТЕСТИРОВАНИЕ И ОПТИМИЗАЦИЯ")
title(s, "Профилирование и проверка уровня")
panel(s, 0.62, 1.9, 5.85, 3.55, PANEL, BORDER, 0.04)
pic_fit(s, "profiler_before.png", 0.75, 2.03, 5.6, 3.25, border=False)
text(s, "ДО · 0.73 мс · ~1000 FPS", 0.75, 5.48, 5.6, 0.25, size=9, color=DANGER, bold=True, align=PP_ALIGN.CENTER)
panel(s, 6.82, 1.9, 5.85, 3.55, PANEL, BORDER, 0.04)
pic_fit(s, "profiler_after.png", 6.95, 2.03, 5.6, 3.25, border=False)
text(s, "ПОСЛЕ · 0.50 мс · ~1330 FPS", 6.95, 5.48, 5.6, 0.25, size=9, color=MOSS, bold=True, align=PP_ALIGN.CENTER)

stats = [("0 B", "GC Alloc / кадр"), ("67/67", "поверхностей достижимы"), ("0", "изолированных зон"), ("100 МБ", "Windows-билд")]
for i, (num, label) in enumerate(stats):
    x = 0.7 + i * 3.02
    text(s, num, x, 5.95, 2.5, 0.4, size=21, color=GOLD, font=TITLE_FONT, bold=True)
    text(s, label, x, 6.36, 2.7, 0.25, size=8.5, color=DIM)
text(s, "Исправлено: пересборка Canvas, GetComponent в ветре, 50 уникальных текстур фона, дублирующие потолки уровня.",
     0.72, 6.78, 11.9, 0.25, size=8.5, color=ACCENT, align=PP_ALIGN.CENTER)
footer(s, 12)

# ---------------------------------------------------------------- 13 QR / build
s = prs.slides.add_slide(BLANK)
add_bg(s, "bg_section.png")
kicker(s, "ЗАПУСК")
title(s, "Соберите лес сами")
text(s, "ИСХОДНИКИ И ИНСТРУКЦИЯ", 0.85, 1.95, 4.5, 0.25, size=10, color=GOLD, bold=True)
text(s, "github.com/BlackSwordTm/Not_Ori", 0.85, 2.3, 5.6, 0.35, size=16, color=TEXT, bold=True)
text(s, "Наведите камеру телефона на QR-код — репозиторий, README и история коммитов.",
     0.85, 2.78, 4.9, 0.6, size=11.5, color=DIM, line=1.1)

build_rows = [("Билд", "Builds/Windows/NotOri.exe"), ("Версия", "Unity 6.4 · URP 2D · x64"), ("Размер", "~100 МБ"), ("Запуск", "NotOri.exe")]
for i, (k, v) in enumerate(build_rows):
    yy = 3.62 + i * 0.6
    text(s, k, 0.85, yy, 1.0, 0.25, size=9, color=DIM)
    text(s, v, 1.95, yy - 0.02, 3.9, 0.28, size=10.5, color=TEXT, font=MONO_FONT if i == 0 else BODY_FONT)

text(s, "УПРАВЛЕНИЕ", 0.85, 6.0, 2.0, 0.25, size=9, color=ACCENT, bold=True)
text(s, "A/D — движение   Space — прыжок   Shift — рывок   J — удар   E — крюк   Q — лечение   M — карта",
     0.85, 6.3, 5.3, 0.4, size=8.5, color=DIM, line=1.1)

# white QR card
panel(s, 7.55, 1.8, 4.9, 5.05, RGBColor(0xF4, 0xFB, 0xF7), RGBColor(0xD5, 0xE8, 0xDD), 0.06)
s.shapes.add_picture(os.path.join(SHOTS, "qr_repo.png"), Inches(8.0), Inches(2.1), width=Inches(3.95), height=Inches(3.95))
text(s, "QR · РЕПОЗИТОРИЙ", 7.8, 6.18, 4.4, 0.25, size=9, color=RGBColor(0x0E, 0x2A, 0x2E), bold=True, align=PP_ALIGN.CENTER)
text(s, "build не входит в git — соберите через Not Ori → Собрать Windows-билд", 7.8, 6.45, 4.4, 0.3, size=7.5, color=RGBColor(0x44, 0x65, 0x5C), align=PP_ALIGN.CENTER)
footer(s, 13)

# ---------------------------------------------------------------- 14 thanks
s = prs.slides.add_slide(BLANK)
add_bg(s, "bg_title.png")
kicker(s, "СПАСИБО ЗА ВНИМАНИЕ")
text(s, "Лес всё ещё жив", 0.82, 1.55, 8.5, 1.1, size=54, color=TEXT, font=TITLE_FONT, bold=True)
text(s, "NOT ORI · ДУХ ЛЕСА", 0.86, 2.72, 5.0, 0.35, size=14, color=GOLD, bold=True)
text(s, "Группа 231-339", 0.86, 3.25, 4.0, 0.3, size=11.5, color=ACCENT, bold=True)
text(s, "Нагорнов А.В. · Иргит Я.В. · Заречнев Н.В. · Громов С.С.", 0.86, 3.62, 7.0, 0.3, size=11, color=TEXT)
text(s, "Вопросы?", 0.86, 4.55, 4.0, 0.6, size=28, color=TEXT, font=TITLE_FONT, italic=True)
s.shapes.add_picture(os.path.join(SHOTS, "qr_repo.png"), Inches(9.25), Inches(1.7), width=Inches(3.0), height=Inches(3.0))
text(s, "github.com/BlackSwordTm/Not_Ori", 8.6, 4.9, 4.2, 0.3, size=9.5, color=DIM, align=PP_ALIGN.CENTER)
footer(s, 14)

prs.save(OUT)
print("saved", OUT, "slides", len(prs.slides))

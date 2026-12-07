import os
from pptx import Presentation
from pptx.util import Inches, Pt
from pptx.dml.color import RGBColor
from pptx.enum.text import PP_ALIGN, MSO_ANCHOR
from pptx.enum.shapes import MSO_SHAPE
from PIL import Image

ROOT = r"C:\Addons\Work\Unity\Projects\Not_Ori"
SHOTS = os.path.join(ROOT, "Docs", "screenshots")
OUT = os.path.join(ROOT, "Docs", "Not_Ori_Presentation.pptx")

BG = RGBColor(0x07, 0x16, 0x19)
PANEL = RGBColor(0x0E, 0x2A, 0x2E)
PANEL2 = RGBColor(0x12, 0x33, 0x36)
MINT = RGBColor(0x9B, 0xE8, 0xD8)
GREEN = RGBColor(0x8F, 0xE3, 0xA4)
GOLD = RGBColor(0xFF, 0xC4, 0x6B)
TEXT = RGBColor(0xE9, 0xF7, 0xF1)
DIM = RGBColor(0x93, 0xB4, 0xA9)
PURPLE = RGBColor(0xC0, 0x5C, 0xE0)
RED = RGBColor(0xE4, 0x57, 0x4C)

FONT = "Segoe UI"

prs = Presentation()
prs.slide_width = Inches(13.333)
prs.slide_height = Inches(7.5)


def bg(slide):
    shape = slide.shapes.add_shape(MSO_SHAPE.RECTANGLE, 0, 0, prs.slide_width, prs.slide_height)
    shape.fill.solid()
    shape.fill.fore_color.rgb = BG
    shape.line.fill.background()
    return shape


def accent_line(slide, left, top, width, color=MINT, height=0.045):
    shape = slide.shapes.add_shape(MSO_SHAPE.RECTANGLE, Inches(left), Inches(top), Inches(width), Inches(height))
    shape.fill.solid()
    shape.fill.fore_color.rgb = color
    shape.line.fill.background()


def text(slide, value, left, top, width, height, size=18, color=TEXT, bold=False,
         align=PP_ALIGN.LEFT, anchor=MSO_ANCHOR.TOP, spacing=1.0):
    box = slide.shapes.add_textbox(Inches(left), Inches(top), Inches(width), Inches(height))
    tf = box.text_frame
    tf.word_wrap = True
    tf.margin_left = 0
    tf.margin_right = 0
    tf.margin_top = 0
    tf.margin_bottom = 0
    tf.vertical_anchor = anchor
    p = tf.paragraphs[0]
    p.alignment = align
    p.line_spacing = spacing
    run = p.add_run()
    run.text = value
    run.font.name = FONT
    run.font.size = Pt(size)
    run.font.bold = bold
    run.font.color.rgb = color
    return box


def bullets(slide, items, left, top, width, height, size=16, color=TEXT, gap=7):
    box = slide.shapes.add_textbox(Inches(left), Inches(top), Inches(width), Inches(height))
    tf = box.text_frame
    tf.word_wrap = True
    tf.margin_left = 0
    tf.margin_right = 0
    tf.margin_top = 0
    tf.margin_bottom = 0
    for i, item in enumerate(items):
        p = tf.paragraphs[0] if i == 0 else tf.add_paragraph()
        p.space_after = Pt(gap)
        p.line_spacing = 1.02
        run = p.add_run()
        run.text = "•  " + item
        run.font.name = FONT
        run.font.size = Pt(size)
        run.font.color.rgb = color
    return box


def card(slide, left, top, width, height, fill=PANEL, line=None, radius=True):
    shape = slide.shapes.add_shape(
        MSO_SHAPE.ROUNDED_RECTANGLE if radius else MSO_SHAPE.RECTANGLE,
        Inches(left), Inches(top), Inches(width), Inches(height))
    shape.fill.solid()
    shape.fill.fore_color.rgb = fill
    if line is None:
        shape.line.fill.background()
    else:
        shape.line.color.rgb = line
        shape.line.width = Pt(1)
    shape.adjustments[0] = 0.08
    return shape


def header(slide, title, kicker=None, number=None):
    bg(slide)
    if kicker:
        text(slide, kicker.upper(), 0.75, 0.42, 8.0, 0.3, 11, MINT, True)
        text(slide, title, 0.72, 0.72, 11.8, 0.75, 32, TEXT, True)
        accent_line(slide, 0.75, 1.52, 1.15)
    else:
        text(slide, title, 0.72, 0.62, 11.8, 0.8, 34, TEXT, True)
        accent_line(slide, 0.75, 1.48, 1.15)
    if number is not None:
        text(slide, f"{number:02d}", 12.1, 6.9, 0.6, 0.3, 11, DIM, False, PP_ALIGN.RIGHT)


def add_pic(slide, name, left, top, max_w, max_h, border=True):
    path = os.path.join(SHOTS, name)
    iw, ih = Image.open(path).size
    scale = min(max_w / iw, max_h / ih)
    w, h = iw * scale, ih * scale
    l = left + (max_w - w) / 2
    t = top + (max_h - h) / 2
    if border:
        frame = slide.shapes.add_shape(MSO_SHAPE.ROUNDED_RECTANGLE,
                                       Inches(l - 0.05), Inches(t - 0.05),
                                       Inches(w + 0.1), Inches(h + 0.1))
        frame.fill.solid()
        frame.fill.fore_color.rgb = RGBColor(0x1A, 0x3A, 0x2E)
        frame.line.color.rgb = RGBColor(0x2C, 0x5A, 0x43)
        frame.line.width = Pt(1)
        frame.adjustments[0] = 0.04
    return slide.shapes.add_picture(path, Inches(l), Inches(t), width=Inches(w), height=Inches(h))


# ---------------------------------------------------------------- 1. title
s = prs.slides.add_slide(prs.slide_layouts[6])
bg(s)

for x, y, w, c, h in [
    (-1.2, 1.1, 5.2, MINT, 0.05),
    (-1.2, 1.25, 3.0, GREEN, 0.02),
    (10.4, 5.9, 4.2, MINT, 0.05),
]:
    accent_line(s, x, y, w, c, h)

text(s, "MVP · ПЕРВЫЙ БИОМ", 0.9, 1.55, 6.0, 0.35, 13, MINT, True)
text(s, "NOT ORI", 0.82, 1.95, 10.0, 1.25, 74, TEXT, True)
text(s, "Д У Х   Л Е С А", 0.88, 3.12, 8.0, 0.5, 25, MINT, False)
text(s, "2D-метроидвания о духе, который возвращает жизнь умирающему лесу.\n"
        "Играбельный вертикальный срез: движение, бой, босс, прогресс и сохранения.",
     0.9, 3.82, 6.7, 1.2, 16, TEXT)

for i, (value, label) in enumerate([("10", "комнат"), ("5", "врагов и босс"), ("6", "способностей")]):
    x = 0.9 + i * 2.15
    card(s, x, 5.12, 1.95, 0.78, PANEL)
    text(s, value, x + 0.16, 5.2, 0.55, 0.4, 18, MINT, True)
    text(s, label, x + 0.72, 5.27, 1.1, 0.3, 10, DIM)

text(s, "Громов С.С.  ·  Заречнев Н.В.  ·  Иргит Я.В.  ·  Нагорнов А.В.",
     0.9, 6.55, 9.5, 0.35, 13, DIM)
text(s, "Группа 231-339  ·  УПП  ·  2026", 0.9, 6.9, 6.0, 0.3, 11, DIM)

card(s, 8.35, 1.55, 4.35, 3.5, PANEL, RGBColor(0x2C, 0x5A, 0x43))
add_pic(s, "build_content.png", 8.45, 1.65, 4.15, 3.3, border=False)
text(s, "Собранный билд · главное меню", 8.5, 5.18, 4.1, 0.3, 10, DIM, False, PP_ALIGN.CENTER)

# ---------------------------------------------------------------- 2. concept
s = prs.slides.add_slide(prs.slide_layouts[6])
header(s, "Концепция", "о чём игра", 2)
text(s, "Лес умирает. Последний дух просыпается в колыбели корней и должен вернуть "
        "ему песню: пройти первый биом, найти утраченные способности и встретиться "
        "с Древним Стражем, который не хочет отпускать корни.",
     0.75, 1.85, 6.5, 1.35, 17)

items = [
    ("Исследование", "10 связанных комнат,\nсекреты и возврат в старые\nместа с новыми способностями.", GREEN),
    ("Платформинг", "Плавное управление:\nдвойной прыжок, лазание,\nрывок, парение, крюк.", MINT),
    ("Отклик", "Bash от врагов и снарядов —\nключевая механика\nголоволомок и боя.", GOLD),
]
for i, (title_, body_, col) in enumerate(items):
    x = 0.75 + i * 2.32
    card(s, x, 3.55, 2.15, 2.55, PANEL)
    accent_line(s, x + 0.18, 3.72, 0.55, col, 0.035)
    text(s, title_, x + 0.18, 3.9, 1.8, 0.4, 16, col, True)
    text(s, body_, x + 0.18, 4.38, 1.85, 1.5, 12, DIM)

# ---------------------------------------------------------------- 3. goal
s = prs.slides.add_slide(prs.slide_layouts[6])
header(s, "Цель MVP", "план-минимум из ЛР1", 3)
text(s, "Один полноценный биом, который можно пройти от старта до босса за 15–25 минут, "
        "с работающими механиками, прогрессом, сохранением и сборкой под PC.",
     0.75, 1.8, 6.6, 0.95, 17)

check = [
    "1 биом · 10 комнат · 3 Духовных Колодца",
    "6 способностей: двойной прыжок, лазание, рывок, парение, Bash, крюк",
    "5 элементов платформинга: пропадающие платформы, антигравитация, потоки/батуты, лёд/мёд, крюки",
    "4 типа врагов + босс с 3 фазами",
    "HP, энергия, сферы жизни/энергии, древо навыков",
    "Сохранение мира через Soul Link (JSON)",
    "HUD, карта, меню, пауза, настройки",
    "Windows x64 билд",
]
bullets(s, check, 0.75, 3.0, 5.7, 3.4, 14, TEXT, 8)

add_pic(s, "gameplay_start.png", 6.75, 1.75, 5.85, 4.7)
text(s, "Стартовая роща: колодец, святыня двойного прыжка, камень с лором.",
     6.8, 6.55, 5.7, 0.35, 10, DIM, False, PP_ALIGN.CENTER)

# ---------------------------------------------------------------- 4. audience
s = prs.slides.add_slide(prs.slide_layouts[6])
header(s, "Аудитория и рынок", "оценка перспективности · ЛР2", 4)

card(s, 0.75, 1.8, 5.55, 2.25, PANEL)
text(s, "Основная аудитория", 0.98, 1.98, 4.0, 0.3, 14, MINT, True)
text(s, "Игроки 16–35 лет, ценящие атмосферные приключения, музыку и красивый 2D. "
        "Любят исследование и истории, а не только бои. Готовы платить 600–1800 ₽.",
     0.98, 2.32, 5.05, 1.55, 13)

card(s, 0.75, 4.2, 5.55, 2.25, PANEL)
text(s, "Позиционирование", 0.98, 4.38, 4.0, 0.3, 14, GOLD, True)
text(s, "«Тёплая» метроидвания: светлый лес, эмоциональная история, акробатический "
        "платформинг и Bash вместо жёсткого соулс-боя.",
     0.98, 4.72, 5.05, 1.5, 13)

rows = [
    ("Проект", "Ниша", "Ключевое отличие"),
    ("Hollow Knight", "Соулс-метроидвания", "мрачно, сложный бой"),
    ("Ori (серия)", "Атмосферная метроидвания", "Bash, парение, музыка"),
    ("Prince of Persia: TLC", "AAA-платформинг", "дорого, коротко"),
    ("Наш MVP", "Светлая метроидвания", "Bash + эмоция + доступность"),
]
tbl_shape = s.shapes.add_table(len(rows), 3, Inches(6.75), Inches(1.8), Inches(5.85), Inches(2.9))
tbl = tbl_shape.table
tbl.columns[0].width = Inches(1.75)
tbl.columns[1].width = Inches(2.0)
tbl.columns[2].width = Inches(2.1)
for r, row in enumerate(rows):
    for c, value in enumerate(row):
        cell = tbl.cell(r, c)
        cell.text = value
        cell.fill.solid()
        cell.fill.fore_color.rgb = PANEL2 if r == 0 else (PANEL if r % 2 == 0 else BG)
        p = cell.text_frame.paragraphs[0]
        p.font.name = FONT
        p.font.size = Pt(10.5)
        p.font.bold = r == 0
        p.font.color.rgb = MINT if r == 0 else TEXT

text(s, "Рынок метроидваний растёт (CAGR ≈ 8.5%), но ниша лояльна. "
        "Выигрываем не масштабом, а качеством «ощущения» и цельным стилем.",
     6.75, 4.95, 5.85, 0.8, 12, DIM)

# ---------------------------------------------------------------- 5. RAD
s = prs.slides.add_slide(prs.slide_layouts[6])
header(s, "RAD вместо водопада", "модель жизненного цикла · ЛР3", 5)
text(s, "3 месяца · 4 человека · 600 часов · высокая неопределённость игрового дизайна. "
        "Требования меняются после каждого плейтеста — значит, нужен короткий цикл обратной связи.",
     0.75, 1.8, 11.8, 0.75, 16)

phases = [
    ("1", "Анализ и рамки", "MVP: 1 биом, 4 врага,\n6 способностей, босс"),
    ("2", "Прототип", "Белые блоки, проверка\n«ощущения» движения"),
    ("3", "Быстрая сборка", "Арт, AI, UI, звук —\nитерациями по 1–2 недели"),
    ("4", "Тест и сборка", "Плейтесты, отладка,\nфинальный билд"),
]
for i, (num, title_, body_) in enumerate(phases):
    x = 0.75 + i * 3.0
    card(s, x, 2.95, 2.75, 1.85, PANEL)
    text(s, num, x + 0.18, 3.08, 0.4, 0.35, 18, MINT, True)
    text(s, title_, x + 0.55, 3.1, 2.0, 0.35, 15, TEXT, True)
    text(s, body_, x + 0.2, 3.55, 2.35, 1.0, 11.5, DIM)
    if i < 3:
        text(s, "→", x + 2.78, 3.62, 0.3, 0.4, 20, MINT, True)

bullets(s, [
    "Команда 2–10 человек — ровно наш случай; роли совмещены.",
    "Прототип в первые 2–3 недели вместо трёх месяцев «вслепую».",
    "Изменения — часть процесса, а не сбой.",
], 0.75, 5.15, 7.0, 1.5, 13)

card(s, 8.15, 5.05, 4.45, 1.55, PANEL)
text(s, "Компенсация рисков RAD", 8.35, 5.2, 4.0, 0.3, 12, GOLD, True)
text(s, "Ядро архитектуры в 1-й месяц · замороженный бэклог · "
        "эволюционный прототип · Git-ветки и ревью.",
     8.35, 5.5, 4.0, 0.9, 10.5, DIM)

# ---------------------------------------------------------------- 6. architecture
s = prs.slides.add_slide(prs.slide_layouts[6])
header(s, "Архитектура", "технический стек и структура", 6)

boxes = [
    ("Core", "GameManager · состояния игры\nSaveSystem · SettingsStore", MINT),
    ("Player FSM", "Normal · Dash · WallSlide\nClimb · Grapple · Bash", GREEN),
    ("Combat / AI", "EnemyBase · 4 врага\nAncientGuardian · Projectile", RED),
    ("Level", "LevelBuilder · 10 комнат\nSoulLink · Shrine · Arena", GOLD),
    ("UI", "UIRoot: HUD, меню, карта\nдрево, настройки, экраны", MINT),
    ("Visual / Audio", "ArtLibrary · VFX · Camera\nAudioDirector (синтез)", PURPLE),
]
for i, (title_, body_, col) in enumerate(boxes):
    x = 0.75 + (i % 3) * 4.12
    y = 1.9 + (i // 3) * 2.0
    card(s, x, y, 3.85, 1.65, PANEL)
    accent_line(s, x + 0.2, y + 0.2, 0.5, col, 0.04)
    text(s, title_, x + 0.2, y + 0.34, 3.4, 0.35, 17, col, True)
    text(s, body_, x + 0.2, y + 0.8, 3.45, 0.75, 11.5, DIM)

text(s, "Unity 6.4  ·  URP 2D  ·  Input System  ·  C#  ·  JSON save  ·  Git",
     0.75, 6.1, 11.8, 0.4, 14, MINT, True)
text(s, "Сцена Forest содержит только GameBootstrap: мир собирается кодом, "
        "поэтому нет конфликтов в бинарных префабах и YAML сцены.",
     0.75, 6.55, 11.8, 0.45, 11.5, DIM)

# ---------------------------------------------------------------- 7. movement
s = prs.slides.add_slide(prs.slide_layouts[6])
header(s, "Движение духа", "ядро ощущения игры", 7)
add_pic(s, "gameplay_start.png", 0.75, 1.75, 6.9, 4.35)
text(s, "Стартовая роща: игрок, колодец, святыня и враг.", 0.8, 6.2, 6.8, 0.3, 10, DIM, False, PP_ALIGN.CENTER)

bullets(s, [
    "Двойной прыжок + variable jump height, coyote time, jump buffer.",
    "Рывок: 2 заряда, 8 направлений, отмена гравитации.",
    "Лазание по мху и скольжение по любым стенам.",
    "Парение: удержание прыжка в падении.",
    "Крюк-кошка: Swing (катание) и Pull (подтягивание с прокидом).",
    "Пять элементов платформинга: пропадающие платформы, антигравитация, потоки/батуты, лёд/мёд, крюки.",
], 7.9, 1.85, 4.65, 3.2, 12.5, TEXT, 7)

card(s, 7.9, 5.05, 4.65, 1.35, PANEL)
text(s, "Высота прыжка 3.2 юнита · рывок 3.8 · Bash 22 · "
        "макс. падение 30 · шаг физики 1/60",
     8.1, 5.2, 4.25, 1.0, 11, DIM)

# ---------------------------------------------------------------- 8. bash
s = prs.slides.add_slide(prs.slide_layouts[6])
header(s, "Отклик (Bash)", "ключевая механика", 8)
add_pic(s, "boss.png", 0.75, 1.7, 6.9, 4.55)

steps = [
    ("1", "Захват", "ближайший враг или снаряд в радиусе 7"),
    ("2", "Прицел", "мир замедляется до 0.08; угол крутится мышью/стиком"),
    ("3", "Отскок", "дух летит в выбранном направлении, цель — в противоположном"),
]
for i, (num, title_, body_) in enumerate(steps):
    y = 1.8 + i * 1.35
    text(s, num, 7.95, y, 0.4, 0.4, 20, GOLD, True)
    text(s, title_, 8.35, y, 3.9, 0.35, 16, TEXT, True)
    text(s, body_, 8.35, y + 0.32, 4.2, 0.8, 11.5, DIM)

text(s, "Bash восстанавливает воздушные заряды и отбивает снаряды: "
        "отражённый projectile начинает ранить врагов и босса.",
     7.95, 5.95, 4.7, 1.0, 12, MINT)

# ---------------------------------------------------------------- 9. enemies
s = prs.slides.add_slide(prs.slide_layouts[6])
header(s, "Враги", "4 типа · 1 летающий", 9)

enemies = [
    ("Мшистый жук", "Патрулирует платформу, разворачивается у края и стены. "
                    "Контактный урон, 2 HP.", GREEN),
    ("Плевун", "Сидит на месте, стреляет снарядами по дуге. "
               "Снаряды можно отбить Bash'ем. 3 HP.", PURPLE),
    ("Рогач", "Замечает игрока, делает разгон и оглушается о стену. "
              "Окно для урона. 5 HP.", RED),
    ("Мотылёк", "Летает вокруг дома, преследует духа. "
                "Лёгкий, но назойливый. 2 HP.", MINT),
]
for i, (title_, body_, col) in enumerate(enemies):
    x = 0.75 + (i % 2) * 6.05
    y = 1.8 + (i // 2) * 2.35
    card(s, x, y, 5.75, 2.05, PANEL)
    circle = s.shapes.add_shape(MSO_SHAPE.OVAL, Inches(x + 0.22), Inches(y + 0.32), Inches(0.55), Inches(0.55))
    circle.fill.solid()
    circle.fill.fore_color.rgb = col
    circle.line.fill.background()
    text(s, title_, x + 0.95, y + 0.3, 4.5, 0.35, 17, col, True)
    text(s, body_, x + 0.95, y + 0.72, 4.55, 1.1, 12, DIM)

text(s, "Все враги зарегистрированы в BashRegistry и роняют сущность для древа навыков.",
     0.75, 6.55, 11.8, 0.35, 11.5, DIM)

# ---------------------------------------------------------------- 10. boss
s = prs.slides.add_slide(prs.slide_layouts[6])
header(s, "Древний Страж", "босс биома · 3 фазы", 10)
add_pic(s, "boss.png", 0.75, 1.7, 6.9, 4.55)

phases = [
    ("Фаза 1", "Топот с ударными волнами и залпы снарядов.", GOLD),
    ("Фаза 2", "Быстрее, добавляет разгон и призыв мотыльков.", RED),
    ("Фаза 3", "Плотный поток атак; окна после топота и разгона.", PURPLE),
]
for i, (title_, body_, col) in enumerate(phases):
    y = 1.8 + i * 1.45
    card(s, 7.95, y, 4.6, 1.2, PANEL)
    text(s, title_, 8.15, y + 0.12, 1.2, 0.3, 13, col, True)
    text(s, body_, 8.15, y + 0.45, 4.2, 0.65, 11, DIM)

text(s, "Главный трюк: отбивать снаряды Bash'ем в Стража. "
        "Арена закрывается, после смерти игрока бой сбрасывается.",
     7.95, 6.0, 4.7, 0.9, 11.5, MINT)

# ---------------------------------------------------------------- 11. biome
s = prs.slides.add_slide(prs.slide_layouts[6])
header(s, "Первый биом", "от схемы к играбельному уровню", 11)
add_pic(s, "biome_concept.png", 0.6, 1.8, 4.3, 3.3)
text(s, "Исходная схема биома", 0.6, 5.2, 4.3, 0.3, 10, DIM, False, PP_ALIGN.CENTER)
add_pic(s, "map.png", 5.2, 1.8, 5.0, 3.3)
text(s, "Карта в игре: открытые комнаты и маркер игрока", 5.2, 5.2, 5.0, 0.3, 10, DIM, False, PP_ALIGN.CENTER)

text(s, "10 комнат: колыбель → шахта → кривой сук → ветви-мосты → башня → "
        "сердце леса → ветряная роща → алтарь → корни → арена.",
     10.45, 1.8, 2.45, 2.2, 11.5, TEXT)
text(s, "Маршрут построен вокруг способностей: каждая святыня открывает следующий участок.",
     10.45, 4.1, 2.45, 1.4, 11, DIM)

# ---------------------------------------------------------------- 12. progress
s = prs.slides.add_slide(prs.slide_layouts[6])
header(s, "Прогресс и сохранения", "метроидвания-петля", 12)
add_pic(s, "skill_tree.png", 6.8, 1.7, 5.85, 4.55)

bullets(s, [
    "Сферы жизни: +1 сердце к максимуму.",
    "Сферы энергии: +20 к максимуму.",
    "Сущность с врагов — валюта древа.",
    "4 ветки: живучесть, поток, урон, стоимость Bash.",
    "Soul Link: лечение, точка возрождения, запись JSON.",
    "T у колодца — быстрый переход между открытыми.",
], 0.75, 1.85, 5.75, 3.4, 13, TEXT, 9)

card(s, 0.75, 5.4, 5.75, 1.15, PANEL)
text(s, "Флаги мира (orb:, shrine:, wall:, checkpoint:, boss_defeated) "
        "применяются при сборке уровня — загрузка сразу корректна.",
     0.95, 5.55, 5.35, 0.85, 10.5, DIM)

# ---------------------------------------------------------------- 13. UI
s = prs.slides.add_slide(prs.slide_layouts[6])
header(s, "Интерфейс", "HUD · меню · карта · настройки", 13)
add_pic(s, "build_content.png", 0.65, 1.8, 5.9, 2.75, border=False)
add_pic(s, "settings.png", 6.8, 1.8, 5.9, 2.75, border=False)
text(s, "Главное меню и настройки", 0.65, 4.65, 5.9, 0.3, 10, DIM, False, PP_ALIGN.CENTER)
text(s, "Громкость, экран, тряска камеры, подсказки", 6.8, 4.65, 5.9, 0.3, 10, DIM, False, PP_ALIGN.CENTER)

bullets(s, [
    "HUD: здоровье, энергия, сущность, иконки способностей.",
    "Карта биома: открытые комнаты, текущая позиция.",
    "Пауза, смерть, победа — отдельные экраны.",
    "Тосты-подсказки и названия зон.",
], 0.75, 5.15, 11.6, 1.4, 12.5, TEXT, 5)

# ---------------------------------------------------------------- 14. risks
s = prs.slides.add_slide(prs.slide_layouts[6])
header(s, "Риски и тестирование", "план управления · ЛР7", 14)

rows = [
    ("Риск", "Проявление", "Мера"),
    ("Scope creep", "новые механики в процессе", "замороженный бэклог MVP"),
    ("Задержка ассетов", "программисты ждут арт", "процедурные плейсхолдеры"),
    ("Баги физики/AI", "Bash, застревания врагов", "ранние плейтесты, ревью кода"),
    ("Человеческий фактор", "сессия, болезнь", "буфер 11 недель, взаимозаменяемость"),
    ("Провал сборки", "билд не компилируется", "еженедельные билды, финальный тест"),
]
tbl_shape = s.shapes.add_table(len(rows), 3, Inches(0.75), Inches(1.8), Inches(7.1), Inches(3.9))
tbl = tbl_shape.table
tbl.columns[0].width = Inches(2.05)
tbl.columns[1].width = Inches(2.55)
tbl.columns[2].width = Inches(2.5)
for r, row in enumerate(rows):
    for c, value in enumerate(row):
        cell = tbl.cell(r, c)
        cell.text = value
        cell.fill.solid()
        cell.fill.fore_color.rgb = PANEL2 if r == 0 else (PANEL if r % 2 == 0 else BG)
        p = cell.text_frame.paragraphs[0]
        p.font.name = FONT
        p.font.size = Pt(10.5)
        p.font.bold = r == 0
        p.font.color.rgb = MINT if r == 0 else TEXT

card(s, 8.1, 1.8, 4.45, 1.4, PANEL)
text(s, "Что проверено", 8.3, 1.95, 3.9, 0.3, 13, MINT, True)
text(s, "Сборка Windows: Success · 100 МБ · 0 ошибок компиляции · "
        "запуск билда и меню проверены.",
     8.3, 2.28, 4.0, 0.8, 11, DIM)

card(s, 8.1, 3.45, 4.45, 2.25, PANEL)
text(s, "Ручные сценарии", 8.3, 3.6, 3.9, 0.3, 13, MINT, True)
text(s, "Новая игра · чекпоинт · продолжение · смерть/возрождение · "
        "Bash по снаряду · бой с боссом · победа · карта · древо · настройки.",
     8.3, 3.95, 4.0, 1.55, 11, DIM)

# ---------------------------------------------------------------- 15. results
s = prs.slides.add_slide(prs.slide_layouts[6])
header(s, "Результат", "MVP собран и играется", 15)

stats = [
    ("10", "комнат биома"),
    ("4 + 1", "врага и босс"),
    ("6", "способностей"),
    ("4", "ветки прокачки"),
    ("100 МБ", "Windows-билд"),
    ("0", "ошибок сборки"),
]
for i, (num, label) in enumerate(stats):
    x = 0.75 + (i % 3) * 4.12
    y = 1.85 + (i // 3) * 1.55
    card(s, x, y, 3.85, 1.25, PANEL)
    text(s, num, x + 0.2, y + 0.16, 1.7, 0.6, 30, MINT, True)
    text(s, label, x + 2.0, y + 0.38, 1.7, 0.5, 12, DIM)

text(s, "Что дальше (план-максимум)", 0.75, 5.05, 5.0, 0.35, 14, GOLD, True)
text(s, "5 биомов · 21 враг · 4–5 боссов · крафт «Осколков Духа» · "
        "саундтрек · достижения · скелетная анимация и финальный арт.",
     0.75, 5.4, 11.8, 0.7, 12.5, TEXT)

text(s, "Проект закрывает план-минимум ЛР1 и готов к защите и дальнейшей итерации.",
     0.75, 6.35, 11.8, 0.35, 11.5, DIM)

# ---------------------------------------------------------------- 16. team
s = prs.slides.add_slide(prs.slide_layouts[6])
header(s, "Команда", "роли из ЛР1", 16)
team = [
    ("Нагорнов А.В.", "Тимлид · программист · нарратив", "архитектура, физика, движение, сценарий", MINT),
    ("Иргит Я.В.", "Художник · аниматор · композитор", "стиль, фоны, персонажи, звук", GREEN),
    ("Заречнев Н.В.", "Левел-дизайнер · UI/UX", "биом, платформы, ловушки, HUD и меню", GOLD),
    ("Громов С.С.", "Программист AI · DevOps", "враги, босс, Git, сборки", RED),
]
for i, (name, role, body_, col) in enumerate(team):
    x = 0.75 + (i % 2) * 6.05
    y = 1.9 + (i // 2) * 2.1
    card(s, x, y, 5.75, 1.8, PANEL)
    accent_line(s, x + 0.2, y + 0.2, 0.45, col, 0.04)
    text(s, name, x + 0.2, y + 0.35, 5.2, 0.35, 16, TEXT, True)
    text(s, role, x + 0.2, y + 0.72, 5.2, 0.3, 11.5, col, True)
    text(s, body_, x + 0.2, y + 1.05, 5.2, 0.55, 11, DIM)

text(s, "Спасибо! Вопросы?", 0.75, 6.45, 11.8, 0.5, 22, MINT, True, PP_ALIGN.CENTER)

prs.save(OUT)
print("saved", OUT)

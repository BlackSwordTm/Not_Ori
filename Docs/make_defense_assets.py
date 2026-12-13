from PIL import Image, ImageDraw, ImageFilter, ImageOps
import math
import os
import random

ROOT = r"C:\Addons\Work\Unity\Projects\Not_Ori"
SHOTS = os.path.join(ROOT, "Docs", "screenshots")
W, H = 2000, 1125


def lerp(a, b, t):
    return tuple(int(a[i] + (b[i] - a[i]) * t) for i in range(3))


def make_background(path, title=False):
    top = (5, 17, 20)
    bottom = (18, 52, 50)
    img = Image.new("RGB", (W, H), top)
    px = img.load()
    for y in range(H):
        t = y / (H - 1)
        c = lerp(top, bottom, t ** 0.85)
        for x in range(W):
            px[x, y] = c

    draw = ImageDraw.Draw(img, "RGBA")

    # distant trunks and canopy
    random.seed(7 if title else 11)
    for side in (-1, 1):
        base_x = 80 if side < 0 else W - 80
        for k in range(4):
            x = base_x + side * k * 70
            width = 120 - k * 18
            draw.polygon([
                (x - width // 2, H),
                (x + width // 2, H),
                (x + width // 4, H * 0.2),
                (x - width // 4, H * 0.2),
            ], fill=(8, 30, 30, 160))

    # soft canopy blobs at top corners
    for i in range(18):
        x = random.randint(-100, 500) if i < 9 else random.randint(W - 500, W + 100)
        y = random.randint(-120, 140)
        r = random.randint(90, 220)
        draw.ellipse((x - r, y - r, x + r, y + r), fill=(6, 24, 24, 120))

    # fog bands
    for i in range(7):
        y = 300 + i * 105
        band = Image.new("RGBA", (W, 140), (0, 0, 0, 0))
        bd = ImageDraw.Draw(band)
        bd.ellipse((-200, 20, W + 200, 180), fill=(80, 170, 160, 7))
        band = band.filter(ImageFilter.GaussianBlur(22))
        img.paste(band, (0, y), band)

    # ground ledge
    ground_y = H - 86
    points = [(0, H), (0, ground_y + 20)]
    for x in range(0, W + 20, 20):
        yy = ground_y + int(math.sin(x * 0.015) * 9 + math.sin(x * 0.043) * 4)
        points.append((x, yy))
    points += [(W, H)]
    draw.polygon(points, fill=(7, 22, 21, 255))
    draw.line(points[1:-1], fill=(67, 128, 82, 120), width=5)

    # moss and roots on the ledge
    for x in range(0, W, 22):
        h = random.randint(3, 18)
        draw.line((x, ground_y + 2, x + random.randint(-6, 6), ground_y + h), fill=(76, 144, 96, 90), width=2)

    # fireflies
    for i in range(34):
        x = random.randint(20, W - 20)
        y = random.randint(80, H - 120)
        r = random.choice([2, 2, 3, 4])
        color = (255, 196, 107, 110) if i % 3 else (155, 238, 255, 90)
        glow = Image.new("RGBA", (50, 50), (0, 0, 0, 0))
        gd = ImageDraw.Draw(glow)
        gd.ellipse((25 - r * 4, 25 - r * 4, 25 + r * 4, 25 + r * 4), fill=color[:3] + (20,))
        glow = glow.filter(ImageFilter.GaussianBlur(8))
        img.paste(glow, (x - 25, y - 25), glow)
        draw.ellipse((x - r, y - r, x + r, y + r), fill=color)

    if title:
        # moon / spirit portal
        glow = Image.new("RGBA", (900, 900), (0, 0, 0, 0))
        gd = ImageDraw.Draw(glow)
        for r in range(390, 120, -18):
            a = int(4 + (390 - r) * 0.04)
            gd.ellipse((450 - r, 450 - r, 450 + r, 450 + r), fill=(110, 235, 225, a))
        glow = glow.filter(ImageFilter.GaussianBlur(24))
        img.paste(glow, (W - 980, 80), glow)

    # vignette
    vignette = Image.new("L", (W, H), 0)
    vd = ImageDraw.Draw(vignette)
    vd.ellipse((-W * 0.15, -H * 0.2, W * 1.15, H * 1.15), fill=255)
    vignette = vignette.filter(ImageFilter.GaussianBlur(180))
    dark = Image.new("RGBA", (W, H), (0, 0, 0, 135))
    img.paste(dark, (0, 0), ImageOps.invert(vignette))

    img.save(path, quality=95)


def avatar(src, out, center, zoom=1.0, ring=(155, 238, 255, 255)):
    im = Image.open(src).convert("RGB")
    cx, cy = center
    w, h = im.size
    side = min(w, h) * 0.42 / zoom
    box = (int(cx - side / 2), int(cy - side / 2), int(cx + side / 2), int(cy + side / 2))
    im = ImageOps.fit(im, (520, 520), method=Image.Resampling.LANCZOS, centering=(0.5, 0.5), bleed=0)
    # manual crop by box, then fit
    im = Image.open(src).convert("RGB").crop(box).resize((520, 520), Image.Resampling.LANCZOS)
    mask = Image.new("L", (520, 520), 0)
    ImageDraw.Draw(mask).ellipse((8, 8, 512, 512), fill=255)
    canvas = Image.new("RGBA", (560, 560), (0, 0, 0, 0))
    ring_draw = ImageDraw.Draw(canvas)
    ring_draw.ellipse((0, 0, 559, 559), fill=(8, 24, 24, 255), outline=ring, width=8)
    canvas.paste(im, (20, 20), mask)
    canvas.save(out)


os.makedirs(SHOTS, exist_ok=True)
make_background(os.path.join(SHOTS, "bg_title.png"), title=True)
make_background(os.path.join(SHOTS, "bg_section.png"), title=False)

avatar(os.path.join(SHOTS, "models_player.png"), os.path.join(SHOTS, "avatar_nagornov.png"), (800, 520), 1.05)
avatar(os.path.join(SHOTS, "models_spitter.png"), os.path.join(SHOTS, "avatar_irgit.png"), (800, 470), 1.0, (255, 196, 107, 255))
avatar(os.path.join(SHOTS, "models_charger.png"), os.path.join(SHOTS, "avatar_zarechnev.png"), (800, 500), 1.0, (143, 227, 164, 255))
avatar(os.path.join(SHOTS, "models_boss.png"), os.path.join(SHOTS, "avatar_gromov.png"), (800, 500), 1.05, (192, 92, 224, 255))

qr = os.path.join(SHOTS, "qr_try1.png")
if os.path.exists(qr):
    Image.open(qr).convert("RGB").save(os.path.join(SHOTS, "qr_repo.png"))

# кадр для карточки духа: без HUD и нижней подсказки
gameplay = os.path.join(SHOTS, "gameplay_models.png")
if os.path.exists(gameplay):
    im = Image.open(gameplay).convert("RGB")
    im.crop((180, 70, 1436, 880)).save(os.path.join(SHOTS, "gameplay_player.png"))

print("assets done")

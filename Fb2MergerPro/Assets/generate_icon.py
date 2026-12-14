#!/usr/bin/env python3
"""Генерація значка Fb2MergerPro: три маленькі книги зливаються в одну велику.

Запуск (потрібен Pillow):
    C:\\Python314\\python.exe generate_icon.py

Результат поряд зі скриптом:
    app-icon.png - майстер-версія 1024x1024
    app.ico      - мультирозмір 16..256 для вбудовування в exe та форму
    icon-preview.png - листівка для візуальної перевірки малих розмірів
"""
from pathlib import Path
import math

from PIL import Image, ImageDraw

OUT_DIR = Path(__file__).resolve().parent
SS = 2  # supersampling: малюємо удвічі більше, потім зменшуємо
SIZE = 1024 * SS

INK = (30, 41, 59)          # темно-синій контур
ORANGE = (249, 115, 22)
TEAL = (6, 182, 212)
VIOLET = (139, 92, 246)
ROYAL = (37, 99, 235)       # обкладинка великої книги
PAGES = (255, 248, 231)     # кремові сторінки
SPARK = (250, 204, 21)      # жовта іскра
ARROW = (249, 115, 22)


def rounded(draw, box, radius, **kw):
    draw.rounded_rectangle(box, radius=radius, **kw)


def draw_book(draw, box, cover, ink_w):
    """Книга фронтально: обкладинка, кремовий блок сторінок, лінії тексту."""
    x0, y0, x1, y1 = box
    w, h = x1 - x0, y1 - y0
    # тінь-обкладинка
    rounded(draw, box, w * 0.09, fill=cover, outline=INK, width=ink_w)
    # сторінки (зсунуті праворуч і догори — видно корінець обкладинки ліворуч і знизу)
    inset_x = w * 0.16
    page_box = (x0 + inset_x, y0 + h * 0.05, x1 - w * 0.045, y1 - h * 0.045)
    rounded(draw, page_box, w * 0.06, fill=PAGES, outline=INK, width=max(3, ink_w * 2 // 3))
    # лінії тексту на сторінках
    lx0, ly0, lx1, ly1 = page_box
    for i in range(3):
        yy = ly0 + (ly1 - ly0) * (0.30 + i * 0.17)
        draw.line([(lx0 + w * 0.08, yy), (lx1 - w * (0.22 if i == 2 else 0.10), yy)],
                  fill=(148, 163, 184), width=max(4, ink_w * 2 // 3))


def book_layer(w, h, cover):
    layer = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    draw_book(d, (ink_w(w), ink_w(w), w - ink_w(w), h - ink_w(w)), cover, ink_w(w))
    return layer


def ink_w(size):
    return max(6, int(size * 0.035))


def paste_rotated(base, layer, center, angle):
    rotated = layer.rotate(angle, resample=Image.BICUBIC, expand=True)
    x = int(center[0] - rotated.width / 2)
    y = int(center[1] - rotated.height / 2)
    base.alpha_composite(rotated, (x, y))


def bezier(p0, p1, p2, n=24):
    pts = []
    for i in range(n + 1):
        t = i / n
        x = (1 - t) ** 2 * p0[0] + 2 * (1 - t) * t * p1[0] + t ** 2 * p2[0]
        y = (1 - t) ** 2 * p0[1] + 2 * (1 - t) * t * p1[1] + t ** 2 * p2[1]
        pts.append((x, y))
    return pts


def arrow(draw, p0, p1, p2, width):
    pts = bezier(p0, p1, p2)
    draw.line(pts, fill=ARROW + (255,), width=width, joint="curve")
    # стрілка = наконечник за напрямком кривої в кінці
    (x1, y1), (x2, y2) = pts[-2], pts[-1]
    ang = math.atan2(y2 - y1, x2 - x1)
    head = width * 3.4
    for da in (math.radians(150), math.radians(-150)):
        ex = x2 + head * math.cos(ang + da)
        ey = y2 + head * math.sin(ang + da)
        draw.line([(x2, y2), (ex, ey)], fill=ARROW + (255,), width=width)
    draw.ellipse([x2 - width * 0.55, y2 - width * 0.55, x2 + width * 0.55, y2 + width * 0.55],
                 fill=ARROW + (255,))


def sparkle(draw, cx, cy, r, color=SPARK):
    pts = []
    for i in range(8):
        ang = math.pi / 4 * i - math.pi / 2
        rad = r if i % 2 == 0 else r * 0.32
        pts.append((cx + rad * math.cos(ang), cy + rad * math.sin(ang)))
    draw.polygon(pts, fill=color + (255,), outline=INK + (255,))
    draw.rounded_rectangle([cx - r * 0.34, cy - r * 0.34, cx + r * 0.34, cy + r * 0.34],
                           radius=r * 0.12, fill=color + (255,))


def main():
    img = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    s = SS

    # --- маленькі книги ліворуч (віялом) ---
    bw, bh = 300 * s, 390 * s
    cx, cy = 300 * s, 520 * s
    specs = [
        (VIOLET, (-95 * s, -120 * s), 16),
        (TEAL, (-150 * s, 10 * s), -4),
        (ORANGE, (-70 * s, 130 * s), -20),
    ]
    for color, (dx, dy), ang in specs:
        layer = book_layer(bw, bh, color)
        paste_rotated(img, layer, (cx + dx, cy + dy), ang)
    d = ImageDraw.Draw(img)

    # --- стрілки злиття до великої книги ---
    aw = 26 * s
    arrow(d, (430 * s, 400 * s), (520 * s, 370 * s), (600 * s, 430 * s), aw)
    arrow(d, (430 * s, 560 * s), (530 * s, 580 * s), (600 * s, 600 * s), aw)

    # --- велика книга праворуч ---
    draw_book(d, (610 * s, 170 * s, 950 * s, 850 * s), ROYAL, ink_w(340 * s))
    # закладка-стрічка
    bx0, by0, bx1 = 800 * s, 170 * s, 875 * s
    d.polygon([(bx0, by0), (bx1, by0), (bx1, by0 + 150 * s),
               ((bx0 + bx1) // 2, by0 + 105 * s), (bx0, by0 + 150 * s)],
              fill=ORANGE + (255,), outline=INK + (255,))

    # --- іскри ---
    sparkle(d, 575 * s, 290 * s, 62 * s)
    sparkle(d, 905 * s, 150 * s, 44 * s)
    d.ellipse([500 * s, 680 * s, 532 * s, 712 * s], fill=SPARK + (255,), outline=INK + (255,))

    master = img.resize((1024, 1024), Image.LANCZOS)
    master.save(OUT_DIR / "app-icon.png")
    master.save(OUT_DIR / "app.ico", format="ICO",
                sizes=[(16, 16), (24, 24), (32, 32), (48, 48), (64, 64), (128, 128), (256, 256)])

    # прев'ю малих розмірів на білому тлі
    preview = Image.new("RGBA", (1024, 256), (255, 255, 255, 255))
    x = 16
    for sz in (128, 64, 48, 32, 24, 16):
        thumb = master.resize((sz, sz), Image.LANCZOS)
        preview.alpha_composite(thumb, (x, 256 - sz - 16))
        x += sz + 20
    preview.save(OUT_DIR / "icon-preview.png")
    print("OK:", OUT_DIR / "app-icon.png", "|", OUT_DIR / "app.ico")


if __name__ == "__main__":
    main()

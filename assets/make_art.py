"""Detective Ohms pixel art: the full body, the bust, eight holiday costumes and the .exe icon.

Run:  python make_art.py
Writes:
  ../src/InputInspector.App/Art/OhmsArt.cs   sprite rows and colors for the program (one char = one pixel)
  app.ico, icon-256.png                       the program icon (head on a dark tile, silver edge)
  ohms-full-body.png, ohms-bust.png           reference images (10x and 12x)
The drawing code is the same as the concept sheet, so the program and the sheet always match.
"""
import os
from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
CS_OUT = os.path.join(HERE, "..", "src", "InputInspector.App", "Art", "OhmsArt.cs")


# ---------------- pixel canvas ----------------
class C:
    def __init__(s, w, h, pal): s.w, s.h, s.pal = w, h, pal; s.g = [["."] * w for _ in range(h)]
    def p(s, x, y, c):
        if 0 <= x < s.w and 0 <= y < s.h: s.g[y][x] = c
    def r(s, x0, y0, x1, y1, c):
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1): s.p(x, y, c)
    def circ(s, cx, cy, rad, c, ring=False):
        for y in range(cy - rad, cy + rad + 1):
            for x in range(cx - rad, cx + rad + 1):
                d = (x - cx) ** 2 + (y - cy) ** 2
                if d <= rad * rad + rad and (not ring or d >= (rad - 1) ** 2): s.p(x, y, c)
    def line(s, x0, y0, x1, y1, c):
        n = max(abs(x1 - x0), abs(y1 - y0), 1)
        for i in range(n + 1): s.p(round(x0 + (x1 - x0) * i / n), round(y0 + (y1 - y0) * i / n), c)
    def outline(s, oc="K"):
        out = [row[:] for row in s.g]
        for y in range(s.h):
            for x in range(s.w):
                if s.g[y][x] != ".": continue
                for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    xx, yy = x + dx, y + dy
                    if 0 <= xx < s.w and 0 <= yy < s.h and s.g[yy][xx] != ".": out[y][x] = oc; break
        s.g = out
    def img(s, k):
        im = Image.new("RGBA", (s.w * k, s.h * k), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
        for y, row in enumerate(s.g):
            for x, c in enumerate(row):
                if c != ".": d.rectangle([x * k, y * k, x * k + k - 1, y * k + k - 1], fill=s.pal[c] + (255,))
        return im


def inspector():
    pal = {"K": (10, 10, 12), "k": (24, 24, 28), "F": (58, 60, 68), "f": (40, 42, 48), "G": (182, 188, 196), "g": (128, 134, 144),
           "L": (255, 176, 0), "l": (255, 226, 130), "T": (76, 84, 98), "t": (54, 60, 72), "S": (220, 224, 230), "W": (240, 240, 240),
           "Z": (150, 152, 160)}
    c = C(46, 62, pal)
    # fur ushanka hat: crown, turned-up front flap with a metal badge, ear flaps down the sides
    c.r(14, 1, 29, 6, "F"); [c.p(x, y, "f") for y in range(2, 7, 2) for x in range(15 + y % 4, 29, 4)]
    c.r(12, 6, 31, 10, "Z"); [c.p(x, y, "F") for y in range(7, 11, 2) for x in range(13 + y % 4, 31, 4)]
    c.r(20, 7, 23, 9, "S"); c.r(21, 8, 22, 8, "g")
    c.r(9, 9, 12, 22, "Z"); c.r(31, 9, 34, 22, "Z"); [c.p(x, y, "F") for y in range(9, 23, 2) for x in (10, 32)]
    # boxy metal head: amber eye + magnifying monocle, grille mouth, bolts
    c.r(13, 11, 30, 24, "G"); c.r(29, 11, 30, 24, "g"); c.r(13, 11, 30, 11, "g")
    c.r(15, 14, 18, 16, "k"); c.r(16, 15, 17, 15, "L")
    c.circ(24, 15, 3, "k", ring=True); c.r(23, 14, 25, 16, "L"); c.p(23, 14, "l")
    c.r(15, 19, 28, 21, "k"); c.r(13, 18, 14, 19, "k"); c.r(29, 18, 30, 19, "k"); c.p(13, 17, "k"); c.p(30, 17, "k")   # big bristle mustache
    [c.p(x, 20, "f") for x in range(16, 28, 2)]
    c.r(11, 16, 12, 18, "S"); c.r(31, 16, 32, 18, "S")
    c.r(19, 25, 24, 26, "g")
    # trench coat with popped collar and belt
    c.r(10, 27, 33, 52, "T"); c.r(31, 27, 33, 52, "t")
    c.r(11, 26, 17, 31, "Z"); c.r(26, 26, 32, 31, "Z"); [c.p(x, y, "F") for y in range(27, 32, 2) for x in range(12 + y % 4, 33, 4) if not 18 <= x <= 25]; c.r(18, 27, 25, 30, "W"); c.r(21, 27, 22, 30, "k")
    c.r(21, 31, 22, 52, "t")
    for y in (34, 38, 46): c.p(19, y, "k"); c.p(24, y, "k")
    c.r(10, 41, 33, 42, "k"); c.r(19, 40, 24, 43, "g"); c.r(20, 41, 23, 42, "k")
    # left arm down with a claw hand, right arm raising the magnifying glass
    c.r(6, 27, 9, 47, "T"); c.r(6, 46, 9, 47, "t"); c.r(6, 48, 9, 50, "G"); c.p(6, 51, "G"); c.p(9, 51, "G")
    c.r(34, 27, 37, 37, "T"); c.r(34, 36, 37, 37, "t"); c.r(35, 34, 38, 36, "G")
    c.line(37, 33, 39, 27, "k"); c.line(38, 33, 40, 27, "k")
    c.circ(41, 21, 5, "S", ring=True); c.circ(41, 21, 3, "L"); c.r(39, 19, 40, 20, "l")
    # metal legs and shoes
    c.r(14, 53, 17, 57, "G"); c.r(26, 53, 29, 57, "G"); c.r(17, 53, 17, 57, "g"); c.r(29, 53, 29, 57, "g")
    c.r(12, 58, 18, 60, "k"); c.r(25, 58, 31, 60, "k")
    c.outline(); return c


# ---------------- holiday costumes ----------------
PAD = 14
X = {  # extra costume colors (chars not used by the base sprites)
    "0": (214, 40, 48), "1": (250, 250, 250), "2": (40, 150, 70), "3": (20, 100, 45), "4": (250, 205, 50), "5": (240, 110, 160),
    "6": (60, 90, 210), "7": (130, 84, 44), "8": (240, 140, 40), "9": (30, 30, 34), "@": (120, 170, 100), "#": (86, 128, 72),
    "$": (175, 205, 225), "%": (130, 160, 190), "&": (238, 232, 214), "*": (150, 154, 168), "+": (110, 116, 132),
    "=": (170, 120, 230), "?": (90, 200, 170), "!": (255, 240, 160), "<": (200, 150, 110), ">": (160, 60, 60), "~": (250, 180, 200),
    "^": (90, 60, 30), ":": (60, 160, 230), ";": (255, 120, 60),
}

class Look:
    """A padded copy of a sprite. Draw with base-sprite coordinates; layers get their own outline."""
    def __init__(s, base):
        s.pal = dict(base.pal); s.pal.update(X)
        s.c = C(base.w + 2 * PAD, base.h + 2 * PAD, s.pal)
        for y in range(base.h):
            for x in range(base.w): s.c.g[y + PAD][x + PAD] = base.g[y][x]
    def layer(s): return C(s.c.w, s.c.h, s.pal)
    def front(s, draw):
        l = s.layer(); draw(Pen(l)); l.outline(); s._merge(l, over=True)
    def behind(s, draw):
        l = s.layer(); draw(Pen(l)); l.outline(); s._merge(l, over=False)
    def _merge(s, l, over):
        for y in range(s.c.h):
            for x in range(s.c.w):
                if l.g[y][x] != "." and (over or s.c.g[y][x] == "."): s.c.g[y][x] = l.g[y][x]
    def recolor(s, mapping, box=None):
        for y in range(s.c.h):
            for x in range(s.c.w):
                bx, by = x - PAD, y - PAD
                if box and not (box[0] <= bx <= box[2] and box[1] <= by <= box[3]): continue
                if s.c.g[y][x] in mapping: s.c.g[y][x] = mapping[s.c.g[y][x]]
    def clear(s, x0, y0, x1, y1):
        s.c.r(x0 + PAD, y0 + PAD, x1 + PAD, y1 + PAD, ".")
    def img(s, k):
        bb = s.c.img(1).getbbox(); return s.c.img(k).crop(tuple(v * k for v in bb))

class Pen:
    def __init__(s, c): s.c = c
    def p(s, x, y, k): s.c.p(x + PAD, y + PAD, k)
    def r(s, x0, y0, x1, y1, k): s.c.r(x0 + PAD, y0 + PAD, x1 + PAD, y1 + PAD, k)
    def circ(s, x, y, rad, k, ring=False): s.c.circ(x + PAD, y + PAD, rad, k, ring)
    def line(s, x0, y0, x1, y1, k): s.c.line(x0 + PAD, y0 + PAD, x1 + PAD, y1 + PAD, k)
    def heart(s, x, y, k, big=False):
        if big:
            s.r(x + 1, y, x + 2, y, k); s.r(x + 4, y, x + 5, y, k); s.r(x, y + 1, x + 6, y + 2, k); s.r(x + 1, y + 3, x + 5, y + 3, k)
            s.r(x + 2, y + 4, x + 4, y + 4, k); s.p(x + 3, y + 5, k)
        else:
            s.p(x, y, k); s.p(x + 2, y, k); s.r(x, y + 1, x + 2, y + 1, k); s.p(x + 1, y + 2, k)
    def shamrock(s, x, y):
        for dx, dy in ((-2, 0), (1, 0), (0, -2)): s.r(x + dx, y + dy, x + dx + 1, y + dy + 1, "2")
        s.p(x, y + 2, "3"); s.p(x, y + 3, "3")
    def egg(s, x, y, k, band):
        s.r(x + 1, y, x + 2, y, k); s.r(x, y + 1, x + 3, y + 4, k); s.r(x + 1, y + 5, x + 2, y + 5, k); s.r(x, y + 3, x + 3, y + 3, band)
    def santa(s, x0, x1, base, tipx, tipy):
        for y in range(tipy, base):
            t = (y - tipy) / max(1, base - tipy)
            a = round(tipx + (x0 - tipx) * t); b = round(tipx + (x1 - tipx) * t)
            s.r(min(a, b), y, max(a, b), y, "0")
        s.r(x0 - 1, base, x1 + 1, base + 1, "1"); s.r(tipx - 1, tipy - 2, tipx + 1, tipy, "1")
    def party(s, cx, base, h=9):
        for y in range(base - h, base + 1):
            half = (y - (base - h)) * 4 // h
            s.r(cx - half, y, cx + half, y, "6" if (y // 2) % 2 else "5")
        s.r(cx - 1, base - h - 2, cx + 1, base - h - 1, "4")
    def bunny(s, xa, xb, base, h=10):
        for x in (xa, xb):
            s.r(x, base - h, x + 2, base, "1"); s.p(x + 1, base - h + 2, "~"); s.r(x + 1, base - h + 3, x + 1, base - 2, "~")
    def flag(s, x, y, w=8, h=6, pole=True):
        if pole: s.r(x - 1, y, x - 1, y + h + 8, "7")
        for i in range(h): s.r(x, y + i, x + w, y + i, "0" if i % 2 == 0 else "1")
        s.r(x, y, x + 3, y + 2, "6"); s.p(x + 1, y + 1, "1")
    def sparkler(s, x0, y0, x1, y1):
        s.line(x0, y0, x1, y1, "*")
        for dx, dy in ((0, -2), (2, 0), (-2, 0), (0, 2), (1, -1), (-1, 1), (1, 1), (-1, -1)): s.p(x1 + dx, y1 + dy, "4" if abs(dx) + abs(dy) == 2 else "!")

def ins(h):
    L = Look(inspector())
    if h == "halloween":   # Frankenstein robot: flat head, bolts, stitches
        L.clear(8, -PAD + 1, 35, 10); L.clear(9, 11, 12, 22); L.clear(31, 11, 34, 22)
        L.recolor({"G": "@", "g": "#"}, (13, 11, 30, 26))
        L.front(lambda p: (p.r(13, 5, 30, 10, "9"), [p.p(x, 11, "9") for x in range(14, 30, 3)], p.r(8, 17, 12, 19, "S"), p.r(31, 17, 35, 19, "S"),
                           p.line(16, 12, 22, 12, "9"), [p.p(x, 11, "9") for x in (17, 20)]))
    elif h == "christmas": # Father Frost: red coat + red fur hat with white trim, white beard
        L.recolor({"T": "0", "t": ">"}, (6, 27, 37, 52)); L.recolor({"F": "0", "f": ">"}, (12, 0, 31, 6)); L.recolor({"Z": "1", "F": "&"}, (9, 6, 34, 22))
        L.front(lambda p: (p.r(15, 22, 28, 30, "1"), p.r(17, 31, 26, 33, "1"), p.r(19, 34, 24, 35, "1"), p.r(10, 51, 33, 52, "1"), p.r(21, 36, 22, 52, "1")))
    elif h == "newyear":   # tinsel on the ushanka, sparkler
        L.front(lambda p: ([p.p(x, 6 + (x % 2), "4" if x % 3 else "0") for x in range(12, 32)], p.sparkler(7, 48, 2, 39)))
    elif h == "valentine": # heart-shaped magnifying lens
        L.front(lambda p: (p.circ(41, 21, 3, "~"), p.heart(38, 18, "5", True)))
    elif h == "stpatrick": # green ushanka, shamrock badge
        L.recolor({"F": "3", "f": "2", "Z": "2"}, (9, 0, 34, 22))
        L.front(lambda p: (p.r(19, 6, 24, 10, "4"), p.shamrock(21, 8)))
    elif h == "easter":    # painted eggs in an evidence bag
        L.front(lambda p: (p.r(0, 43, 11, 55, "$"), p.r(1, 44, 10, 54, "&"), p.egg(2, 47, "0", "4"), p.egg(6, 48, "6", "1"), p.r(0, 43, 11, 44, "0")))
    elif h == "july4":     # flag pin; studies a firework with his lens
        L.front(lambda p: (p.flag(24, 33, 6, 4, False), [p.p(41 + dx, 21 + dy, "!") for dx, dy in ((0, 0), (1, 1), (-1, -1), (1, -1), (-1, 1))]))
    elif h == "thanksgiving":  # evidence bag with a turkey feather
        L.front(lambda p: (p.r(0, 43, 11, 55, "$"), p.r(1, 44, 10, 54, "&"), p.line(3, 53, 8, 46, "^"), p.r(5, 46, 8, 50, "8"), p.r(4, 49, 6, 52, "7"), p.r(0, 43, 11, 44, "0")))
    return L


# ---------------- export ----------------
HOLIDAYS = [("None", None), ("Halloween", "halloween"), ("Christmas", "christmas"), ("NewYear", "newyear"),
            ("Valentine", "valentine"), ("StPatrick", "stpatrick"), ("Easter", "easter"), ("July4", "july4"),
            ("Thanksgiving", "thanksgiving")]
HEAD_X = 21          # middle of the head in the base sprite (the bubble tail points here)
TILE_CARD, TILE_EDGE = (29, 31, 35), (217, 221, 227)   # dark theme card and silver accent


def bbox(grid):
    pts = [(x, y) for y, row in enumerate(grid) for x, c in enumerate(row) if c != "."]
    xs, ys = [p[0] for p in pts], [p[1] for p in pts]
    return min(xs), min(ys), max(xs), max(ys)


def export_cs():
    looks = [(name, ins(key).c) for name, key in HOLIDAYS]
    right = max(bbox(c.g)[2] for _, c in looks)
    bottom = max(bbox(c.g)[3] for _, c in looks)
    used, blocks = {}, []
    for name, c in looks:
        left, top, _, _ = bbox(c.g)
        rows = ["".join(c.g[y][left:right + 1]) for y in range(top, bottom + 1)]
        for row in rows:
            for ch in row:
                if ch != ".": used[ch] = c.pal[ch]
        body = ",\n".join(f'        "{r}"' for r in rows)
        blocks.append(f"    public static readonly string[] {name} =\n    {{\n{body},\n    }};\n")
    colors = ", ".join(f"['{ch}'] = 0x{r:02X}{g:02X}{b:02X}" for ch, (r, g, b) in sorted(used.items()))
    head_from_right = right - (PAD + HEAD_X)
    text = (
        "// Generated by assets/make_art.py. Do not edit by hand: change the drawing code and run the script again.\n"
        "namespace InputInspector.App.Art;\n\n"
        "/// <summary>Detective Ohms, one char per pixel ('.' = clear). Every look has the same right and bottom edge,\n"
        "/// so he stands in the same place when a costume adds pixels on his left or above his hat.</summary>\n"
        "public static class OhmsArt\n{\n"
        f"    /// <summary>Pixels from the right edge of the sprite to the middle of his head.</summary>\n"
        f"    public const int HeadFromRight = {head_from_right};\n\n"
        f"    public static readonly Dictionary<char, int> Colors = new()\n    {{\n        {colors},\n    }};\n\n"
        + "\n".join(blocks) + "}\n")
    with open(CS_OUT, "w", newline="\n", encoding="utf-8") as f:
        f.write(text)


def export_images():
    base = inspector()
    full = base.img(1)
    full.resize((full.width * 10, full.height * 10), Image.NEAREST).save(os.path.join(HERE, "ohms-full-body.png"))
    bust = full.crop((3, 0, 46, 37))
    bust.resize((bust.width * 12, bust.height * 12), Image.NEAREST).save(os.path.join(HERE, "ohms-bust.png"))

    head = full.crop((4, 1, 40, 37))
    n = 40
    tile = Image.new("RGBA", (n, n), (0, 0, 0, 0))
    edge = lambda x, y: min(x, n - 1 - x, y, n - 1 - y) == 0 or min(x, n - 1 - x) + min(y, n - 1 - y) == 2
    for y in range(n):
        for x in range(n):
            if min(x, n - 1 - x) + min(y, n - 1 - y) >= 2:
                tile.putpixel((x, y), (TILE_EDGE if edge(x, y) else TILE_CARD) + (255,))
    inner = Image.new("RGBA", (n - 2, n - 2), (0, 0, 0, 0))
    inner.paste(head, ((n - 2 - head.width) // 2, n - 2 - head.height), head)
    tile.alpha_composite(inner, (1, 1))
    for y in range(n):                       # the silver edge stays on top of the art
        for x in range(n):
            if tile.getpixel((x, y))[3] and edge(x, y): tile.putpixel((x, y), TILE_EDGE + (255,))
    big = tile.resize((320, 320), Image.NEAREST)
    big.save(os.path.join(HERE, "app.ico"), sizes=[(z, z) for z in (16, 24, 32, 48, 64, 128, 256)])
    big.resize((256, 256), Image.NEAREST).save(os.path.join(HERE, "icon-256.png"))


if __name__ == "__main__":
    export_cs()
    export_images()

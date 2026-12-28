"""5.6 Polish: framed UI pieces, used as 9-slice sprites by UIKit (borders are set in code: UIKit.Sliced).

  uikit_panel   24x24, border 8   menus, dialogue, notices: dark plum, gold trim, ember corner studs
  uikit_select  16x16, border 5   the highlighted menu row: soft ember fill, bright gold edge
  uikit_bar     12x8,  border 3   frames for HUD bars (guard, boss, posture)
  uikit_cursor  8x9               the menu cursor (an ember diamond with a tail)
  uikit_divider 32x5              a thin ornamental rule for headings
"""
from palette import BASALT_DARK, EMBER, GOLD, GOLD_SHADE, INNER, LAVA_DARK, OUTLINE, SPARK, THORN
from pixel import Canvas


def stud(c, x, y):
    """A 3x3 corner stud: a gold diamond with an ember heart."""
    c.set(x + 1, y, GOLD)
    c.set(x, y + 1, GOLD)
    c.set(x + 2, y + 1, GOLD_SHADE)
    c.set(x + 1, y + 2, GOLD_SHADE)
    c.set(x + 1, y + 1, EMBER)


def panel():
    n = 24
    c = Canvas(n, n)
    c.rect(1, 1, n - 2, n - 2, BASALT_DARK)
    # 1 px outline with cut corners
    for i in range(2, n - 2):
        c.set(i, 0, OUTLINE); c.set(i, n - 1, OUTLINE); c.set(0, i, OUTLINE); c.set(n - 1, i, OUTLINE)
    c.set(1, 1, OUTLINE); c.set(n - 2, 1, OUTLINE); c.set(1, n - 2, OUTLINE); c.set(n - 2, n - 2, OUTLINE)
    # gold trim, lit from the top-left
    for i in range(3, n - 3):
        c.set(i, 2, GOLD)
        c.set(i, n - 3, GOLD_SHADE)
        c.set(2, i, GOLD)
        c.set(n - 3, i, GOLD_SHADE)
    # inner bevel
    for i in range(4, n - 4):
        c.set(i, 3, INNER)
        c.set(3, i, INNER)
    for (x, y) in ((1, 1), (n - 4, 1), (1, n - 4), (n - 4, n - 4)):
        stud(c, x, y)
    return c


def select():
    n = 16
    c = Canvas(n, n)
    c.rect(1, 1, n - 2, n - 2, LAVA_DARK)
    c.rect(2, 2, n - 3, n - 3, THORN)                        # a warm dark glow behind the text
    for i in range(1, n - 1):
        c.set(i, 0, GOLD); c.set(i, n - 1, GOLD_SHADE)
        c.set(0, i, EMBER); c.set(n - 1, i, EMBER)
    c.set(0, 0, SPARK); c.set(n - 1, 0, SPARK)
    return c


def bar():
    c = Canvas(12, 8)
    c.rect(1, 1, 10, 6, BASALT_DARK)
    for x in range(1, 11):
        c.set(x, 0, OUTLINE); c.set(x, 7, OUTLINE)
    for y in range(1, 7):
        c.set(0, y, OUTLINE); c.set(11, y, OUTLINE)
    for x in range(2, 10):
        c.set(x, 1, GOLD_SHADE)
    return c


def cursor():
    c = Canvas(8, 9)
    rows = [
        "...G....",
        "..GSG...",
        ".GSEEG..",
        "GSEEEEG.",
        ".GEEEG..",
        "..GEG...",
        "...G....",
        "........",
        "........",
    ]
    c.stamp(rows, 0, 1, {"G": GOLD_SHADE, "S": SPARK, "E": EMBER})
    return c


def divider():
    c = Canvas(32, 5)
    for x in range(0, 32):
        fade = abs(x - 15.5) / 16
        if fade < 0.95:
            c.set(x, 2, GOLD if fade < 0.6 else GOLD_SHADE)
    for (x, y, col) in ((15, 0, GOLD), (16, 0, GOLD), (14, 1, GOLD), (17, 1, GOLD),
                        (15, 1, EMBER), (16, 1, EMBER), (15, 3, EMBER), (16, 3, EMBER),
                        (14, 3, GOLD_SHADE), (17, 3, GOLD_SHADE), (15, 4, GOLD_SHADE), (16, 4, GOLD_SHADE)):
        c.set(x, y, col)
    return c


def build():
    return {"panel": [panel()], "select": [select()], "bar": [bar()], "cursor": [cursor()], "divider": [divider()]}

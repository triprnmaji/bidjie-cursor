"""
Generator Full Bidjie Cursor Pack (.ani) untuk Windows.
Menghasilkan 13 action kursor untuk varian 'pink' dan 'white' di:
  ../assets/pink/*.ani
  ../assets/white/*.ani
Serta preview:
  ../preview.gif
  ../assets/preview_pack.png
"""

from __future__ import annotations

import math
import struct
from dataclasses import dataclass
from pathlib import Path
from typing import Callable

from PIL import Image, ImageDraw, ImageFilter


SCRIPT_DIR = Path(__file__).resolve().parent
ROOT_DIR = SCRIPT_DIR.parent
ASSETS_DIR = ROOT_DIR / "assets"

SIZES = (32, 48, 64, 96)
MASTER_SIZE = 384
M = MASTER_SIZE / 64.0


@dataclass(frozen=True)
class CuteTheme:
    name: str
    body: tuple[int, int, int, int]
    shade: tuple[int, int, int, int]
    outline: tuple[int, int, int, int]
    blush: tuple[int, int, int, int]
    highlight: tuple[int, int, int, int]
    hand_body: tuple[int, int, int, int]
    hand_shade: tuple[int, int, int, int]
    hand_outline: tuple[int, int, int, int]
    hand_blush: tuple[int, int, int, int]
    hand_ring: tuple[int, int, int]
    accent_fill: tuple[int, int, int, int]
    accent_outline: tuple[int, int, int, int]


THEMES = {
    "pink": CuteTheme(
        name="pink",
        body=(255, 214, 224, 255),
        shade=(248, 168, 188, 120),
        outline=(56, 30, 42, 255),
        blush=(255, 130, 162, 185),
        highlight=(255, 250, 252, 200),
        hand_body=(255, 228, 186, 255),
        hand_shade=(245, 182, 128, 125),
        hand_outline=(68, 36, 24, 255),
        hand_blush=(255, 120, 136, 210),
        hand_ring=(255, 150, 185),
        accent_fill=(255, 182, 206, 255),
        accent_outline=(56, 30, 42, 255),
    ),
    "white": CuteTheme(
        name="white",
        body=(255, 252, 250, 255),
        shade=(225, 215, 220, 120),
        outline=(36, 28, 34, 255),
        blush=(255, 145, 175, 190),
        highlight=(255, 255, 255, 220),
        hand_body=(212, 244, 255, 255),
        hand_shade=(152, 214, 240, 125),
        hand_outline=(22, 46, 66, 255),
        hand_blush=(255, 135, 175, 205),
        hand_ring=(110, 210, 245),
        accent_fill=(255, 198, 218, 255),
        accent_outline=(36, 28, 34, 255),
    ),
}


def smin(a: float, b: float, k: float) -> float:
    h = max(0.0, min(1.0, 0.5 + 0.5 * (b - a) / k))
    return b * (1.0 - h) + a * h - k * h * (1.0 - h)


def sd_tapered_capsule(
    px: float, py: float, ax: float, ay: float, bx: float, by: float, ra: float, rb: float
) -> float:
    vx, vy = bx - ax, by - ay
    wx, wy = px - ax, py - ay
    denom = vx * vx + vy * vy + 1e-6
    t = max(0.0, min(1.0, (wx * vx + wy * vy) / denom))
    cx = ax + vx * t
    cy = ay + vy * t
    r = ra + (rb - ra) * t
    return math.hypot(px - cx, py - cy) - r


def get_trunk_points(
    phase: float, tip_64: tuple[float, float] = (7.0, 7.0), wiggle_amp: float = 0.9, base_64: float = 24.5
) -> list[tuple[float, float, float]]:
    tx, ty = tip_64
    bx, by = base_64, base_64
    dx, dy = bx - tx, by - ty
    length = math.hypot(dx, dy) or 1.0
    nx, ny = -dy / length, dx / length
    wiggle = math.sin(phase)

    pts: list[tuple[float, float, float]] = []
    steps = 10
    for i in range(steps + 1):
        t = i / steps
        curve = 2.8 * math.sin(t * math.pi * 1.15) - 1.2 * math.sin(t * math.pi * 2.0)
        curve += wiggle_amp * math.sin(t * math.pi) * wiggle
        px = tx + dx * t + nx * curve
        py = ty + dy * t + ny * curve
        tip_flare = 0.45 * math.exp(-((t - 0.06) / 0.08) ** 2)
        r = 3.1 + 5.6 * (t ** 1.15) + tip_flare
        pts.append((px, py, r))
    return pts


MaskData = tuple[Image.Image, tuple[float, float], tuple[float, float], float, list[tuple[float, float, float]]]
_MASK_CACHE: dict[tuple[int, str], MaskData] = {}


def build_chibi_mask_cached(frame_idx: int, num_frames: int, mode: str) -> MaskData:
    key = (frame_idx, mode)
    if key in _MASK_CACHE:
        return _MASK_CACHE[key]

    phase = 2.0 * math.pi * (frame_idx / num_frames)
    if mode == "excited":
        tip_64 = (8.0, 8.0)
        wiggle_amp = 1.45
        squash = 1.0 + 0.065 * math.sin(phase * 2.0)
        scale_body = 1.0
        base_64 = 24.5
        lobe_off = (22.5, 37.0, 12.8, 37.0, 22.5, 12.4)
    elif mode == "compact":
        tip_64 = (6.5, 6.5)
        wiggle_amp = 0.75
        squash = 1.0 + 0.035 * math.sin(phase * 2.0)
        scale_body = 0.82
        base_64 = 20.5
        lobe_off = (18.5, 30.8, 10.6, 30.8, 18.5, 10.3)
    elif mode == "jitter":
        tip_64 = (6.5, 6.5)
        wiggle_amp = 1.6
        squash = 1.0 + 0.05 * math.sin(phase * 4.0)
        scale_body = 0.82
        base_64 = 20.5
        lobe_off = (18.5, 30.8, 10.6, 30.8, 18.5, 10.3)
    else:  # "calm"
        tip_64 = (7.0, 7.0)
        wiggle_amp = 0.9
        squash = 1.0 + 0.04 * math.sin(phase * 2.0)
        scale_body = 1.0
        base_64 = 24.5
        lobe_off = (22.0, 37.0, 13.0, 37.0, 22.0, 12.6)

    jiggle_l = math.sin(phase * (2.0 if mode == "jitter" else 1.0))
    jiggle_r = math.sin(phase * (2.0 if mode == "jitter" else 1.0) + 0.9)

    trunk_pts = get_trunk_points(
        phase * (2.0 if mode == "jitter" else 1.0), tip_64, wiggle_amp=wiggle_amp, base_64=base_64
    )
    if scale_body < 1.0:
        trunk_pts = [(px, py, r * 0.86) for px, py, r in trunk_pts]

    lx = lobe_off[0] + 1.0 * jiggle_l
    ly = lobe_off[1] + 1.1 * math.cos(phase)
    lr = lobe_off[2] * squash
    rx = lobe_off[3] + 1.0 * jiggle_r
    ry = lobe_off[4] + 1.1 * math.cos(phase + 0.9)
    rr = lobe_off[5] * (2.0 - squash)

    g_size = 128
    gs = g_size / 64.0
    mask = Image.new("L", (g_size, g_size), 0)
    px = mask.load()

    segs = [
        (
            trunk_pts[i][0] * gs,
            trunk_pts[i][1] * gs,
            trunk_pts[i + 1][0] * gs,
            trunk_pts[i + 1][1] * gs,
            trunk_pts[i][2] * gs,
            trunk_pts[i + 1][2] * gs,
        )
        for i in range(len(trunk_pts) - 1)
    ]
    l1x, l1y, l1r = lx * gs, ly * gs, lr * gs
    l2x, l2y, l2r = rx * gs, ry * gs, rr * gs
    k_lobe = 4.4 * scale_body * gs
    k_neck = 5.4 * scale_body * gs
    aa = 0.7 * gs

    # Tight bounding box untuk SDF loop
    min_x = max(0, int((tip_64[0] - 6) * gs))
    min_y = max(0, int((tip_64[1] - 6) * gs))
    max_x = min(g_size, int((max(lx + lr, rx + rr) + 5) * gs))
    max_y = min(g_size, int((max(ly + lr, ry + rr) + 5) * gs))

    for y in range(min_y, max_y):
        for x in range(min_x, max_x):
            d_trunk = 1e9
            for ax, ay, bx, by, ra, rb in segs:
                ds = sd_tapered_capsule(x, y, ax, ay, bx, by, ra, rb)
                if ds < d_trunk:
                    d_trunk = ds
            d1 = math.hypot(x - l1x, y - l1y) - l1r
            d2 = math.hypot(x - l2x, y - l2y) - l2r
            d_lobes = smin(d1, d2, k_lobe)
            d = smin(d_trunk, d_lobes, k_neck)
            if d < aa:
                alpha = max(0.0, min(1.0, (aa - d) / (2.0 * aa)))
                px[x, y] = int(alpha * 255)

    mask_hi = mask.resize((MASTER_SIZE, MASTER_SIZE), Image.Resampling.BICUBIC)
    face_center = ((lx + rx) * 0.5 - 1.2 * scale_body, (ly + ry) * 0.5 - 1.0 * scale_body)
    res = (mask_hi, face_center, tip_64, jiggle_l, trunk_pts)
    _MASK_CACHE[key] = res
    return res


def composite_character(
    canvas: Image.Image,
    mask: Image.Image,
    face_center: tuple[float, float],
    jiggle: float,
    trunk_pts: list[tuple[float, float, float]],
    phase: float,
    body_color: tuple[int, int, int, int],
    shade_color: tuple[int, int, int, int],
    outline_color: tuple[int, int, int, int],
    blush_color: tuple[int, int, int, int],
    highlight_color: tuple[int, int, int, int],
    face_mood: str = "normal",  # normal | happy | dizzy_x
    scale_face: float = 1.0,
) -> Image.Image:
    # 1. Drop shadow
    shadow_alpha = mask.point(lambda a: int(a * 0.35))
    shadow_fill = Image.new("RGBA", (MASTER_SIZE, MASTER_SIZE), (18, 10, 16, 255))
    shadow_fill.putalpha(shadow_alpha)
    shadow = Image.new("RGBA", (MASTER_SIZE, MASTER_SIZE), (0, 0, 0, 0))
    shadow.paste(shadow_fill, (int(1.8 * M), int(2.6 * M)))
    shadow = shadow.filter(ImageFilter.GaussianBlur(radius=2.0 * M))
    canvas = Image.alpha_composite(canvas, shadow)

    # 2. Outline
    dilate_r = max(3, int(round(1.75 * scale_face * M)) * 2 + 1)
    outline_mask = mask.filter(ImageFilter.MaxFilter(dilate_r))
    outline_layer = Image.new("RGBA", (MASTER_SIZE, MASTER_SIZE), outline_color)
    outline_layer.putalpha(outline_mask)
    canvas = Image.alpha_composite(canvas, outline_layer)

    # 3. Body + bottom shading + highlight + lekukan belalai
    body_layer = Image.new("RGBA", (MASTER_SIZE, MASTER_SIZE), body_color)
    body_layer.putalpha(mask)

    fx, fy = face_center[0] * M, face_center[1] * M
    shade_layer = Image.new("RGBA", (MASTER_SIZE, MASTER_SIZE), (0, 0, 0, 0))
    sdraw = ImageDraw.Draw(shade_layer)
    sdraw.ellipse([fx - 20 * scale_face * M, fy + 2 * scale_face * M, fx + 24 * scale_face * M, fy + 26 * scale_face * M], fill=shade_color)
    shade_layer.putalpha(Image.composite(shade_layer.split()[3], Image.new("L", (MASTER_SIZE, MASTER_SIZE), 0), mask))
    body_layer = Image.alpha_composite(body_layer, shade_layer)

    hl_layer = Image.new("RGBA", (MASTER_SIZE, MASTER_SIZE), (0, 0, 0, 0))
    hdraw = ImageDraw.Draw(hl_layer)
    hx, hy = trunk_pts[2][0] * M, trunk_pts[2][1] * M
    hdraw.ellipse([hx - 2.4 * M, hy - 1.9 * M, hx + 2.4 * M, hy + 1.9 * M], fill=highlight_color)
    hl_layer.putalpha(Image.composite(hl_layer.split()[3], Image.new("L", (MASTER_SIZE, MASTER_SIZE), 0), mask))
    body_layer = Image.alpha_composite(body_layer, hl_layer)

    wrinkle_layer = Image.new("RGBA", (MASTER_SIZE, MASTER_SIZE), (0, 0, 0, 0))
    wdraw = ImageDraw.Draw(wrinkle_layer)
    wrinkle_col = (outline_color[0], outline_color[1], outline_color[2], 145)
    wrinkle_w = max(2, int(1.1 * scale_face * M))
    for idx in (3, 5, 7):
        px0, py0, pr0 = trunk_pts[idx]
        px1, py1, _ = trunk_pts[idx + 1]
        px_prev, py_prev, _ = trunk_pts[idx - 1]
        tx_dir, ty_dir = px1 - px_prev, py1 - py_prev
        t_len = math.hypot(tx_dir, ty_dir) or 1.0
        tx_u, ty_u = tx_dir / t_len, ty_dir / t_len
        nx_u, ny_u = -ty_u, tx_u
        half_w = pr0 * 0.62
        arc_pts = []
        for s_i in range(9):
            u = (s_i / 8.0) * 2.0 - 1.0
            bow = 1.15 * (1.0 - u * u)
            arc_pts.append(((px0 + nx_u * (u * half_w) + tx_u * bow) * M, (py0 + ny_u * (u * half_w) + ty_u * bow) * M))
        for s_i in range(len(arc_pts) - 1):
            wdraw.line([arc_pts[s_i], arc_pts[s_i + 1]], fill=wrinkle_col, width=wrinkle_w)
    wrinkle_layer.putalpha(Image.composite(wrinkle_layer.split()[3], Image.new("L", (MASTER_SIZE, MASTER_SIZE), 0), mask))
    body_layer = Image.alpha_composite(body_layer, wrinkle_layer)
    canvas = Image.alpha_composite(canvas, body_layer)

    # 4. Wajah Kawaii
    face = Image.new("RGBA", (MASTER_SIZE, MASTER_SIZE), (0, 0, 0, 0))
    fdraw = ImageDraw.Draw(face)
    ang = math.radians(-30.0)
    ca, sa = math.cos(ang), math.sin(ang)

    def rot_pt(lx: float, ly: float) -> tuple[float, float]:
        return (fx + (lx * ca - ly * sa) * scale_face * M, fy + (lx * sa + ly * ca) * scale_face * M)

    for sx in (-9.2, 9.2):
        cx, cy = rot_pt(sx, 2.2)
        rx, ry = 3.2 * scale_face * M, 2.0 * scale_face * M
        fdraw.ellipse([cx - rx, cy - ry, cx + rx, cy + ry], fill=blush_color)

    ew = max(2, int(1.3 * scale_face * M))
    if face_mood == "happy":
        # Mata melengkung senang ^ ^
        for sx in (-5.6, 5.6):
            pts = [rot_pt(sx - 2.3 + 4.6 * (i / 6.0), -0.4 - 1.9 * math.sin((i / 6.0) * math.pi)) for i in range(7)]
            for i in range(len(pts) - 1):
                fdraw.line([pts[i], pts[i + 1]], fill=outline_color, width=ew)
    elif face_mood == "dizzy_x":
        # Mata '> <' saat nabrak larangan
        for sx, sign in ((-5.6, 1.0), (5.6, -1.0)):
            p_top = rot_pt(sx - 1.8 * sign, -2.6)
            p_mid = rot_pt(sx + 1.5 * sign, -1.0)
            p_bot = rot_pt(sx - 1.8 * sign, 0.6)
            fdraw.line([p_top, p_mid, p_bot], fill=outline_color, width=ew)
    else:
        blink = 0.25 if abs(math.sin(phase * 0.5)) > 0.965 else 1.0
        for sx in (-5.6, 5.6):
            ex, ey = rot_pt(sx, -1.2)
            er_x = 2.3 * scale_face * M
            er_y = 2.6 * scale_face * M * blink
            fdraw.ellipse([ex - er_x, ey - er_y, ex + er_x, ey + er_y], fill=outline_color)
            if blink > 0.5:
                sp_x, sp_y = ex - 0.7 * scale_face * M, ey - 0.8 * scale_face * M
                sr = 0.85 * scale_face * M
                fdraw.ellipse([sp_x - sr, sp_y - sr, sp_x + sr, sp_y + sr], fill=(255, 255, 255, 255))

    m_pts = [rot_pt(-2.2 + 2.2 * (i / 8.0), 1.6 + 1.3 * math.sin((i / 8.0) * math.pi)) for i in range(9)]
    m_pts += [rot_pt(2.2 * (i / 8.0), 1.6 + 1.3 * math.sin((i / 8.0) * math.pi)) for i in range(1, 9)]
    mw = max(2, int(1.3 * scale_face * M))
    for i in range(len(m_pts) - 1):
        fdraw.line([m_pts[i], m_pts[i + 1]], fill=outline_color, width=mw)

    c1 = rot_pt(0.0, 6.2 + 0.4 * jiggle)
    c2 = rot_pt(0.0, 10.5 + 0.4 * jiggle)
    fdraw.line([c1, c2], fill=(outline_color[0], outline_color[1], outline_color[2], 165), width=max(2, int(1.2 * scale_face * M)))

    return Image.alpha_composite(canvas, face)


def draw_vector_styled(
    canvas: Image.Image,
    draw_fn: Callable[[ImageDraw.ImageDraw, float, tuple[int, int, int, int]], None],
    fill: tuple[int, int, int, int],
    outline: tuple[int, int, int, int],
    outline_extra_64: float = 1.6,
) -> Image.Image:
    sh = Image.new("RGBA", canvas.size, (0, 0, 0, 0))
    sdraw = ImageDraw.Draw(sh)
    draw_fn(sdraw, outline_extra_64 * M, (18, 10, 16, 100))
    sh = sh.filter(ImageFilter.GaussianBlur(radius=1.8 * M))
    canvas = Image.alpha_composite(canvas, sh)

    ol = Image.new("RGBA", canvas.size, (0, 0, 0, 0))
    odraw = ImageDraw.Draw(ol)
    draw_fn(odraw, outline_extra_64 * M, outline)
    canvas = Image.alpha_composite(canvas, ol)

    bd = Image.new("RGBA", canvas.size, (0, 0, 0, 0))
    bdraw = ImageDraw.Draw(bd)
    draw_fn(bdraw, 0.0, fill)
    return Image.alpha_composite(canvas, bd)


# --- Renderers per action ---

def render_arrow(theme: CuteTheme, f_idx: int, n_frames: int) -> tuple[Image.Image, tuple[float, float]]:
    phase = 2.0 * math.pi * (f_idx / n_frames)
    mask, fc, tip_64, jig, tr = build_chibi_mask_cached(f_idx, n_frames, "calm")
    c = Image.new("RGBA", (MASTER_SIZE, MASTER_SIZE), (0, 0, 0, 0))
    c = composite_character(c, mask, fc, jig, tr, phase, theme.body, theme.shade, theme.outline, theme.blush, theme.highlight)
    return c, tip_64


def render_hand(theme: CuteTheme, f_idx: int, n_frames: int) -> tuple[Image.Image, tuple[float, float]]:
    phase = 2.0 * math.pi * (f_idx / n_frames)
    mask, fc, tip_64, jig, tr = build_chibi_mask_cached(f_idx, n_frames, "excited")
    c = Image.new("RGBA", (MASTER_SIZE, MASTER_SIZE), (0, 0, 0, 0))

    # Cincin klik berdenyut + sparkle kecil di sekitar ujung belalai
    ring = Image.new("RGBA", (MASTER_SIZE, MASTER_SIZE), (0, 0, 0, 0))
    rdraw = ImageDraw.Draw(ring)
    pulse = 0.5 + 0.5 * math.sin(phase)
    rx, ry = tip_64[0] * M, tip_64[1] * M
    rr = (4.6 + 2.2 * pulse) * M
    ra = int(150 + 90 * (1.0 - pulse))
    rdraw.ellipse([rx - rr, ry - rr, rx + rr, ry + rr], outline=(*theme.hand_ring, ra), width=max(2, int(1.3 * M)))
    c = Image.alpha_composite(c, ring)

    c = composite_character(
        c, mask, fc, jig, tr, phase,
        theme.hand_body, theme.hand_shade, theme.hand_outline, theme.hand_blush, theme.highlight,
        face_mood="happy",
    )
    return c, tip_64


def render_wait(theme: CuteTheme, f_idx: int, n_frames: int) -> tuple[Image.Image, tuple[float, float]]:
    """Dua bola imut pastel mengorbit melingkar ceria + mata berkedip di tengah."""
    phase = 2.0 * math.pi * (f_idx / n_frames)
    c = Image.new("RGBA", (MASTER_SIZE, MASTER_SIZE), (0, 0, 0, 0))
    cx, cy = 32.0 * M, 32.0 * M
    orbit = 13.5 * M

    def _draw_wait(d: ImageDraw.ImageDraw, extra: float, col: tuple[int, int, int, int]) -> None:
        for i in range(4):
            a = phase - i * (math.pi * 0.48)
            r = (9.5 - i * 1.6) * M + extra
            bx = cx + orbit * math.cos(a)
            by = cy + orbit * math.sin(a)
            d.ellipse([bx - r, by - r, bx + r, by + r], fill=col)

    # Bayangan & outline
    c = draw_vector_styled(c, _draw_wait, theme.body, theme.outline, outline_extra_64=1.7)

    # Warnai bola utama dengan aksen & beri mata imut di bola terdepan
    front_x = cx + orbit * math.cos(phase)
    front_y = cy + orbit * math.sin(phase)
    face = Image.new("RGBA", (MASTER_SIZE, MASTER_SIZE), (0, 0, 0, 0))
    fdraw = ImageDraw.Draw(face)
    r_accent = 9.5 * M
    fdraw.ellipse([front_x - r_accent, front_y - r_accent, front_x + r_accent, front_y + r_accent], fill=theme.accent_fill)
    for sx in (-3.2, 3.2):
        ex, ey = front_x + sx * M, front_y - 0.8 * M
        er = 1.5 * M
        fdraw.ellipse([ex - er, ey - er, ex + er, ey + er], fill=theme.outline)
    fdraw.ellipse([front_x - 5.2 * M, front_y + 1.2 * M, front_x - 2.6 * M, front_y + 2.8 * M], fill=theme.blush)
    fdraw.ellipse([front_x + 2.6 * M, front_y + 1.2 * M, front_x + 5.2 * M, front_y + 2.8 * M], fill=theme.blush)
    return Image.alpha_composite(c, face), (32.0, 32.0)


def render_app_starting(theme: CuteTheme, f_idx: int, n_frames: int) -> tuple[Image.Image, tuple[float, float]]:
    phase = 2.0 * math.pi * (f_idx / n_frames)
    mask, fc, tip_64, jig, tr = build_chibi_mask_cached(f_idx, n_frames, "compact")
    c = Image.new("RGBA", (MASTER_SIZE, MASTER_SIZE), (0, 0, 0, 0))
    c = composite_character(
        c, mask, fc, jig, tr, phase,
        theme.body, theme.shade, theme.outline, theme.blush, theme.highlight,
        scale_face=0.82,
    )

    # Mini spinner mutiara pastel di kanan bawah
    mx, my = 47.0 * M, 47.0 * M
    orbit = 8.0 * M

    def _draw_mini(d: ImageDraw.ImageDraw, extra: float, col: tuple[int, int, int, int]) -> None:
        for i in range(4):
            a = -phase * 2.0 - i * (math.pi * 0.48)
            r = (4.2 - i * 0.7) * M + extra
            bx = mx + orbit * math.cos(a)
            by = my + orbit * math.sin(a)
            d.ellipse([bx - r, by - r, bx + r, by + r], fill=col)

    c = draw_vector_styled(c, _draw_mini, theme.accent_fill, theme.outline, outline_extra_64=1.3)
    return c, tip_64


def render_ibeam(theme: CuteTheme, f_idx: int, n_frames: int) -> tuple[Image.Image, tuple[float, float]]:
    phase = 2.0 * math.pi * (f_idx / n_frames)
    sway = 1.2 * math.sin(phase)
    c = Image.new("RGBA", (MASTER_SIZE, MASTER_SIZE), (0, 0, 0, 0))

    def _draw_beam(d: ImageDraw.ImageDraw, extra: float, col: tuple[int, int, int, int]) -> None:
        w = 2.6 * M + extra * 2.0
        cx = 32.0 * M
        top_y, bot_y = 12.0 * M, 52.0 * M
        pts = [(cx + sway * math.sin((i / 20) * math.pi) * 0.6 * M, top_y + (bot_y - top_y) * (i / 20)) for i in range(21)]
        for i in range(len(pts) - 1):
            d.line([pts[i], pts[i + 1]], fill=col, width=max(1, int(w)))
        sw = 7.5 * M
        d.line([(cx - sw, top_y), (cx + sw, top_y)], fill=col, width=max(1, int(w)))
        d.line([(cx - sw, bot_y), (cx + sw, bot_y)], fill=col, width=max(1, int(w)))
        # Dua bulatan imut mungil di ujung bawah sebagai aksen tema
        for dx in (-2.6, 2.6):
            br = 2.6 * M + extra
            bx, by = cx + dx * M, bot_y + 1.4 * M
            d.ellipse([bx - br, by - br, bx + br, by + br], fill=col)

    c = draw_vector_styled(c, _draw_beam, theme.body, theme.outline, outline_extra_64=1.45)
    return c, (32.0, 32.0)


def render_no(theme: CuteTheme, f_idx: int, n_frames: int) -> tuple[Image.Image, tuple[float, float]]:
    phase = 2.0 * math.pi * (f_idx / n_frames)
    mask, fc, tip_64, jig, tr = build_chibi_mask_cached(f_idx, n_frames, "jitter")
    c = Image.new("RGBA", (MASTER_SIZE, MASTER_SIZE), (0, 0, 0, 0))
    c = composite_character(
        c, mask, fc, jig, tr, phase,
        (255, 138, 145, 255), (225, 92, 102, 135), (82, 18, 26, 255), (255, 85, 102, 200), (255, 225, 228, 200),
        face_mood="dizzy_x", scale_face=0.82,
    )

    bx, by = 47.0 * M, 47.0 * M
    br = 10.2 * M * (1.0 + 0.06 * math.sin(phase * 2.0))

    def _draw_ban(d: ImageDraw.ImageDraw, extra: float, col: tuple[int, int, int, int]) -> None:
        r = br + extra
        lw = max(1, int(2.7 * M + extra * 1.4))
        d.ellipse([bx - r, by - r, bx + r, by + r], outline=col, width=lw)
        off = r * 0.62
        d.line([(bx - off, by - off), (bx + off, by + off)], fill=col, width=lw)

    c = draw_vector_styled(c, _draw_ban, (255, 88, 98, 255), (76, 16, 24, 255), outline_extra_64=1.2)
    return c, tip_64


def render_help(theme: CuteTheme, f_idx: int, n_frames: int) -> tuple[Image.Image, tuple[float, float]]:
    phase = 2.0 * math.pi * (f_idx / n_frames)
    mask, fc, tip_64, jig, tr = build_chibi_mask_cached(f_idx, n_frames, "compact")
    c = Image.new("RGBA", (MASTER_SIZE, MASTER_SIZE), (0, 0, 0, 0))
    c = composite_character(
        c, mask, fc, jig, tr, phase,
        theme.body, theme.shade, theme.outline, theme.blush, theme.highlight,
        scale_face=0.82,
    )

    bob = 1.4 * math.sin(phase) * M
    qx, qy = 47.5 * M, 41.5 * M + bob

    def _draw_q(d: ImageDraw.ImageDraw, extra: float, col: tuple[int, int, int, int]) -> None:
        lw = max(1, int(3.0 * M + extra * 1.8))
        r = 6.0 * M
        pts = [(qx + r * math.cos(math.radians(-165 + i * (255 / 20))), qy + r * math.sin(math.radians(-165 + i * (255 / 20)))) for i in range(21)]
        pts.append((qx, qy + r * 1.35))
        for i in range(len(pts) - 1):
            d.line([pts[i], pts[i + 1]], fill=col, width=lw)
        for px, py in [pts[0], pts[-1]]:
            rc = lw * 0.5
            d.ellipse([px - rc, py - rc, px + rc, py + rc], fill=col)
        dr = 1.9 * M + extra
        dy = qy + r * 2.15
        d.ellipse([qx - dr, dy - dr, qx + dr, dy + dr], fill=col)

    c = draw_vector_styled(c, _draw_q, theme.accent_fill, theme.outline, outline_extra_64=1.25)
    return c, tip_64


def render_crosshair(theme: CuteTheme, f_idx: int, n_frames: int) -> tuple[Image.Image, tuple[float, float]]:
    phase = 2.0 * math.pi * (f_idx / n_frames)
    pulse = 1.4 * math.sin(phase)
    c = Image.new("RGBA", (MASTER_SIZE, MASTER_SIZE), (0, 0, 0, 0))

    def _draw_cross(d: ImageDraw.ImageDraw, extra: float, col: tuple[int, int, int, int]) -> None:
        cx, cy = 32.0 * M, 32.0 * M
        inner = (6.5 + pulse * 0.5) * M
        outer = (22.0 + pulse) * M
        lw = max(1, int(2.8 * M + extra * 1.8))
        for p1, p2 in [
            ((cx - outer, cy), (cx - inner, cy)),
            ((cx + inner, cy), (cx + outer, cy)),
            ((cx, cy - outer), (cx, cy - inner)),
            ((cx, cy + inner), (cx, cy + outer)),
        ]:
            d.line([p1, p2], fill=col, width=lw)
            rc = lw * 0.5
            d.ellipse([p1[0] - rc, p1[1] - rc, p1[0] + rc, p1[1] + rc], fill=col)
            d.ellipse([p2[0] - rc, p2[1] - rc, p2[0] + rc, p2[1] + rc], fill=col)
        dr = 2.5 * M + extra
        d.ellipse([cx - dr, cy - dr, cx + dr, cy + dr], fill=col)

    c = draw_vector_styled(c, _draw_cross, theme.body, theme.outline, outline_extra_64=1.35)
    return c, (32.0, 32.0)


def draw_rounded_double_arrow(
    theme: CuteTheme, phase: float, angles_deg: tuple[float, ...]
) -> Image.Image:
    """Panah membulat imut berujung bola kembar sesuai arah resize/move."""
    c = Image.new("RGBA", (MASTER_SIZE, MASTER_SIZE), (0, 0, 0, 0))
    breathe = 1.6 * math.sin(phase)

    def _draw(d: ImageDraw.ImageDraw, extra: float, col: tuple[int, int, int, int]) -> None:
        cx, cy = 32.0 * M, 32.0 * M
        lw = max(1, int(3.0 * M + extra * 1.8))
        reach = (19.5 + breathe) * M
        for ang in angles_deg:
            rad = math.radians(ang)
            ux, uy = math.cos(rad), math.sin(rad)
            vx, vy = -uy, ux
            tip_x, tip_y = cx + ux * reach, cy + uy * reach
            d.line([(cx, cy), (tip_x, tip_y)], fill=col, width=lw)
            # Ujung membulat seperti belalai kecil + 2 pipi bulat di pangkal
            tr = 2.8 * M + extra
            d.ellipse([tip_x - tr, tip_y - tr, tip_x + tr, tip_y + tr], fill=col)
            wing = 4.5 * M
            bx, by = cx + ux * (reach - 5.8 * M), cy + uy * (reach - 5.8 * M)
            for s in (-1.0, 1.0):
                px = bx + vx * wing * s
                py = by + vy * wing * s
                wr = 2.2 * M + extra
                d.line([(tip_x, tip_y), (px, py)], fill=col, width=lw)
                d.ellipse([px - wr, py - wr, px + wr, py + wr], fill=col)
        cr = 3.2 * M + extra
        d.ellipse([cx - cr, cy - cr, cx + cr, cy + cr], fill=col)

    return draw_vector_styled(c, _draw, theme.body, theme.outline, outline_extra_64=1.4)


# --- Binary .CUR / .ANI ---

def image_to_cur_bytes(images_with_hotspots: list[tuple[Image.Image, tuple[int, int]]]) -> bytes:
    count = len(images_with_hotspots)
    icondir = struct.pack("<HHH", 0, 2, count)
    entries = []
    data_blobs = []
    offset = 6 + 16 * count

    for img, (hx, hy) in images_with_hotspots:
        rgba = img.convert("RGBA")
        w, h = rgba.size
        bmp_header = struct.pack("<IIIHHIIIIII", 40, w, h * 2, 1, 32, 0, w * h * 4, 0, 0, 0, 0)
        px = rgba.load()
        xor_rows = bytearray()
        and_rows = bytearray()
        and_row_stride = ((w + 31) // 32) * 4

        for y in range(h - 1, -1, -1):
            and_row = bytearray(and_row_stride)
            for x in range(w):
                r, g, b, a = px[x, y]
                xor_rows.extend((b, g, r, a))
                if a == 0:
                    and_row[x // 8] |= 1 << (7 - (x % 8))
            and_rows.extend(and_row)

        dib = bmp_header + bytes(xor_rows) + bytes(and_rows)
        entry = struct.pack("<BBBBHHII", 0 if w >= 256 else w, 0 if h >= 256 else h, 0, 0, hx, hy, len(dib), offset)
        entries.append(entry)
        data_blobs.append(dib)
        offset += len(dib)

    return icondir + b"".join(entries) + b"".join(data_blobs)


def make_riff_chunk(tag: bytes, payload: bytes) -> bytes:
    pad = b"\x00" if len(payload) % 2 == 1 else b""
    return tag + struct.pack("<I", len(payload)) + payload + pad


def frames_to_ani_bytes(cur_frames: list[bytes], jif_rate: int) -> bytes:
    n_frames = len(cur_frames)
    anih_payload = struct.pack("<9I", 36, n_frames, n_frames, 0, 0, 0, 0, jif_rate, 1)
    anih_chunk = make_riff_chunk(b"anih", anih_payload)
    inam = make_riff_chunk(b"INAM", b"Bidjie Cursor Pack\x00")
    iart = make_riff_chunk(b"IART", b"Custom Generated\x00")
    info_list = make_riff_chunk(b"LIST", b"INFO" + inam + iart)
    icon_chunks = b"".join(make_riff_chunk(b"icon", cur) for cur in cur_frames)
    fram_list = make_riff_chunk(b"LIST", b"fram" + icon_chunks)
    return make_riff_chunk(b"RIFF", b"ACON" + info_list + anih_chunk + fram_list)


def build_cursor_file(
    out_path: Path,
    render_fn: Callable[[int, int], tuple[Image.Image, tuple[float, float]]],
    num_frames: int = 16,
    jif_rate: int = 4,
) -> list[Image.Image]:
    out_path.parent.mkdir(parents=True, exist_ok=True)
    cur_frames: list[bytes] = []
    preview_64: list[Image.Image] = []

    for i in range(num_frames):
        master_img, (hx64, hy64) = render_fn(i, num_frames)
        multi_res: list[tuple[Image.Image, tuple[int, int]]] = []
        for sz in SIZES:
            resized = master_img.resize((sz, sz), Image.Resampling.LANCZOS)
            scale = sz / 64.0
            hotspot = (
                max(0, min(sz - 1, round(hx64 * scale))),
                max(0, min(sz - 1, round(hy64 * scale))),
            )
            multi_res.append((resized, hotspot))
            if sz == 64:
                preview_64.append(resized)
        cur_frames.append(image_to_cur_bytes(multi_res))

    out_path.write_bytes(frames_to_ani_bytes(cur_frames, jif_rate=jif_rate))
    return preview_64


CURSOR_SPECS: list[tuple[str, int, Callable[[CuteTheme, int, int], tuple[Image.Image, tuple[float, float]]]]] = [
    ("Arrow", 4, render_arrow),
    ("Hand", 3, render_hand),
    ("Wait", 3, render_wait),
    ("AppStarting", 4, render_app_starting),
    ("IBeam", 4, render_ibeam),
    ("No", 2, render_no),
    ("Help", 4, render_help),
    ("Crosshair", 4, render_crosshair),
    ("SizeNS", 4, lambda t, i, n: (draw_rounded_double_arrow(t, 2 * math.pi * i / n, (90.0, 270.0)), (32.0, 32.0))),
    ("SizeWE", 4, lambda t, i, n: (draw_rounded_double_arrow(t, 2 * math.pi * i / n, (0.0, 180.0)), (32.0, 32.0))),
    ("SizeNWSE", 4, lambda t, i, n: (draw_rounded_double_arrow(t, 2 * math.pi * i / n, (45.0, 225.0)), (32.0, 32.0))),
    ("SizeNESW", 4, lambda t, i, n: (draw_rounded_double_arrow(t, 2 * math.pi * i / n, (135.0, 315.0)), (32.0, 32.0))),
    ("SizeAll", 4, lambda t, i, n: (draw_rounded_double_arrow(t, 2 * math.pi * i / n, (0.0, 90.0, 180.0, 270.0)), (32.0, 32.0))),
]


def save_pack_previews(
    pink_previews: dict[str, list[Image.Image]],
    white_previews: dict[str, list[Image.Image]],
) -> None:
    cell = 96
    pad = (cell - 64) // 2
    names = [name for name, _, _ in CURSOR_SPECS]
    cols = len(names)

    sheet = Image.new("RGBA", (cell * cols, cell * 3), (22, 24, 32, 255))
    sdraw = ImageDraw.Draw(sheet)
    sdraw.rectangle([0, 0, cell * cols, cell], fill=(246, 247, 251, 255))
    sdraw.rectangle([0, cell, cell * cols, cell * 2], fill=(22, 24, 32, 255))
    sdraw.rectangle([0, cell * 2, cell * cols, cell * 3], fill=(16, 18, 26, 255))

    for idx, name in enumerate(names):
        pf = pink_previews[name][2]
        wf = white_previews[name][2]
        sheet.alpha_composite(pf, (idx * cell + pad, pad))
        sheet.alpha_composite(pf, (idx * cell + pad, cell + pad))
        sheet.alpha_composite(wf, (idx * cell + pad, cell * 2 + pad))
    sheet.save(ASSETS_DIR / "preview_pack.png")

    showcase = ["Arrow", "Hand", "Wait", "AppStarting", "IBeam", "No", "Help", "SizeAll"]
    gif_frames: list[Image.Image] = []
    for f_idx in range(16):
        board = Image.new("RGBA", (cell * len(showcase), cell * 2), (22, 24, 32, 255))
        bdraw = ImageDraw.Draw(board)
        bdraw.rectangle([0, 0, cell * len(showcase), cell], fill=(246, 247, 251, 255))
        bdraw.rectangle([0, cell, cell * len(showcase), cell * 2], fill=(20, 22, 30, 255))

        for c_idx, name in enumerate(showcase):
            board.alpha_composite(pink_previews[name][f_idx], (c_idx * cell + pad, pad))
            board.alpha_composite(white_previews[name][f_idx], (c_idx * cell + pad, cell + pad))
        gif_frames.append(board.convert("P", palette=Image.Palette.ADAPTIVE))

    gif_frames[0].save(
        ROOT_DIR / "preview.gif",
        save_all=True,
        append_images=gif_frames[1:],
        duration=60,
        loop=0,
        disposal=2,
    )


def main() -> None:
    previews_by_theme: dict[str, dict[str, list[Image.Image]]] = {}
    for theme_name, theme in THEMES.items():
        theme_previews: dict[str, list[Image.Image]] = {}
        theme_dir = ASSETS_DIR / theme_name
        for cursor_name, jif_rate, fn in CURSOR_SPECS:
            out_file = theme_dir / f"{cursor_name}.ani"
            theme_previews[cursor_name] = build_cursor_file(
                out_file,
                lambda i, n, _t=theme, _fn=fn: _fn(_t, i, n),
                num_frames=16,
                jif_rate=jif_rate,
            )
            print(f"Generated: {out_file}")
        previews_by_theme[theme_name] = theme_previews

    save_pack_previews(previews_by_theme["pink"], previews_by_theme["white"])
    print(f"Generated: {ROOT_DIR / 'preview.gif'}")
    print(f"Generated: {ASSETS_DIR / 'preview_pack.png'}")


if __name__ == "__main__":
    main()

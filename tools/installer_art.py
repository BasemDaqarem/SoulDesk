# Draws the two pictures of the installer from her own clips:
#   python tools/installer_art.py assets installer [clip] [frame]
# wizard.bmp (the tall picture of the first and last page) and wizard-small.bmp (the corner of the other pages).
import sys, struct, numpy as np, cv2
from PIL import Image, ImageDraw, ImageFont, ImageFilter

assets, out = sys.argv[1], sys.argv[2]
clip = int(sys.argv[3]) if len(sys.argv) > 3 else 17
pick = int(sys.argv[4]) if len(sys.argv) > 4 else 130        # the greeting, her hand open and sharp

def frame(clip, index):
    d = open('%s/%02d.az' % (assets, clip), 'rb').read()
    n = struct.unpack_from('<i', d, 0)[0]; p = 4
    if index < 0: index = n // 2
    for i in range(n):
        a, b = struct.unpack_from('<ii', d, p); p += 8
        if i == index:
            rgb = cv2.imdecode(np.frombuffer(d, np.uint8, a, p), cv2.IMREAD_COLOR)
            al = cv2.imdecode(np.frombuffer(d, np.uint8, b, p + a), cv2.IMREAD_GRAYSCALE)
            return Image.fromarray(np.dstack([rgb[..., ::-1], al]), 'RGBA')
        p += a + b

def cut(image):
    return image.crop(image.getchannel('A').point(lambda v: 255 if v > 8 else 0).getbbox())

def backdrop(w, h):
    # Her own colours: the pink of the cardigan at the top running into the lilac of the skirt.
    top, bottom = np.array([255, 236, 242], np.float32), np.array([226, 208, 240], np.float32)
    t = np.linspace(0, 1, h, dtype=np.float32)[:, None, None] ** 1.2
    base = Image.fromarray(np.broadcast_to(top * (1 - t) + bottom * t, (h, w, 3)).astype(np.uint8), 'RGB').convert('RGBA')
    glow = Image.new('RGBA', (w, h), (0, 0, 0, 0)); g = ImageDraw.Draw(glow)
    for cx, cy, r, colour in [(.82, .13, .46, (255, 255, 255, 150)), (.1, .55, .5, (255, 214, 228, 130)), (.9, .86, .6, (206, 184, 236, 120))]:
        g.ellipse([cx * w - r * w, cy * h - r * w, cx * w + r * w, cy * h + r * w], fill=colour)
    base.alpha_composite(glow.filter(ImageFilter.GaussianBlur(w * .16)))
    # The plaid of the skirt, very faint, as a band behind her feet.
    plaid = Image.new('RGBA', (w, h), (0, 0, 0, 0)); p = ImageDraw.Draw(plaid)
    step = w // 9
    for x in range(-h, w + h, step):
        p.line([x, h, x + h * .42, h * .58], fill=(255, 255, 255, 46), width=max(1, w // 110))
        p.line([x + h * .42, h, x, h * .58], fill=(170, 140, 214, 30), width=max(1, w // 160))
    fade = Image.fromarray((np.clip((np.linspace(0, 1, h) - .6) / .4, 0, 1)[:, None] * np.ones((1, w)) * 255).astype(np.uint8), 'L')
    plaid.putalpha(Image.composite(plaid.getchannel('A'), Image.new('L', (w, h), 0), fade))
    base.alpha_composite(plaid)
    return base

def sparkle(draw, x, y, r, colour):
    draw.polygon([(x, y - r), (x + r * .22, y - r * .22), (x + r, y), (x + r * .22, y + r * .22), (x, y + r), (x - r * .22, y + r * .22), (x - r, y), (x - r * .22, y - r * .22)], fill=colour)

def tall(w, h, name):
    k = 4                                    # drawn four times as large, then reduced: smooth edges everywhere
    W, H = w * k, h * k
    art = backdrop(W, H)
    d = ImageDraw.Draw(art)
    for x, y, r, a in [(.16, .09, .030, 230), (.30, .17, .014, 200), (.86, .30, .020, 220), (.10, .36, .012, 180), (.74, .08, .011, 190), (.90, .47, .010, 170)]:
        sparkle(d, x * W, y * H, r * W * 1.6, (255, 255, 255, a))
    font = ImageFont.truetype('C:/Windows/Fonts/segoesc.ttf', int(W * .2))
    text = 'Hello!'                          # no name: she has the one the user gives her
    box = d.textbbox((0, 0), text, font=font)
    tx, ty = (W - (box[2] - box[0])) / 2 - box[0], H * .055
    shade = Image.new('RGBA', (W, H), (0, 0, 0, 0)); ImageDraw.Draw(shade).text((tx, ty + W * .008), text, font=font, fill=(190, 120, 160, 120))
    art.alpha_composite(shade.filter(ImageFilter.GaussianBlur(W * .012)))
    d.text((tx, ty), text, font=font, fill=(214, 92, 138, 255))
    girl = cut(frame(clip, pick))
    gh = int(H * .70); gw = int(girl.width * gh / girl.height)
    if gw > W * .98: gw = int(W * .98); gh = int(girl.height * gw / girl.width)
    girl = girl.resize((gw, gh), Image.LANCZOS)
    gx, gy = (W - gw) // 2, H - gh - int(H * .035)
    floor = Image.new('RGBA', (W, H), (0, 0, 0, 0))
    ImageDraw.Draw(floor).ellipse([gx + gw * .12, H - H * .06, gx + gw * .88, H - H * .012], fill=(120, 80, 150, 90))
    art.alpha_composite(floor.filter(ImageFilter.GaussianBlur(W * .03)))
    art.alpha_composite(girl, (gx, gy))
    art.convert('RGB').resize((w, h), Image.LANCZOS).save('%s/%s' % (out, name))

def small(size, name):
    k = 4; S = size * k
    art = backdrop(S, S)
    girl = cut(frame(17, 0))                                           # standing, facing the viewer, smiling
    head = girl.crop((0, 0, girl.width, int(girl.width * 1.0)))          # head and shoulders
    head = head.resize((int(S * 1.02), int(S * 1.02 * head.height / head.width)), Image.LANCZOS)
    art.alpha_composite(head, ((S - head.width) // 2, int(S * .08)))
    art.convert('RGB').resize((size, size), Image.LANCZOS).save('%s/%s' % (out, name))

tall(328, 628, 'wizard.bmp')              # twice the classic 164 x 314: sharp on scaled screens too
small(110, 'wizard-small.bmp')
Image.open(out + '/wizard.bmp').save(out + '/preview.png'); Image.open(out + '/wizard-small.bmp').resize((220, 220), Image.LANCZOS).save(out + '/preview-small.png')
print('written')

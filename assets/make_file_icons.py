from PIL import Image, ImageDraw, ImageFont, ImageFilter

S = 1024

def font(size):
    for name in ["segoeuib.ttf", "arialbd.ttf"]:
        try:
            return ImageFont.truetype(name, size)
        except Exception:
            pass
    return ImageFont.load_default()

def make_icon(label, colors, out):
    dark, mid, light, border = colors
    img = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)

    # soft shadow
    shadow = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    sd = ImageDraw.Draw(shadow)
    sd.rounded_rectangle([150, 420, 890, 850], radius=70, fill=(0, 0, 0, 55))
    shadow = shadow.filter(ImageFilter.GaussianBlur(24))
    img = Image.alpha_composite(img, shadow)
    d = ImageDraw.Draw(img)

    layers = [
        (150, 390, 800, 790, dark),
        (200, 330, 850, 760, mid),
        (250, 270, 900, 700, light),
    ]
    for i, (x1, y1, x2, y2, color) in enumerate(layers):
        d.rounded_rectangle([x1, y1, x2, y2], radius=55, fill=color, outline=border, width=8)
        # page edge
        d.rounded_rectangle([x2 - 34, y1 + 22, x2 - 10, y2 - 22], radius=12, fill=(255, 255, 255, 215))
        # spine
        d.rounded_rectangle([x1 + 18, y1 + 24, x1 + 52, y2 - 24], radius=14, fill=(255, 255, 255, 55))

    # zipper on top layer
    zx = 545
    d.rounded_rectangle([zx - 20, 300, zx + 20, 640], radius=14, fill=(255, 255, 255, 235))
    for y in range(330, 620, 30):
        d.rounded_rectangle([zx - 28, y, zx + 28, y + 12], radius=6, fill=border)
    # pull tab
    d.rounded_rectangle([zx - 50, 285, zx + 50, 345], radius=22, fill=(255, 255, 255, 245), outline=border, width=6)
    d.ellipse([zx - 22, 300, zx + 22, 344], fill=border)
    d.rounded_rectangle([zx - 9, 340, zx + 9, 380], radius=8, fill=(255, 255, 255, 245), outline=border, width=5)

    # format tag
    tag = [295, 565, 505, 665]
    d.rounded_rectangle(tag, radius=18, fill=(255, 255, 255, 245), outline=border, width=6)
    f = font(74)
    text = label
    bbox = d.textbbox((0, 0), text, font=f)
    tw = bbox[2] - bbox[0]
    th = bbox[3] - bbox[1]
    d.text((tag[0] + (tag[2]-tag[0]-tw)/2, tag[1] + (tag[3]-tag[1]-th)/2 - 8), text, font=f, fill=border)

    # small highlight
    d.rounded_rectangle([285, 292, 500, 316], radius=12, fill=(255, 255, 255, 80))
    img.save(out + ".png")
    img.resize((256, 256), Image.LANCZOS).save(out + "-256.png")
    sizes = [(256,256),(128,128),(64,64),(48,48),(40,40),(32,32),(24,24),(20,20),(16,16)]
    img.save(out + ".ico", sizes=sizes, bitmap_format="bmp")

make_icon("RAR", ((59, 7, 100, 255), (109, 40, 217, 255), (139, 92, 246, 255), (46, 16, 101, 255)), "assets/icons/archive-rar")
make_icon("ZIP", ((120, 53, 15, 255), (217, 119, 6, 255), (245, 158, 11, 255), (92, 45, 10, 255)), "assets/icons/archive-zip")
make_icon("7Z",  ((19, 78, 74, 255), (13, 148, 136, 255), (20, 184, 166, 255), (8, 47, 46, 255)), "assets/icons/archive-7z")
make_icon("TAR", ((30, 41, 59, 255), (71, 85, 105, 255), (100, 116, 139, 255), (15, 23, 42, 255)), "assets/icons/archive-tar")
print("file icons created")
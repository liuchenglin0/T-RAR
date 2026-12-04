from PIL import Image, ImageDraw, ImageFilter, ImageFont

S = 1024
img = Image.new("RGBA", (S, S), (0, 0, 0, 0))
draw = ImageDraw.Draw(img)

# outer rounded square with vertical gradient
radius = 225
mask = Image.new("L", (S, S), 0)
md = ImageDraw.Draw(mask)
md.rounded_rectangle([38, 38, S-38, S-38], radius=radius, fill=255)
grad = Image.new("RGBA", (S, S), (0, 0, 0, 0))
gd = ImageDraw.Draw(grad)
top = (43, 196, 106)
bottom = (12, 138, 62)
for y in range(S):
    t = y / (S - 1)
    r = int(top[0] + (bottom[0]-top[0])*t)
    g = int(top[1] + (bottom[1]-top[1])*t)
    b = int(top[2] + (bottom[2]-top[2])*t)
    gd.line([(0, y), (S, y)], fill=(r, g, b, 255))
img.paste(grad, (0, 0), mask)

# inner top highlight
highlight = Image.new("RGBA", (S, S), (0, 0, 0, 0))
hd = ImageDraw.Draw(highlight)
hd.rounded_rectangle([70, 62, S-70, 430], radius=180, fill=(255, 255, 255, 26))
img = Image.alpha_composite(img, highlight)

d = ImageDraw.Draw(img)

# white archive box
box = [236, 300, 788, 806]
d.rounded_rectangle(box, radius=54, fill=(255, 255, 255, 255))
# lid seam
d.rounded_rectangle([260, 318, 764, 430], radius=40, fill=(246, 252, 248, 255))
# zipper strip
zip_color = (14, 138, 62, 255)
for y in range(470, 760, 34):
    d.rounded_rectangle([492, y, 532, y+18], radius=9, fill=zip_color)
# zipper pull
d.rounded_rectangle([472, 398, 552, 456], radius=18, fill=zip_color)
d.ellipse([488, 414, 536, 462], fill=(255, 255, 255, 255), outline=zip_color, width=8)
d.rounded_rectangle([500, 454, 524, 486], radius=10, fill=zip_color)
# subtle bottom shadow inside box
d.rounded_rectangle([260, 760, 764, 800], radius=35, fill=(238, 248, 242, 255))
# tiny brand mark on lid
d.rounded_rectangle([300, 352, 466, 400], radius=12, fill=(223, 244, 231, 255))
try:
    brand_font = ImageFont.truetype("arialbd.ttf", 36)
except Exception:
    brand_font = ImageFont.load_default()
brand = "JL"
bb = d.textbbox((0, 0), brand, font=brand_font)
d.text((300 + (166 - (bb[2] - bb[0])) / 2 - bb[0],
        352 + (48 - (bb[3] - bb[1])) / 2 - bb[1]),
       brand, font=brand_font, fill=(22, 163, 74, 255))

# slight outer border
border = Image.new("RGBA", (S, S), (0, 0, 0, 0))
bd = ImageDraw.Draw(border)
bd.rounded_rectangle([38, 38, S-38, S-38], radius=radius, outline=(255, 255, 255, 58), width=4)
img = Image.alpha_composite(img, border)

img.save("assets/app-1024.png")
sizes = [(256,256),(128,128),(64,64),(48,48),(40,40),(32,32),(24,24),(20,20),(16,16)]
img.save("assets/app.ico", sizes=sizes)
# a 256 png preview
img.resize((256,256), Image.LANCZOS).save("assets/app-256.png")
print("icon created")

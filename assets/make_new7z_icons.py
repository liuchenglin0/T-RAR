from PIL import Image
import os

root = os.path.join(os.path.dirname(__file__), "icons")
src_dir = os.path.join(root, "new7z")
sizes = [(16,16),(20,20),(24,24),(32,32),(40,40),(48,48),(64,64),(128,128),(256,256)]
for name in ["7z","zip","rar","tar","gz","bz2","xz","iso"]:
    src = os.path.join(src_dir, name + ".png")
    img = Image.open(src).convert("RGBA")
    out = os.path.join(root, "archive-" + name + ".ico")
    img.save(out, format="ICO", sizes=sizes, bitmap_format="bmp")
    print(out)

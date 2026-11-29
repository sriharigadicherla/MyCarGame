import os
from PIL import Image, ImageDraw

out_dir = r"Assets/Textures/UI/Procedural"
os.makedirs(out_dir, exist_ok=True)

# 1. Ghat Road Thumbnail (Warm sunset hill pass with winding curve)
img_ghat = Image.new("RGBA", (128, 80), (0, 0, 0, 255))
draw = ImageDraw.Draw(img_ghat)

# Sunset gradient
for y in range(80):
    r = int(245 - y * 1.5)
    g = int(120 - y * 1.0)
    b = int(40 + y * 0.8)
    draw.line([(0, y), (128, y)], fill=(max(0, min(255, r)), max(0, min(255, g)), max(0, min(255, b)), 255))

# Mountain Silhouettes
draw.polygon([(0, 80), (0, 48), (35, 28), (75, 42), (105, 20), (128, 34), (128, 80)], fill=(45, 25, 40, 255))
draw.polygon([(20, 80), (55, 38), (85, 52), (120, 32), (128, 45), (128, 80)], fill=(32, 18, 30, 255))

# Serpentine winding road
curve_pts = [(10, 78), (35, 62), (85, 66), (60, 48), (95, 36)]
draw.line(curve_pts, fill=(255, 215, 60, 255), width=5, joint="curve")
draw.line(curve_pts, fill=(255, 100, 30, 255), width=2, joint="curve")

img_ghat.save(os.path.join(out_dir, "thumb_ghatroad.png"), "PNG")
print("Saved thumb_ghatroad.png")

# 2. Mountain Road Thumbnail (Alpine snowy peaks with blue sky)
img_mtn = Image.new("RGBA", (128, 80), (0, 0, 0, 255))
draw_mtn = ImageDraw.Draw(img_mtn)

# Alpine sky gradient
for y in range(80):
    r = int(45 + y * 1.2)
    g = int(120 + y * 1.2)
    b = int(215 + y * 0.4)
    draw_mtn.line([(0, y), (128, y)], fill=(max(0, min(255, r)), max(0, min(255, g)), max(0, min(255, b)), 255))

# Rocky peaks
draw_mtn.polygon([(5, 80), (50, 18), (95, 80)], fill=(75, 90, 110, 255))
draw_mtn.polygon([(55, 80), (100, 24), (128, 65), (128, 80)], fill=(65, 80, 100, 255))

# Snow caps
draw_mtn.polygon([(40, 34), (50, 18), (62, 34), (52, 38)], fill=(245, 250, 255, 255))
draw_mtn.polygon([(90, 38), (100, 24), (112, 38), (104, 42)], fill=(245, 250, 255, 255))

# Mountain pass road
draw_mtn.line([(0, 74), (128, 54)], fill=(35, 42, 50, 255), width=5)
draw_mtn.line([(0, 74), (128, 54)], fill=(255, 255, 255, 255), width=1)

img_mtn.save(os.path.join(out_dir, "thumb_mountain.png"), "PNG")
print("Saved thumb_mountain.png")

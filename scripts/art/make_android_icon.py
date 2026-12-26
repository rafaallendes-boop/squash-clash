#!/usr/bin/env python3
"""Android's adaptive icon, from the app's own icon (icon-1024.png). Needs Pillow.

Android draws two 108 dp layers and each phone cuts its own shape out of the middle 72 dp, so the whole icon goes there: the
background is the icon's flat ink and the foreground is the icon at 72/108 of the canvas.
"""
from pathlib import Path

from PIL import Image

ART = Path(__file__).resolve().parents[2] / 'Assets/SquashClash/Art/Release'
SIZE = 432  # 108 dp on the densest phones (xxxhdpi)

icon = Image.open(ART / 'icon-1024.png').convert('RGB')
Image.new('RGB', (SIZE, SIZE), icon.getpixel((0, 0))).save(ART / 'icon-android-background.png')
inner = SIZE * 72 // 108
foreground = Image.new('RGBA', (SIZE, SIZE), (0, 0, 0, 0))
foreground.paste(icon.resize((inner, inner), Image.LANCZOS), ((SIZE - inner) // 2,) * 2)
foreground.save(ART / 'icon-android-foreground.png')

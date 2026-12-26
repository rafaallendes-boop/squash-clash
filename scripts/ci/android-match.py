#!/usr/bin/env python3
"""Plays a whole match on the emulator with real touches: from the menu to the card that says who won.

Run it after scripts/ci/android-smoke.sh, with the game open on its menu. It reads the screen with tesseract to know which button to touch,
because Unity draws its own interface and Android's tools do not see it. In the match it aims and releases without looking at the ball: it is
expected to lose, what matters is that the points are played and the match ends.
"""
import base64
import io
import re
import subprocess
import sys
import time

from PIL import Image

APP = 'cl.rafaallendes.squashclash'
LIMIT = 1200
frames = []


def adb(*args):
    return subprocess.run(['adb', *args], capture_output=True, check=False).stdout


def look():
    image = Image.open(io.BytesIO(adb('exec-out', 'screencap', '-p'))).convert('RGB')
    big = image.resize((image.width * 2, image.height * 2))
    big.save('/tmp/look.png')
    table = subprocess.run(['tesseract', '/tmp/look.png', '-', '--psm', '11', 'tsv'], capture_output=True, text=True, check=False).stdout
    words = []
    for line in table.splitlines()[1:]:
        cells = line.split('\t')
        if len(cells) == 12 and cells[11].strip() and float(cells[10]) > 40:
            left, top, width, height = map(int, cells[6:10])
            words.append((cells[11].strip(), (left + width / 2) / big.width, (top + height / 2) / big.height))
    small = image.copy()
    small.thumbnail((200, 440))
    frames.append(small)
    return image, words


def print_sheet(name):
    columns = 10
    width, height = frames[0].size
    rows = (len(frames) + columns - 1) // columns
    sheet = Image.new('RGB', (columns * (width + 4), rows * (height + 4)))
    for i, frame in enumerate(frames):
        sheet.paste(frame, ((i % columns) * (width + 4), (i // columns) * (height + 4)))
    out = io.BytesIO()
    sheet.save(out, 'JPEG', quality=60)
    print('SMOKE-JPEG-' + name + ' ' + base64.b64encode(out.getvalue()).decode())


def fail(message):
    print_sheet('match')
    print('::error::' + message)
    sys.exit(1)


image, _ = look()
size = image.size


def at(x, y):
    return str(int(x * size[0])), str(int(y * size[1]))


def tap(x, y):
    adb('shell', 'input', 'tap', *at(x, y))


def shot(x, y):
    """Finger on the front wall, pull down, release."""
    adb('shell', 'input', 'swipe', *at(x, y), *at(x, y + 0.2), '450')


start = time.time()
playing = False
round_ = 0
while True:
    elapsed = time.time() - start
    if elapsed > LIMIT:
        fail('The match did not end in time.')
    if not adb('shell', 'pidof', APP).strip():
        fail('The game closed by itself during the match.')
    image, words = look()
    text = ' '.join(word for word, _, _ in words)
    print(f'[match] {elapsed:4.0f}s playing={playing} {text[:200]}', flush=True)
    if re.search(r'MATCH OVER|VICTORY|DEFEAT|Rematch', text):
        break
    if 'CHOOSE YOUR PLAYER' in text:
        # Its button is slanted black letters on yellow, which tesseract misses.
        print('[match] touch Select')
        tap(0.5, 0.94)
        time.sleep(3)
        continue
    button = next(((word, x, y) for name in ('Skip', 'Next', 'Play', 'Resume', 'Continue') for word, x, y in words if word.strip(".,!'") == name), None)
    if button and not (playing and button[0] == 'Play'):
        print('[match] touch ' + button[0])
        tap(button[1], button[2])
        time.sleep(3)
    elif elapsed < 5:
        tap(0.35, 0.635)
        time.sleep(3)
    else:
        playing = True
        for _ in range(4):
            round_ += 1
            shot(0.38 if round_ % 2 else 0.62, 0.42)
            time.sleep(0.6)

print(f'[match] the match ended after {time.time() - start:.0f} s')
time.sleep(4)
image, _ = look()
out = io.BytesIO()
image.save(out, 'JPEG', quality=75)
print('SMOKE-JPEG-result ' + base64.b64encode(out.getvalue()).decode())
print_sheet('match')
log = adb('logcat', '-d', '-s', 'Unity', 'AndroidRuntime', 'DEBUG').decode(errors='replace')
errors = [line for line in log.splitlines() if re.search(r'Exception|DllNotFound|EntryPointNotFound|SIG(ILL|SEGV|ABRT)', line)]
if errors:
    print('\n'.join(errors[:40]))
    fail('Exceptions in the game log.')
print('ANDROID-MATCH: OK')

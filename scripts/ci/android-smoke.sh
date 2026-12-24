#!/usr/bin/env bash
# Opens the APK on the emulator of .github/workflows/android-build.yml: it has to reach the first screen without an exception. The
# emulator draws in software, so it says nothing about speed, touch or sound: those need a real phone.
# Usage: scripts/ci/android-smoke.sh <apk>
set -euo pipefail
app=cl.rafaallendes.squashclash
adb logcat -G 8M
adb install -r "$1"
adb shell getprop ro.product.cpu.abilist
# A phone that has just been switched on for the first time still changes its settings and its home screen, and closes what is open.
# Its own notices (a slow home screen, how to leave full screen) take the focus, and the game waits for it.
adb shell settings put global hide_error_dialogs 1
adb shell settings put secure immersive_mode_confirmations confirmed
# Fewer pixels to draw in software, same shape.
adb shell wm size 540x1200
adb shell wm density 210
sleep 60
adb shell am broadcast -a android.intent.action.CLOSE_SYSTEM_DIALOGS > /dev/null
adb logcat -c
adb shell am start -W -n "$app/com.unity3d.player.UnityPlayerGameActivity"
booted=0
for _ in $(seq 60); do
    sleep 5
    if adb logcat -d -s Unity | grep -q '\[SquashClash\] display '; then booted=1; break; fi
    adb shell pidof "$app" > /dev/null || break
done
# The log says that the game runs, not that it draws: wait until the picture is more than the splash screen's flat colour.
python3 -m pip install --quiet pillow
drawn=0
for i in $(seq 16); do
    sleep 15
    adb exec-out screencap -p > /tmp/android-smoke.png || true
    colours=$(python3 -c "from PIL import Image; print(len(Image.open('/tmp/android-smoke.png').convert('RGB').getcolors(1 << 24)))" || echo 0)
    echo "picture $i: $colours colours"
    if (( colours > 3000 )); then drawn=1; break; fi
done
# The first picture can still lack textures that Unity uploads in the frames after it.
sleep 90
adb exec-out screencap -p > /tmp/android-smoke.png || true
echo "--- system log"
adb logcat -d -s ActivityTaskManager ActivityManager WindowManager lowmemorykiller | grep -iE "squashclash|config" | tail -n 25 || true
echo "--- game log"
adb logcat -d -s Unity AndroidRuntime DEBUG SquashClash | grep -v "UnityEngine.DebugLogHandler\|: $" | tail -n 80
adb logcat -d | grep -iE "Renderer:|Vulkan API|OpenGL ES|GfxDevice|swiftshader" | tail -n 12 || true
# The artifacts of a public repository are public: the picture goes to the log, small.
print_picture() {
    python3 - "$1" "$2" <<'PY'
import base64, io, sys
from PIL import Image
image = Image.open(sys.argv[2]).convert('RGB')
image.thumbnail((540, 1200))
out = io.BytesIO()
image.save(out, 'JPEG', quality=70)
print('SMOKE-JPEG-' + sys.argv[1] + ' ' + base64.b64encode(out.getvalue()).decode())
PY
}
print_picture default /tmp/android-smoke.png
adb shell pidof "$app" > /dev/null || { echo '::error::The game closed by itself.'; exit 1; }
[[ "$booted" == 1 ]] || { echo '::error::The game did not reach its first screen.'; exit 1; }
[[ "$drawn" == 1 ]] || { echo '::error::The game runs but its first screen was never drawn.'; exit 1; }
if adb logcat -d -s Unity | grep -E 'Exception|DllNotFound|EntryPointNotFound'; then echo '::error::Exceptions in the game log.'; exit 1; fi
echo 'ANDROID-SMOKE: OK'
# The emulator gets OpenGL ES by default; most phones get Vulkan. The same screen with it. It only informs.
adb shell am force-stop "$app"
adb shell am start -W -n "$app/com.unity3d.player.UnityPlayerGameActivity" --es unity "-force-vulkan" || true
sleep 120
adb exec-out screencap -p > /tmp/android-smoke-vulkan.png && print_picture vulkan /tmp/android-smoke-vulkan.png || true
adb logcat -d -s Unity | grep -E "probe|Exception|Vulkan" | tail -n 12 || true

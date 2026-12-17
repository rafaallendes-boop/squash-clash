# SP-82 · Verificación de las licencias tipográficas (AS-2)

16 dic 2026. Autoría de Codex. Revisión independiente de Claude pendiente.

## Archivos de licencia

Los dos archivos de `Assets/SquashClash/Runtime/Visual/Fonts/` incluyen el aviso de copyright y el texto de la SIL Open Font License 1.1, desde el preámbulo hasta el descargo final.

| Fuente en el repositorio | Destino en `StreamingAssets/Licenses/` | SHA-256 |
|---|---|---|
| `OFL.txt` (Rubik) | `Rubik-OFL.txt` | `e3b3b4e82f3a0cd32d458b1f14ea855b6fc0d94bf56fd52b982f836b9e8338a3` |
| `Barlow-OFL.txt` | `Barlow-OFL.txt` | `10b0e6bb43166a50fbe7cde2895bd7f703738a5da843acb5c97c95dc9ea26817` |

Desde la raíz del repositorio, ejecutar este cotejo tras `scripts/check-release.sh` sobre el mismo `HEAD`. El gate genera `Builds/iOS-dev` y `Builds/iOS-prod` en este worktree. `cmp` termina con código 0 para cada copia idéntica.

```sh
(
    set -eu
    git rev-parse HEAD
    build_number=$(git rev-list --count HEAD)
    fonts=Assets/SquashClash/Runtime/Visual/Fonts
    shasum -a 256 "$fonts/OFL.txt" "$fonts/Barlow-OFL.txt"
    for profile in dev prod; do
        export_dir="Builds/iOS-$profile"
        licenses="$export_dir/Data/Raw/Licenses"
        test "$(plutil -extract CFBundleShortVersionString raw "$export_dir/Info.plist")" = 1.0
        test "$(plutil -extract CFBundleVersion raw "$export_dir/Info.plist")" = "$build_number"
        cmp "$fonts/OFL.txt" "$licenses/Rubik-OFL.txt"
        cmp "$fonts/Barlow-OFL.txt" "$licenses/Barlow-OFL.txt"
        shasum -a 256 "$licenses/Rubik-OFL.txt" "$licenses/Barlow-OFL.txt"
    done
)
```

## Tabla `name` de los TTF

`fontTools` no estaba instalado. Se leyó la tabla `name` con `struct` de Python 3.9.6. Los registros Macintosh y Windows coinciden para los IDs 0 (copyright), 5 (versión), 13 (licencia) y 14 (URL).

| Fuente | ID 5 | ID 0 |
|---|---|---|
| `Rubik-Regular.ttf`, `Rubik-Bold.ttf`, `Rubik-BoldItalic.ttf` | 1.100 | Copyright (c) 2015 by Hubert & Fischer. All rights reserved. Hebrew characters (c) 2016 by Meir Sadan. |
| `BarlowCondensed-ExtraBoldItalic.ttf` | 1.408 | Copyright 2017 The Barlow Project Authors (https://github.com/jpt/barlow) |

El ID 13 declara la SIL Open Font License, versión 1.1, en los cuatro archivos. El ID 14 apunta a `http://scripts.sil.org/OFL`.

```sh
python3 - <<'PY'
from pathlib import Path
from struct import iter_unpack, unpack_from

for font in sorted(Path('Assets/SquashClash/Runtime/Visual/Fonts').glob('*.ttf')):
    data = font.read_bytes()
    count = unpack_from('>H', data, 4)[0]
    tables = iter_unpack('>4sIII', data[12:12 + 16 * count])
    _, _, offset, length = next(row for row in tables if row[0] == b'name')
    names = data[offset:offset + length]
    _, records, strings = unpack_from('>HHH', names)
    print(font.name)
    for platform, encoding, language, name, size, start in iter_unpack('>6H', names[6:6 + 12 * records]):
        if name in (0, 5, 13, 14):
            codec = 'utf-16-be' if platform in (0, 3) else 'mac_roman'
            value = names[strings + start:strings + start + size].decode(codec)
            print(name, platform, encoding, hex(language), value)
PY
```

## Comprobación de la versión 1.0

`PlayerBuildAssets.PrepareForBuild` registra ambos archivos con `AddAdditionalPathToStreamingAssets` en `BuildScript.cs`. `scripts/check-release.sh` exporta `dev` y `prod` e invoca `scripts/verify-ios-export.py` para cada perfil. El verificador compara con `read_bytes()` cada copia de `Data/Raw/Licenses/` con su original y falla si falta un archivo o difieren los bytes. `AppStoreReadinessTests.FontLicenses_AreRegisteredAndDisclosedInCredits` cubre el registro, el aviso de copyright, el encabezado OFL y la clave del aviso de Créditos en español e inglés.

## Resultados

Registrados por SC-PM el 16 dic 2026, 22:53 hora de Chile, sobre el `HEAD` `5108ba84` (árbol limpio). `scripts/check-release.sh` exportó `dev` y `prod` frescos (build 2111, versión 1.0, `gitHash` `5108ba84`) y terminó con `RELEASE-CHECK: OK` (`flags=OK` en ambos perfiles).

```text
HEAD 5108ba8436c465a78abe13893cebaf56010993e6
e3b3b4e82f3a0cd32d458b1f14ea855b6fc0d94bf56fd52b982f836b9e8338a3  Assets/SquashClash/Runtime/Visual/Fonts/OFL.txt
10b0e6bb43166a50fbe7cde2895bd7f703738a5da843acb5c97c95dc9ea26817  Assets/SquashClash/Runtime/Visual/Fonts/Barlow-OFL.txt
cmp Rubik dev exit=0
cmp Barlow dev exit=0
cmp Rubik prod exit=0
cmp Barlow prod exit=0
```

Comandos ejecutados desde la raíz del repositorio, con `fonts=Assets/SquashClash/Runtime/Visual/Fonts`:

```sh
for p in dev prod; do
  d=Builds/iOS-$p/Data/Raw/Licenses
  cmp "$fonts/OFL.txt" "$d/Rubik-OFL.txt"
  cmp "$fonts/Barlow-OFL.txt" "$d/Barlow-OFL.txt"
done
```

Los dos archivos de licencia están en `Builds/iOS-dev/Data/Raw/Licenses/` y `Builds/iOS-prod/Data/Raw/Licenses/` y coinciden byte a byte con los originales.


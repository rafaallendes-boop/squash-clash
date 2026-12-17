# SP-80 · Verificación de las licencias tipográficas (AS-2)

16 dic 2026. Autoría de Codex. Revisión independiente de Claude pendiente.

## Archivos de licencia

Los dos archivos de `Assets/SquashClash/Runtime/Visual/Fonts/` incluyen el aviso de copyright y el texto de la SIL Open Font License 1.1, desde el preámbulo hasta el descargo final.

| Fuente en el repositorio | Destino en `StreamingAssets/Licenses/` | SHA-256 |
|---|---|---|
| `OFL.txt` (Rubik) | `Rubik-OFL.txt` | `e3b3b4e82f3a0cd32d458b1f14ea855b6fc0d94bf56fd52b982f836b9e8338a3` |
| `Barlow-OFL.txt` | `Barlow-OFL.txt` | `10b0e6bb43166a50fbe7cde2895bd7f703738a5da843acb5c97c95dc9ea26817` |

El cotejo con `cmp` de los dos archivos dio salida 0 en la exportación iOS `prod` del 15 dic 2026 (`9e99a957`, versión 0.1.0, worktree `sc-traits`). El proyecto Xcode de esa exportación incluye `Data` entre sus recursos.

```sh
fonts=Assets/SquashClash/Runtime/Visual/Fonts
exported_licenses=../sc-traits/Builds/iOS-prod/Data/Raw/Licenses
shasum -a 256 "$fonts/OFL.txt" "$fonts/Barlow-OFL.txt"
cmp "$fonts/OFL.txt" "$exported_licenses/Rubik-OFL.txt"
cmp "$fonts/Barlow-OFL.txt" "$exported_licenses/Barlow-OFL.txt"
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

**Resultado de `check-release` para 1.0** pendiente de ejecución y registro por SC-PM.

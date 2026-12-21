// Original Cobre environment. Regenerate with Node 22+ without Unity or external packages.
// Coordinates are normalized from the bottom left, as in CobreClub.cs. Every patch
// has an eight-texel gutter so the court retains its edges in the smaller mip levels.
import { crc32, deflateSync } from 'node:zlib';
import { writeFileSync } from 'node:fs';

// --theme cobre|barrio|noche|show (default cobre). Barrio, Noche and Show live in court-theme-atlas.mjs and write Visual/Court-<theme>.png;
// the Cobre path below is untouched, so Visual/Cobre.png regenerates byte for byte.
const themeArg = process.argv.indexOf('--theme');
const theme = themeArg > 0 ? process.argv[themeArg + 1] : 'cobre';
if (theme !== 'cobre') {
    if (theme !== 'barrio' && theme !== 'noche' && theme !== 'show') { console.error('Unknown theme: ' + theme); process.exit(1); }
    const { buildTheme } = await import('./court-theme-atlas.mjs');
    buildTheme(theme);
    process.exit(0);
}

const size = 1024;
const pixels = Buffer.alloc(size * (size * 3 + 1));
const { sin, cos, abs, exp, min, max, floor, hypot, atan2, PI } = Math;
const clamp = v => max(0, min(v, 1));
const frac = x => x - floor(x);
const lerp = (a, b, t) => a + (b - a) * clamp(t);
const tint = (a, b, t) => a.map((v, i) => lerp(v, b[i], t));
const scale = (rgb, factor, add = 0) => rgb.map(v => v * factor + add);
const smooth = x => x * x * (3 - 2 * x);
const edge = (x, w) => smooth(clamp(x / w + .5));
const bell = x => exp(-x * x);
function hash(x, y) {
    let n = Math.imul(x, 16777619) ^ Math.imul(y, 2246822519);
    n = Math.imul(n ^ n >>> 16, 0x7feb352d);
    n = Math.imul(n ^ n >>> 15, 0x846ca68b);
    return ((n ^ n >>> 16) >>> 0) / 4294967296;
}
function noise(x, y) {
    const fx = floor(x), fy = floor(y), t = smooth(frac(x));
    return lerp(lerp(hash(fx, fy), hash(fx + 1, fy), t),
                lerp(hash(fx, fy + 1), hash(fx + 1, fy + 1), t), smooth(frac(y))) - .5;
}
function patch(x0, y0, w, h, shade) {
    for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) {
        const u = clamp((x + .5 - 8) / (w - 16)), v = clamp((y + .5 - 8) / (h - 16));
        const rgb = shade(u, v, x, y);
        const pos = (size - 1 - y0 - y) * (1 + 3 * size) + 1 + (x0 + x) * 3;
        for (let i = 0; i < 3; i++) pixels[pos + i] = Math.round(255 * clamp(rgb[i] / 255));
    }
}

// Honey-stained ash. Each board has its own veins, its end grain and a fine bevel.
// The diagonal falloff follows the key from court right, with softer reflected light.
patch(0, 0, 512, 1024, (u, v) => {
    const plank = floor(u * 38), row = v * 5.4 + hash(plank, 7), board = floor(row);
    const s = frac(u * 38), r = frac(row);
    const vein = s + .28 * noise(u * 12, v * 16) + .17 * noise(u * 89, v * 8);
    const grain = noise(vein * 16 + plank, v * 15) * 12 + noise(vein * 42, v * 115) * 5;
    const cut = smooth(clamp(min(s, 1-s) * 18)) * smooth(clamp(min(r, 1-r) * 120));
    const light = .76 + .23 * bell((u - .43) * 2.2) * bell((v - .44) * 1.67)
                      + .07 * edge(.78 - v + .39 * u, .09);
    const bounce = 20 * bell((v - u * .34 - .07) * 8) + 19 * bell((v - u * .34 - .35) * 7);
    const ao = 1 - .42 * exp(-min(u, 1 - u) * 15) - .46 * exp(-v * 26) - .35 * exp((v - 1) * 45);
    const tone = .92 + .12 * hash(plank, board) + .06 * hash(plank, -1);
    const wood = scale([191, 124 + hash(plank, 17) * 8, 73], tone * (.80 + .20 * cut), grain);
    return scale(wood, light * ao, bounce * ao);
});

// Original sunrise seal, two short copper chevrons and fine ribs in smoked metal.
function frieze(u, v, front) {
    const x = (u - .5) * (front ? 6.4 : 9.75), y = v * 6 - 5.28;
    const base = scale([44, 43, 51], .92 + .14 * cos(73 * x) + .16 * y);
    const copper = [241, 152, 94], cream = [255, 223, 170];
    if (front && abs(x) < .56) {
        const r = hypot(x, y), a = atan2(x, y);
        const sun = r < .245 && y > -.08;
        const bars = min(abs(y + .143), abs(y + .217)) < .019 && abs(x) < .29 + y * .36;
        const ray = abs(a) < PI * .53 && cos(a * 16) > .29 && r > .295 && r < .42 + .052 * cos(a * 8);
        if (sun || bars || ray) return ray ? copper : cream;
    }
    if (front && abs(y) < .021 && abs(x) > .68 && abs(x) < 2.82) return copper;
    if (front && abs(y) < .16 && abs(abs(x) - 2.57 - y * .58) < .04) return copper;
    return base;
}

// Plaster, scuffs, seams, grazing light, out-of-play cladding. Keep a clear field
// around the stroke markers: only low-contrast marks cross the live aim area.
function plaster(front) {
    return (u, v, x, y) => {
        const height = front ? 4.57 : 4.57 - 2.44 * u;
        const top = v * 6 - height;
        const speck = noise(u * 9, v * 9) * 9 + noise(u * 29, v * 29) * 6 + (hash(x, y) - .5) * 10;
        let color;
        if (top > .025) {
            color = frieze(u, v, front);
            if (!front) {
                const stripe = frac(u * 5 + top * .38);
                if (stripe < .42) color = tint(color, [154, 69, 49], .55 * edge(top - .21, .08));
                if (stripe > .44 && stripe < .48) color = tint(color, [243, 148, 77], .64);
            }
            if (top < .14) color = [27, 25, 35];
            if (v > .978) color = [241, 159, 91];
        } else {
            const glow = bell((u - .32) * 2) * bell((v - .59) * 1.9);
            const shafts = edge(u - v * .65 + .16, .10) * edge(.58 - u + v * .65, .11);
            color = front ? tint([164, 59, 46], [227, 111, 68], .82 * glow + .18 * shafts)
                          : tint([55, 50, 62], [122, 91, 91], .23 + .77 * glow);
            const scuffs = (n, f) => {
                const x = u * n, y = v * n * f + x * .32, i = floor(x), j = floor(y);
                const d = hypot(frac(x) - .5, frac(y) - .5);
                return d < .35 && hash(i, j) > .93 ? bell((d - .19) * 7) * (frac(y) + .1) : 0;
            };
            const scuff = scuffs(35, 1.3) + scuffs(69, .74) + scuffs(21, 1.4);
            const joint = frac(u * (front ? 4 : 6));
            const seam = joint < .013 ? .87 : joint < .026 ? 1.046 : 1;
            const ao = 1 - .32 * exp(-min(u, 1 - u) * 22) - .48 * exp(-v * 19) - .22 * exp(top * 4);
            color = scale(color, seam * ao * (1 - (.20 - .10 * glow) * scuff));
        }
        return scale(color, 1, speck);
    };
}
patch(512, 0, 512, 416, plaster(true));
patch(512, 416, 512, 256, plaster(false));

// A highland twilight panorama behind the gallery. The brighter band runs just
// above the terraces, leaving a quiet field under the scoreboard.
patch(512, 672, 512, 224, (u, v, x, y) => {
    const h = .28 + .036 * sin(u * 8);
    let color = tint([38, 31, 57], [228, 110, 71], bell((v - h) * 3.7));
    const cloud = noise(u * 21, v * 75) + .45 * noise(u * 41, v * 287);
    color = scale(color, 1, cloud * 11 + hash(x, y) * 4);
    // Compensate for the oblique view from the gallery and feather the horizon
    // in the texture itself. No extra passes for the small distant silhouette.
    const dy = v - .41;
    const d = hypot((u - .68 + .072 * dy) * 2.04, dy);
    color = tint(color, [251, 183, 111], edge(.055 - d, .012));
    for (let i = 0; i < 3; i++) {
        const mountain = .36 - .101 * i + .24 * noise(u * 21, i + 8) + .072 * noise(u * 110, i);
        color = tint(color, [[117, 62, 74], [73, 45, 62], [47, 36, 52]][i], edge(mountain - v, .010));
    }
    return color;
});
patch(512, 896, 512, 48, (u, v, x, y) => {
    const metal = tint([132, 119, 116], [248, 228, 199], .32 + v * .55 + .08 * cos(u * 13));
    const perforation = y % 5 === 1 && x % 5 === 2 ? .53 : 1;
    const rib = frac(u * 8) < .025 ? .65 : 1;
    return scale(metal, (v > .86 || v < .13 ? .29 : 1) * perforation * rib);
});
patch(512, 944, 384, 80, (u, v) => {
    const zig = abs(frac(u * 36) - .5);
    return abs(v - zig - .22) < .085 ? [195, 100, 63] : [92, 52, 57];
});
patch(896, 944, 128, 80, () => [255, 255, 255]);

// A minimal RGB8 PNG, with no colour profile to override Unity's importer.
function word(n) { const result = Buffer.alloc(4); result.writeUInt32BE(n); return result; }
function chunk(name, data) {
    const contents = Buffer.concat([Buffer.from(name), data]);
    return Buffer.concat([word(data.length), contents, word(crc32(contents))]);
}
writeFileSync(new URL('../../Assets/SquashClash/Runtime/Resources/Visual/Cobre.png', import.meta.url), Buffer.concat([
    Buffer.from('89504e470d0a1a0a', 'hex'),
    chunk('IHDR', Buffer.concat([word(size), word(size), Buffer.from([8, 2, 0, 0, 0])])),
    chunk('IDAT', deflateSync(pixels, {level: 9})), chunk('IEND', Buffer.alloc(0))
]));

// Court-barrio.png, Court-noche.png and Court-show.png, with the same patch layout as Cobre.png (see make-cobre-atlas.mjs, which calls this
// file for --theme barrio|noche). Original procedural art, no external packages. Normalized from the bottom left.
// Usage: node scripts/art/court-theme-atlas.mjs [barrio|noche|show ...]   (default: all three)
import { crc32, deflateSync } from 'node:zlib';
import { writeFileSync } from 'node:fs';

const size = 1024;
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
let pixels;
function patch(x0, y0, w, h, shade) {
    for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) {
        const u = clamp((x + .5 - 8) / (w - 16)), v = clamp((y + .5 - 8) / (h - 16));
        const rgb = shade(u, v, x, y);
        const pos = (size - 1 - y0 - y) * (1 + 3 * size) + 1 + (x0 + x) * 3;
        for (let i = 0; i < 3; i++) pixels[pos + i] = Math.round(255 * clamp(rgb[i] / 255));
    }
}

// ---------- shared pieces ----------
function floorShade(T) {
    return (u, v) => {
        const plank = floor(u * T.planks), row = v * T.rows + hash(plank, 7), board = floor(row);
        const s = frac(u * T.planks), r = frac(row);
        const vein = s + .28 * noise(u * 12, v * 16) + .17 * noise(u * 89, v * 8);
        const grain = noise(vein * 16 + plank, v * 15) * T.grain + noise(vein * 42, v * 115) * 5;
        const cut = smooth(clamp(min(s, 1 - s) * 18)) * smooth(clamp(min(r, 1 - r) * 120));
        const light = T.light(u, v);
        const ao = 1 - .42 * exp(-min(u, 1 - u) * 15) - .46 * exp(-v * 26) - .35 * exp((v - 1) * 45);
        const tone = .92 + .12 * hash(plank, board) + .06 * hash(plank, -1);
        let wood = scale([T.wood[0], T.wood[1] + hash(plank, 17) * 8, T.wood[2]], tone * (.80 + .20 * cut), grain);
        if (T.wear) wood = T.wear(wood, u, v, plank);
        const bounce = T.bounce(u, v);
        return wood.map((c, i) => (c * light + bounce * T.bounceTint[i]) * ao);
    };
}

function plasterShade(T, front) {
    const P = front ? T.front : T.side;
    return (u, v, x, y) => {
        const height = front ? 4.57 : 4.57 - 2.44 * u;
        const top = v * 6 - height;
        const speck = noise(u * 9, v * 9) * 9 + noise(u * 29, v * 29) * 6 + (hash(x, y) - .5) * T.speck;
        let color;
        if (top > .025) {
            color = T.frieze(u, v, front);
            if (!front) {
                const stripe = frac(u * 5 + top * .38);
                if (stripe < .42) color = tint(color, T.stripeA, .55 * edge(top - .21, .08));
                if (stripe > .44 && stripe < .48) color = tint(color, T.stripeB, .64);
            }
            if (top < .14) color = T.rail;
            if (v > .978) color = T.accent;
        } else {
            const glow = bell((u - .32) * 2) * bell((v - .59) * 1.9);
            const shafts = edge(u - v * .65 + .16, .10) * edge(.58 - u + v * .65, .11);
            color = tint(P.base, P.lit, P.glowAmt * glow + .18 * shafts * (front ? 1 : 0) + (front ? 0 : .23));
            const scuffs = (n, f, thr) => {
                const x = u * n, y = v * n * f + x * .32, i = floor(x), j = floor(y);
                const d = hypot(frac(x) - .5, frac(y) - .5);
                return d < .35 && hash(i, j) > thr ? bell((d - .19) * 7) * (frac(y) + .1) : 0;
            };
            const scuff = scuffs(35, 1.3, P.thr) + scuffs(69, .74, P.thr) + scuffs(21, 1.4, P.thr);
            const joint = frac(u * (front ? 4 : 6));
            const seam = joint < .013 ? .87 : joint < .026 ? 1.046 : 1;
            const ao = 1 - .32 * exp(-min(u, 1 - u) * 22) - .48 * exp(-v * 19) - .22 * exp(top * 4);
            color = scale(color, seam * ao * (1 - (.20 - .10 * glow) * scuff * P.scuffAmt));
            // Faint rubber ball marks: small dark smears, only where the plaster is the live area.
            if (P.marks) {
                const mx = u * 90, my = v * 90 * 1.4, ci = floor(mx), cj = floor(my);
                const d = hypot(frac(mx) - .5, frac(my) - .5);
                if (hash(ci, cj + 31) > P.marks && d < .3) color = scale(color, 1 - .16 * bell(d * 6));
                const stain = noise(u * 5, v * 3) + .5 * noise(u * 17, v * 9);
                color = scale(color, 1 + .09 * stain);
            }
        }
        return scale(color, 1, speck);
    };
}

function skyline(w, seed, hMin, hMax, wMin, wMax) {
    const top = new Float32Array(w), id = new Int32Array(w), start = new Int32Array(w), len = new Int32Array(w);
    let x = 0, n = 0;
    while (x < w) {
        const bw = wMin + floor(hash(n, seed) * (wMax - wMin)), h = hMin + hash(n, seed + 1) * (hMax - hMin), x0 = x;
        for (let i = 0; i < bw && x < w; i++, x++) { top[x] = h; id[x] = n; start[x] = x0; len[x] = bw; }
        n++;
    }
    return { top, id, start, len };
}
// Masks are drawn at SS times the texture size and read back as coverage, so silhouettes stay smooth when magnified.
const SS = 4;
function stampDisc(mask, w, h, cx, cy, r) {
    cx *= SS; cy *= SS; r *= SS; w *= SS; h *= SS;
    for (let y = floor(cy - r); y <= cy + r; y++) for (let x = floor(cx - r); x <= cx + r; x++)
        if (x >= 0 && x < w && y >= 0 && y < h && hypot(x - cx, y - cy) <= r) mask[y * w + x] = 1;
}
function coverage(mask, w, x, y) {
    let sum = 0;
    for (let j = 0; j < SS; j++) for (let i = 0; i < SS; i++) sum += mask[(y * SS + j) * w * SS + x * SS + i];
    return sum / (SS * SS);
}
function palm(mask, w, h, cx, height, lean, flip) {
    const topX = cx + lean * flip, topY = height;
    for (let s = 0; s <= 80; s++) {
        const t = s / 80;
        stampDisc(mask, w, h, cx + lean * flip * t * t, height * t, 2.3 - 1.1 * t);
    }
    for (let k = 0; k < 9; k++) {
        const th = -.35 + k * (PI * 1.28 / 8), L = 26 + 5 * hash(k, floor(cx));
        for (let s = 0; s <= 40; s++) {
            const t = s / 40;
            stampDisc(mask, w, h, topX + cos(th) * L * t, topY + sin(th) * L * t * .85 - 20 * t * t, 2.1 * (1 - t) + .55);
        }
    }
}

// ---------- the two themes ----------
const barrio = {
    id: 'barrio',
    floor: {
        planks: 30, rows: 5.0, grain: 9, wood: [190, 160, 122],
        light: (u, v) => .92 + .10 * bell((u - .5) * 2.0) * bell((v - .5) * 1.5) + .05 * noise(u * 3, v * 4),
        bounce: (u, v) => 9 * bell((v - u * .3 - .30) * 6), bounceTint: [1, 1, .9],
        wear: (wood, u, v, plank) => {
            // Used boards: pale worn centre lane, long scratches, a few dark dents.
            const lane = bell((u - .5) * 3.0) * (.5 + .5 * noise(u * 6, v * 5) * 2);
            let c = tint(wood, [222, 190, 140], .22 * lane);
            const scratch = noise(u * 260, v * 14 + plank) > .22 ? .88 : 1;
            const dent = hash(floor(u * 140), floor(v * 70)) > .985 ? .8 : 1;
            return scale(c, scratch * dent);
        }
    },
    front: { base: [158, 152, 140], lit: [190, 184, 170], glowAmt: .75, thr: .94, scuffAmt: .8, marks: .88 },
    side: { base: [166, 160, 148], lit: [200, 194, 180], glowAmt: .75, thr: .94, scuffAmt: .8, marks: .9 },
    speck: 12,
    rail: [46, 70, 56], accent: [92, 168, 118],
    stripeA: [70, 130, 96], stripeB: [226, 218, 186],
    frieze: (u, v, front) => {
        const x = (u - .5) * (front ? 6.4 : 9.75), y = v * 6 - 5.28;
        const base = scale([56, 108, 78], .94 + .06 * cos(60 * x) + .10 * y);
        if (abs(y + .04) < .016) return [226, 218, 186];
        if (front && abs(x) < .5 && abs(y + .3) < .09 && hypot(x * .6, (y + .3) * 1.6) < .2) return [226, 218, 186];
        return base;
    },
    tin: (u, v, x, y) => {
        const metal = tint([84, 124, 98], [150, 176, 156], .25 + v * .45 + .06 * cos(u * 13));
        const worn = .92 + .12 * noise(u * 30, v * 4);
        const perforation = y % 5 === 1 && x % 5 === 2 ? .55 : 1;
        return scale(metal, (v > .86 || v < .13 ? .45 : 1) * perforation * worn);
    },
    braid: (u, v) => {
        const zig = abs(frac(u * 36) - .5);
        return abs(v - zig - .22) < .085 ? [226, 218, 186] : [48, 96, 70];
    },
    pano: () => {
        // Midday behind the one-row crowd: pale blue sky, a clean cordillera with simple snow caps, and a hillside of zinc roofs.
        // Everything is low-frequency on purpose: the panel is magnified about four times on a phone.
        const ridge = (i, u) => [.50, .42, .35][i] + [.07, .06, .045][i] * (noise(u * 3.0 + i * 7, 2 + i) * 2 + 1.1 * noise(u * 8 + i * 3, 9 + i)) + .012 * noise(u * 40, i);
        return (u, v, x, y) => {
            let color = tint([74, 140, 214], [204, 230, 247], bell((v - .22) * 2.0));
            const cloud = noise(u * 5 + 3, v * 16) + .4 * noise(u * 11, v * 30);
            color = tint(color, [252, 252, 255], clamp(cloud * 2.2 - .35) * .55 * clamp((v - .30) * 3.5));
            const rocks = [[96, 112, 156], [78, 94, 134], [58, 72, 104]];
            for (let i = 0; i < 3; i++) {
                const m = ridge(i, u);
                const inside = edge(m - v, .006);
                let rock = scale(rocks[i], .90 + .20 * noise(u * 14 + i * 9, v * 9));
                const cap = edge(v - (m - .06 - .035 * noise(u * 15, i + 3) * 2), .005);
                rock = tint(rock, [244, 248, 254], cap * (.95 - .30 * i));
                color = tint(color, rock, inside);
            }
            // Houses on the lower hillside: 16-texel lots, walls and gabled roofs in zinc, terracotta and blue.
            const bw = 26, n = floor(x / bw), lx = x - n * bw;
            const ground = (.13 + .03 * noise(u * 6, 5)) * 224;
            const wallH = 18 + hash(n, 91) * 10, roofH = 11 + hash(n, 92) * 6;
            const gable = ground + wallH + roofH * (1 - abs(lx - bw / 2 + .5) / (bw / 2 + 1));
            if (y < ground) color = tint([92, 124, 88], [70, 98, 72], clamp((ground - y) / 30));
            else if (y < gable && hash(n, 95) > .12) {
                const roofs = [[150, 158, 166], [184, 190, 196], [164, 92, 68], [98, 126, 170], [136, 144, 152]];
                const rc = roofs[floor(hash(n, 93) * roofs.length)];
                color = y < ground + wallH ? scale([220, 210, 192], .84 + .22 * hash(n, 94)) : scale(rc, .86 + .2 * frac(lx / 4));
                if (y < ground + 2) color = scale(color, .7);
            }
            return color;
        };
    }
};

const noche = {
    id: 'noche',
    floor: {
        planks: 44, rows: 5.4, grain: 7, wood: [50, 34, 30],
        light: (u, v) => .66 + .20 * bell((u - .43) * 2.2) * bell((v - .44) * 1.67) + .16 * bell((u - .72) * 3) * bell((v - .8) * 3),
        bounce: (u, v) => 30 * bell((v - u * .34 - .10) * 9) + 26 * bell((v - u * .34 - .38) * 8) + 16 * bell((u - .5) * 2.4) * bell((v - .55) * 1.4),
        bounceTint: [.72, .84, 1.1], wear: null
    },
    front: { base: [84, 98, 124], lit: [124, 144, 176], glowAmt: .82, thr: .985, scuffAmt: .35, marks: 0 },
    side: { base: [34, 42, 62], lit: [66, 80, 112], glowAmt: .8, thr: .985, scuffAmt: .3, marks: 0 },
    speck: 5,
    rail: [14, 18, 30], accent: [222, 178, 88],
    stripeA: [36, 50, 82], stripeB: [222, 178, 88],
    frieze: (u, v, front) => {
        const x = (u - .5) * (front ? 6.4 : 9.75), y = v * 6 - 5.28;
        const base = scale([22, 28, 46], .94 + .12 * cos(73 * x) + .12 * y);
        const gold = [226, 184, 96];
        if (front) {
            const r = hypot(x, y + .1), a = atan2(x, y + .1);
            if (abs(r - .26) < .016 || (abs(r - .34) < .02 && cos(a * 24) > .2)) return gold;
            if (abs(y) < .02 && abs(x) > .62 && abs(x) < 2.9) return gold;
            if (abs(y + .12) < .012 && abs(x) > .62 && abs(x) < 2.9) return tint(gold, base, .4);
        }
        return base;
    },
    tin: (u, v, x, y) => {
        const metal = tint([58, 68, 88], [146, 164, 196], .22 + v * .5 + .08 * cos(u * 13));
        const perforation = y % 5 === 1 && x % 5 === 2 ? .55 : 1;
        const rib = frac(u * 8) < .025 ? .7 : 1;
        return scale(metal, (v > .86 || v < .13 ? .40 : 1) * perforation * rib);
    },
    braid: (u, v) => {
        const zig = abs(frac(u * 36) - .5);
        return abs(v - zig - .22) < .085 ? [226, 184, 96] : [24, 30, 52];
    },
    pano: () => {
        const w = 512, h = 224;
        const palms = new Float32Array(w * SS * h * SS);
        [[40, 104, -12], [92, 122, 10], [150, 108, -14], [214, 126, 12], [278, 100, -10], [344, 120, 14],
         [410, 110, -12], [468, 124, 10]].forEach(([cx, ht, lean], i) => palm(palms, w, h, cx, ht, lean, 1));
        const far = skyline(w, 11, 84, 120, 7, 18), near = skyline(w, 23, 74, 108, 9, 24);
        const tower = skyline(w, 37, 96, 150, 14, 22);
        return (u, v, x, y) => {
            let color = tint([6, 9, 26], [36, 46, 88], bell((v - .26) * 2.6) * .9 + .1 * (1 - v));
            color = tint(color, [112, 84, 96], .28 * bell((v - .20) * 5));
            if (hash(x * 7, y * 13) > .9965 && v > .4) color = [232, 236, 250];
            // Dark hills.
            const hill = .30 + .20 * noise(u * 9, 3) + .06 * noise(u * 40, 4);
            color = tint(color, [14, 18, 36], edge(hill - v, .012));
            const hill2 = .20 + .14 * noise(u * 12, 6) + .04 * noise(u * 50, 7);
            color = tint(color, [10, 14, 28], edge(hill2 - v, .012));
            const draw = (S, bodyA, bodyB, litChance, bright, towerOnly) => {
                if (x >= w || y >= S.top[x]) return;
                const id = S.id[x];
                let c = tint(bodyA, bodyB, hash(id, 5));
                const cx = floor(x / 3), cy = floor(y / 4);
                const lit = hash(cx * 3 + id, cy) > 1 - litChance && x % 3 < 2 && y % 4 < 3 && y > 4;
                if (lit) {
                    const k = hash(cx, cy + id);
                    const win = k < .62 ? [255, 214, 130] : k < .86 ? [255, 244, 214] : k < .95 ? [150, 226, 255] : [255, 150, 120];
                    c = scale(win, bright * (.75 + .4 * hash(cy, cx)));
                }
                if (y > S.top[x] - 3) c = scale(c, 1.25);
                color = c;
            };
            draw(far, [26, 32, 58], [36, 42, 74], .16, .55);
            draw(near, [18, 22, 40], [26, 30, 52], .30, .85);
            draw(tower, [14, 18, 34], [22, 26, 46], .42, 1.0);
            // Soft city glow low on the horizon.
            color = tint(color, [255, 180, 110], .10 * bell((v - .06) * 5));
            { const cov = coverage(palms, w, x, y); if (cov > 0) color = tint(color, [4, 6, 12], cov); }
            return color;
        };
    }
};

// ---------- the Show Court (SP-93, spec 2026-12-21-show-court-trails-shadows) ----------
// «SQUASH TITANS» in an original stroke face: condensed, square-cut, slanted like a sports wordmark. Glyphs live on a 3 x 5 grid
// (y up); straight strokes are boxes (square ends, sharp corners), diagonals are capsules. Coverage is antialiased from the distance.
const GLYPHS = {
    S: { w: 3, s: [[[3, 5], [0, 5], [0, 2.5], [3, 2.5], [3, 0], [0, 0]]] },
    Q: { w: 3, s: [[[0, 0], [0, 5], [3, 5], [3, 0], [0, 0]], [[1.8, 1.2], [3.35, -.45]]] },
    U: { w: 3, s: [[[0, 5], [0, 0], [3, 0], [3, 5]]] },
    A: { w: 3, s: [[[0, 0], [0, 5], [3, 5], [3, 0]], [[0, 2.4], [3, 2.4]]] },
    H: { w: 3, s: [[[0, 0], [0, 5]], [[3, 0], [3, 5]], [[0, 2.5], [3, 2.5]]] },
    T: { w: 3, s: [[[-.2, 5], [3.2, 5]], [[1.5, 5], [1.5, 0]]] },
    I: { w: 0, s: [[[0, 0], [0, 5]]] },
    N: { w: 3, s: [[[0, 0], [0, 5], [3, 0], [3, 5]]] },
    ' ': { w: .9, s: [] }
};
const STROKE = .5, GAP = 1.55, SLANT = .17;
function segmentDistance(px, py, ax, ay, bx, by) {
    if (ay === by || ax === bx) {
        // Box with square ends: the stroke keeps its corners.
        const x0 = min(ax, bx) - STROKE, x1 = max(ax, bx) + STROKE, y0 = min(ay, by) - STROKE, y1 = max(ay, by) + STROKE;
        const dx = max(x0 - px, 0, px - x1), dy = max(y0 - py, 0, py - y1);
        const inside = min(px - x0, x1 - px, py - y0, y1 - py);
        return dx > 0 || dy > 0 ? hypot(dx, dy) : -inside;
    }
    const vx = bx - ax, vy = by - ay, t = clamp(((px - ax) * vx + (py - ay) * vy) / (vx * vx + vy * vy));
    return hypot(px - ax - vx * t, py - ay - vy * t) - STROKE;
}
function wordWidth(text) {
    let w = 0;
    for (const c of text) w += GLYPHS[c].w + GAP;
    return w - GAP;
}
// Coverage (0..1) of `text` centred at (cx, cy) with cap height `h`, at point (x, y), all in the same units; aa = one texel in those units.
// The court mesh maps these patches with u running right to left as seen from the court, so the mark is drawn mirrored in the atlas to
// read the right way round on screen. The braid sits on the rear sill and is also seen upside down from the gameplay camera: flipY.
function wordmark(text, x, y, cx, cy, h, aa, flipY = false) {
    const unit = h / 5, total = wordWidth(text);
    let gy = (flipY ? cy - y : y - cy) / unit + 2.5;
    let gx = (cx - x) / unit + total / 2 - SLANT * (gy - 2.5);
    if (gy < -1.5 || gy > 6.5 || gx < -1.5 || gx > total + 1.5) return 0;
    let d = 1e9, at = 0;
    for (const c of text) {
        const g = GLYPHS[c];
        if (gx > at - 1.5 && gx < at + g.w + 1.5)
            for (const line of g.s)
                for (let i = 0; i + 1 < line.length; i++)
                    d = min(d, segmentDistance(gx - at, gy, line[i][0], line[i][1], line[i + 1][0], line[i + 1][1]));
        at += g.w + GAP;
    }
    return clamp(.5 - d * unit / aa);
}
const BRAND = 'SQUASH TITANS';
const markWhite = [244, 246, 251], markRed = [232, 38, 46];

const show = {
    id: 'show',
    // Dark stained, varnished boards. The gantry's lamps reflect as long cold streaks that run to the front wall, and the navy
    // front wall tints the varnish next to it: a glossy floor without a new shader.
    floorShade: (u, v) => {
        const planks = 52, plank = floor(u * planks), row = v * 5.6 + hash(plank, 7), board = floor(row);
        const s = frac(u * planks), r = frac(row);
        const vein = s + .28 * noise(u * 12, v * 16) + .17 * noise(u * 89, v * 8);
        const grain = noise(vein * 16 + plank, v * 15) * 4 + noise(vein * 42, v * 115) * 2;
        const cut = smooth(clamp(min(s, 1 - s) * 18)) * smooth(clamp(min(r, 1 - r) * 120));
        const tone = .9 + .14 * hash(plank, board) + .05 * hash(plank, -1);
        let c = scale([40, 32, 36], tone * (.78 + .22 * cut), grain);
        // Varnish: a soft sheen, brighter mid-court, and the front wall's navy mirrored in the first metres.
        const sheen = .10 * bell((u - .5) * 1.6) * bell((v - .45) * 1.3);
        c = tint(c, [64, 82, 132], sheen + .34 * exp(-v * 7));
        // Lamp reflections: soft pools stretched toward the front wall, broken by the boards and the varnish, never a hard line
        // (a bright straight stripe would read as a court line).
        let streak = 0;
        for (const [x0, v0, k] of [[.24, .34, .8], [.5, .26, 1], [.76, .34, .8]]) {
            const wobble = .012 * noise(v * 9 + x0 * 10, 3);
            streak += k * bell((u - x0 - wobble) * 13) * bell((v - v0) * 2.3);
        }
        streak *= (.62 + .38 * cut) * (.80 + .40 * noise(u * 40, v * 6));
        c = c.map((ch, i) => ch + streak * [64, 74, 98][i]);
        const ao = 1 - .40 * exp(-min(u, 1 - u) * 15) - .30 * exp(-v * 30) - .35 * exp((v - 1) * 45);
        return scale(c, ao);
    },
    front: { base: [22, 38, 79], lit: [36, 57, 110], glowAmt: .9, thr: 2, scuffAmt: 0, marks: 0 },
    side: { base: [15, 26, 56], lit: [26, 42, 84], glowAmt: .75, thr: 2, scuffAmt: 0, marks: 0 },
    speck: 3,
    rail: [8, 12, 26], accent: markRed,
    stripeA: [20, 30, 62], stripeB: [34, 48, 92],
    // The frieze above the out line: the tournament mark between two red bars (front), a quiet navy band with a red rule (sides).
    frieze: (u, v, front) => {
        const x = (u - .5) * (front ? 6.4 : 9.75), y = v * 6 - 5.28;
        let c = scale([11, 20, 46], .96 + .05 * cos(41 * x) + .10 * y);
        if (front) {
            const cover = wordmark(BRAND, x, y, 0, -.02, .40, 6.4 / 496);
            const bar = abs(y + .02) < .075 && abs(x) > 2.42 && abs(x) < 3.02 ? 1 : 0;
            const rule = abs(y + .30) < .012 && abs(x) < 2.25 ? 1 : 0;
            c = tint(c, markRed, max(bar, rule));
            c = tint(c, markWhite, cover);
        } else if (abs(y + .02) < .03) c = tint(c, markRed, .85);
        return c;
    },
    // The tin board: tournament red, the mark twice in white, a thin white rule on top.
    tin: (u, v) => {
        const x = (u - .5) * 6.4, y = (v - .5) * .48;
        let c = tint([170, 14, 26], [214, 32, 42], .3 + .5 * v + .06 * cos(u * 9));
        if (v > .9) c = [236, 238, 244];
        if (v < .08) c = scale(c, .55);
        const aa = 6.4 / 496;
        const cover = max(wordmark(BRAND, x, y, -1.62, -.01, .22, aa), wordmark(BRAND, x, y, 1.62, -.01, .22, aa));
        return tint(c, markWhite, cover);
    },
    braid: (u, v) => {
        const x = (u - .5) * 4.8, y = (v - .5) * .9;
        const c = tint([150, 14, 24], [196, 26, 36], v);
        return tint(c, markWhite, wordmark(BRAND, x, y, 0, 0, .42, 4.8 / 368, true));
    },
    // A dark arena behind the crowd: upper tiers in silhouette with a few phone lights, a red LED ribbon with the mark, a roof truss.
    pano: () => (u, v, x, y) => {
        let c = tint([4, 6, 14], [16, 22, 44], bell((v - .30) * 2.4));
        // Upper tiers: stepped dark bands, sparse warm and cold pin lights.
        if (v < .40) {
            const step = frac(v * 26);
            c = scale([14, 18, 34], .8 + .25 * step);
            const head = bell((step - .55) * 6) * (.5 + .5 * noise(u * 160, floor(v * 26)));
            c = tint(c, [26, 30, 50], head * .7);
            if (hash(x * 3, y * 7) > .9965) c = hash(x, y) > .5 ? [250, 236, 200] : [210, 226, 255];
        }
        // LED ribbon.
        const ribbon = abs(v - .47) < .055;
        if (ribbon) {
            const xm = u * 42, ym = (v - .47) * 18;
            c = tint([120, 10, 22], [186, 24, 34], .5 + .5 * cos((v - .47) * 28));
            const period = 12.6, local = ((xm % period) + period) % period;
            c = tint(c, markWhite, wordmark(BRAND, local, ym, period / 2, 0, .58, 42 / 512 * .9));
        }
        if (abs(v - .47) - .055 < .006 && abs(v - .47) - .055 > -.002) c = [40, 46, 70];
        // Roof truss: two thin girders with diagonal lacing.
        for (const g of [.80, .88]) {
            if (abs(v - g) < .006) c = [30, 36, 58];
        }
        if (v > .80 && v < .88 && abs(frac(u * 30 + (v - .8) * 12.5) - .5) < .05) c = tint(c, [30, 36, 58], .8);
        // A soft spill of the gantry over the ribbon.
        c = c.map((ch, i) => ch + 18 * [.8, .9, 1.1][i] * bell((v - .62) * 4));
        return c;
    }
};

// ---------- build and write ----------
function build(T) {
    pixels = Buffer.alloc(size * (size * 3 + 1));
    patch(0, 0, 512, 1024, T.floorShade ?? floorShade(T.floor));
    patch(512, 0, 512, 416, plasterShade(T, true));
    patch(512, 416, 512, 256, plasterShade(T, false));
    patch(512, 672, 512, 224, T.pano());
    patch(512, 896, 512, 48, T.tin);
    patch(512, 944, 384, 80, T.braid);
    patch(896, 944, 128, 80, () => [255, 255, 255]);
    function word(n) { const result = Buffer.alloc(4); result.writeUInt32BE(n); return result; }
    function chunk(name, data) {
        const contents = Buffer.concat([Buffer.from(name), data]);
        return Buffer.concat([word(data.length), contents, word(crc32(contents))]);
    }
    writeFileSync(new URL(`../../Assets/SquashClash/Runtime/Resources/Visual/Court-${T.id}.png`, import.meta.url), Buffer.concat([
        Buffer.from('89504e470d0a1a0a', 'hex'),
        chunk('IHDR', Buffer.concat([word(size), word(size), Buffer.from([8, 2, 0, 0, 0])])),
        chunk('IDAT', deflateSync(pixels, { level: 9 })), chunk('IEND', Buffer.alloc(0))
    ]));
}
export function buildTheme(id) { for (const T of [barrio, noche, show]) if (T.id === id) build(T); }
if (import.meta.url === new URL(process.argv[1], 'file://').href) {
    const wanted = process.argv.slice(2);
    for (const T of [barrio, noche, show]) if (!wanted.length || wanted.includes(T.id)) build(T);
}

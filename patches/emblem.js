"use strict";
// The header plate's small vector emblem, as chosen in 06 STYLE (STATE.emblem): the Möbius ring ("ring", the default),
// nested triangles ("delta") or a waffle ("waffle", the SWEETPIE pack's). All of them move slowly while music plays.
//
// DELTA: equilateral triangles about one centre, each 0.88 × the size of the one outside it and turned 4° further, ~50
// deep. They flow inwards without end: every one shrinks and turns into the place of the next, a new one fades in at
// the outside and the innermost fade out below a pixel.
const DELTA = { ratio: .88, turn: 4 * Math.PI / 180, speed: .32 };   // speed: steps per second
function drawDelta(gr, t, x, y, w, h, sc, colour, reveal = 1) {
    const X = x + w / 2, Y = y + h / 2 + sc * .2, R0 = sc * 1.95, p = (t * DELTA.speed) % 1, lw = Math.max(1, .8 * SCALE);
    const n = Math.max(3, Math.round(60 * reveal));
    for (let k = -1; k < n; k++) {
        const u = k + p, r = R0 * Math.pow(DELTA.ratio, u);
        if (u < 0) continue;
        if (r < SCALE) break;
        // fade in over the first step, out as the triangles get smaller than a few pixels
        const a = Math.min(1, u) * clamp((r - SCALE) / (7 * SCALE), 0, 1);
        if (a <= .01) continue;
        const th = -Math.PI / 2 + u * DELTA.turn, pts = [];
        for (let i = 0; i < 3; i++) { const q = th + i * TAU / 3; pts.push(X + r * Math.cos(q), Y + r * Math.sin(q)); }
        gr.DrawPolygon(withAlpha(colour, a), lw, pts);
    }
}
// SKYWALKER: the class mark (upward arrow between two swept wings over a V tail), from the user's own vector SVG
// (viewBox 1152 × 864, three straight-line paths). The wings beat outward a little and the mark hovers; filled in the
// plate's own colour, so it follows the light/dark plate like the other emblems.
const SKYWALKER = {
    body: [0.5126,0.1250,0.4236,0.3414,0.4679,0.3252,0.4679,0.7025,0.2960,0.4016,0.4045,0.3507,0.1762,0.3507,0.5126,0.9086,0.8490,0.3507,0.6207,0.3507,0.7292,0.4016,0.5573,0.7025,0.5573,0.3252,0.6016,0.3414],
    wingL: [0.1510,0.1111,0.1241,0.2002,0.3316,0.3223,0.4023,0.3223,0.4158,0.2697],
    wingR: [0.8741,0.1111,0.9010,0.2002,0.6936,0.3223,0.6228,0.3223,0.6094,0.2697],
};
function drawSkywalker(gr, t, x, y, w, h, sc, colour, reveal = 1) {
    const a = clamp(reveal, 0, 1);
    if (a <= .01) return;
    const A = 1152 / 864, iw = Math.min(w, h * A), ih = iw / A;
    const x0 = x + (w - iw) / 2, y0 = y + (h - ih) / 2;
    const col = withAlpha(colour, a), pulse = 1 + .015 * Math.sin(t * 1.7);
    const bob = Math.sin(t * 1.35) * ih * .04, flap = Math.sin(t * 2.2) * iw * .03;
    const draw = (pts, dx, dy) => {
        const out = new Array(pts.length);
        for (let i = 0; i < pts.length; i += 2) {
            out[i] = x0 + iw / 2 + (pts[i] - .5) * iw * pulse + dx;
            out[i + 1] = y0 + ih / 2 + (pts[i + 1] - .5) * ih * pulse + dy;
        }
        gr.FillPolygon(col, 1, out);
    };
    draw(SKYWALKER.wingL, -flap, bob * .35);
    draw(SKYWALKER.wingR, flap, bob * .35);
    draw(SKYWALKER.body, 0, bob);
}
function drawEmblem(gr, t, x, y, w, h, sc, colour, reveal = 1) {
    if (STATE.emblem === "delta") drawDelta(gr, t, x, y, w, h, sc, colour, reveal);
    else if (STATE.emblem === "waffle") drawWaffle(gr, t, x, y, w, h, sc, colour, reveal);
    else if (STATE.emblem === "skywalker") drawSkywalker(gr, t, x, y, w, h, sc, colour, reveal);
    else if (STATE.emblem === "endfield") drawEndfield(gr, t, x, y, w, h, sc, colour, reveal);
    else drawMobius(gr, t, x, y, w, h, sc, colour, reveal);
}



// ENDFIELD: the ENDFIELD wordmark, from the user's 50_复制.svg (the six letters alone; viewBox 690.1 × 609.6 but the
// ink is tight to 635.29 × 103.9 → aspect 6.114; 6 shapes, 115 points after flattening and simplifying). Normalised
// 0..1 per shape, the D counters kept as a second ring in the same array and filled with the winding rule. Drawn in
// the plate's own colour; a slow breath and float keep it alive while the music plays.
const ENDFIELD_ASPECT = 635.29 / 103.9;
const ENDFIELD = [
    [0.178,0.4697,0.178,0.9971,0.133,0.9971,0.133,0.0,0.179,0.0,0.2408,0.5197,0.2416,0.0,0.3221,0.0005,0.3461,0.0254,0.3598,0.0602,0.3699,0.0993,0.3816,0.1627,0.3896,0.2226,0.3956,0.2879,0.4006,0.3768,0.4027,0.4533,0.403,0.5511,0.3988,0.6724,0.3888,0.7897,0.3766,0.8735,0.3588,0.9437,0.3409,0.9817,0.3241,0.9975,0.2407,1.0,0.1788,0.4678,0.2884,0.743,0.3161,0.7418,0.3285,0.7311,0.3424,0.6946,0.3503,0.6472,0.356,0.5653,0.3566,0.4491,0.3511,0.3651,0.3424,0.309,0.3346,0.2805,0.323,0.2605,0.2884,0.2589,0.2884,0.743],
    [0.7296,0.9981,0.7296,0.001,0.7746,0.001,0.7746,0.7411,0.8396,0.7411,0.8396,0.0,0.9189,0.0005,0.9433,0.0267,0.9602,0.0728,0.9729,0.1292,0.9839,0.2008,0.9931,0.2962,0.9978,0.3832,1.0,0.4949,0.999,0.5865,0.9944,0.6927,0.9872,0.7774,0.9776,0.8498,0.9662,0.9076,0.953,0.9513,0.9354,0.9856,0.9185,0.9986,0.7296,1.0,0.8854,0.7449,0.9093,0.7439,0.9259,0.7319,0.9373,0.7042,0.9461,0.6585,0.9528,0.5727,0.9537,0.4664,0.9494,0.3804,0.94,0.3146,0.9294,0.2776,0.9211,0.2631,0.8854,0.2608,0.8854,0.7449],
    [0.0455,0.256,0.0453,0.3811,0.1009,0.3811,0.1009,0.6131,0.0456,0.6131,0.0456,0.7421,0.1236,0.7421,0.1236,0.9981,0.0,0.9981,0.0,0.001,0.122,0.001,0.122,0.256,0.0486,0.256],
    [0.5966,0.9971,0.5966,0.0,0.7187,0.0,0.7187,0.2551,0.6422,0.2551,0.6422,0.3811,0.6973,0.3811,0.6973,0.6131,0.6422,0.6131,0.6422,0.743,0.7201,0.743,0.7201,0.9971,0.5966,0.9971],
    [0.5317,0.256,0.4576,0.256,0.4576,0.4023,0.5146,0.4023,0.5146,0.6603,0.4573,0.6603,0.4573,0.9981,0.4121,0.9981,0.4121,0.001,0.5317,0.001,0.5317,0.256],
    [0.5399,0.001,0.5849,0.001,0.5849,0.9984,0.5399,0.9984],
];

function drawEndfield(gr, t, x, y, w, h, sc, colour, reveal = 1) {
    const a = clamp(reveal, 0, 1);
    if (a <= .01) return;
    const iw = Math.min(w * .92, h * ENDFIELD_ASPECT), ih = iw / ENDFIELD_ASPECT;
    const x0 = x + (w - iw) / 2, y0 = y + (h - ih) / 2;
    const col = withAlpha(colour, a), pulse = 1 + .012 * Math.sin(t * 1.7), bob = Math.sin(t * 1.35) * Math.max(1, ih * .06);
    for (const sh of ENDFIELD) {
        const out = new Array(sh.length);
        for (let i = 0; i < sh.length; i += 2) {
            out[i] = x0 + iw / 2 + (sh[i] - .5) * iw * pulse;
            out[i + 1] = y0 + ih / 2 + (sh[i + 1] - .5) * ih * pulse + bob;
        }
        gr.FillPolygon(col, 1, out);
    }
}

// WAFFLE: a round waffle seen face on — a scalloped rim of 12 bumps, a crust ring inside it and 4 × 4 square pockets
// (the outer ones cut off by the crust, as in the pack's picture of one). Every few seconds while music plays it is
// flipped over about its upright axis, like a waffle turned in the iron: the face narrows to its edge and opens again
// (both faces are the same), its thickness showing as short slats along the side that turns towards the viewer, and
// it settles with a little overshoot. At t = 0 it lies face on (the Archive's shelf ends draw it so, still).
// Shapes in units of the rim's radius, worked out once: the rim, the crust's circle and the pockets.
const WAFFLE = (() => {
    const rim = [], N = 96;
    for (let i = 0; i < N; i++) {
        const a = i / N * TAU, r = 1 - .075 * (1 - Math.abs(Math.cos(6 * a)));   // 12 round bumps with sharp dips between
        rim.push([r * Math.cos(a), r * Math.sin(a)]);
    }
    // each rim point's outward normal, sideways part only (which side of the edge it is on when the waffle turns)
    const nx = rim.map((p, i) => { const a = rim[(i + N - 1) % N], b = rim[(i + 1) % N], tx = b[0] - a[0], ty = b[1] - a[1]; return ty / (Math.hypot(tx, ty) || 1); });
    const crust = .8, P = .43, S = .31, pockets = [];
    for (let i = 0; i < 4; i++) for (let j = 0; j < 4; j++) {
        // a rounded square, its points outside the crust's circle pulled in onto it
        const cx = (i - 1.5) * P, cy = (j - 1.5) * P, h = S / 2, pts = [];
        for (const [qx, qy] of [[1, 1], [-1, 1], [-1, -1], [1, -1]]) for (let k = 0; k <= 3; k++) {
            const a = (Math.atan2(qy, qx) - Math.PI / 4) + k / 3 * Math.PI / 2, rr = .05;
            pts.push([cx + qx * (h - rr) + rr * Math.cos(a), cy + qy * (h - rr) + rr * Math.sin(a)]);
        }
        let out = 0;
        const cut = pts.map(([px, py]) => { const d = Math.hypot(px, py); if (d <= crust - .035) return [px, py]; out++; const f = (crust - .035) / d; return [px * f, py * f]; });
        // the order the pockets fill in as the emblem is revealed: from the middle out
        pockets.push({ pts: cut, d: Math.hypot(cx, cy) + (out ? .01 : 0) });
    }
    pockets.sort((a, b) => a.d - b.d);
    const ring = [];
    for (let i = 0; i < 48; i++) { const a = i / 48 * TAU; ring.push([crust * Math.cos(a), crust * Math.sin(a)]); }
    return { rim, nx, ring, pockets, period: 7.5, flip: 1.4, depth: .17, body: .12, pocket: .5 };
})();
// the turn at t seconds: half a turn every period, eased in and out with a little lift before and overshoot after
// (easeInOutBack)
function waffleTurn(t) {
    const n = Math.floor(t / WAFFLE.period), f = clamp((t - n * WAFFLE.period) / WAFFLE.flip, 0, 1), c = 1.1 * 1.525;
    const e = f < .5 ? Math.pow(2 * f, 2) * ((c + 1) * 2 * f - c) / 2 : (Math.pow(2 * f - 2, 2) * ((c + 1) * (2 * f - 2) + c) + 2) / 2;
    return (n + e) * Math.PI;
}
function drawWaffle(gr, t, x, y, w, h, sc, colour, reveal = 1) {
    const X = x + w / 2, Y = y + h / 2, R = sc * 1.42, phi = waffleTurn(Math.max(0, t || 0)), k = Math.cos(phi), sd = Math.sin(phi);
    const lw = Math.max(1, .9 * SCALE), px = v => X + v * R * k, py = v => Y + v * R, flat = pts => pts.flatMap(([a, b]) => [px(a), py(b)]);
    // the edge: slats from the face's rim back to the other face, on the side turning towards the viewer
    if (Math.abs(sd) > .02) {
        // the other face lies `off` px aside; the slats stand on the half of the rim that faces that way
        const off = -WAFFLE.depth * R * sd, side = Math.sign(off) * Math.sign(k || 1);
        WAFFLE.rim.forEach(([a, b], i) => {
            const f = WAFFLE.nx[i] * side;
            if (i % 2 || f <= .05) return;
            gr.DrawLine(px(a), py(b), px(a) + off, py(b), lw, withAlpha(colour, .35 + .45 * f));
        });
    }
    // the face: a faint body, the rim, the crust's ring and the pockets (fewer while it is revealed)
    const rim = flat(WAFFLE.rim);
    gr.FillPolygon(withAlpha(colour, WAFFLE.body), 0, rim);
    gr.DrawPolygon(colour, lw, rim);
    if (Math.abs(k) > .08) {
        gr.DrawPolygon(withAlpha(colour, .55), Math.max(1, .7 * SCALE), flat(WAFFLE.ring));
        const n = Math.round(16 * clamp(reveal, 0, 1));
        for (let i = 0; i < n; i++) gr.FillPolygon(withAlpha(colour, WAFFLE.pocket), 0, flat(WAFFLE.pockets[i].pts));
    }
}

// RING: the Möbius ring's centreline (art/mobius.py, two circles of radius 1 with
// centres at ±1.42 joined by tangent diagonals) carries a twisting ribbon drawn as ~110 short slats, shaded by how
// much each slat faces the viewer. Monochrome on the inverse plate; it turns slowly while music plays.

// centreline sampled by arc length: u = 0 on the back `/` branch heading up-right, u = π on the front `\` branch
const INF = (() => {
    const R = 1, Cx = 1.42, th = Math.asin(R / Cx), t = Math.sqrt(Cx * Cx - R * R), ct = Math.cos(th), st = Math.sin(th), sw = Math.PI + 2 * th;
    const pc = [["L", 0, 0, t * ct, t * st], ["A", Cx, 0, Math.PI / 2 + th, -sw], ["L", t * ct, -t * st, 0, 0],
                ["L", 0, 0, -t * ct, t * st], ["A", -Cx, 0, Math.PI / 2 - th, sw], ["L", -t * ct, -t * st, 0, 0]];
    const len = pc.map(p => p[0] === "L" ? t : R * Math.abs(p[4])), L = len.reduce((a, b) => a + b), N = 1440, out = [];
    for (let i = 0; i < N; i++) {
        let s = i / N * L, k = 0;
        while (s > len[k] && k < 5) s -= len[k++];
        const p = pc[k], f = s / len[k];
        out.push(p[0] === "L" ? [p[1] + (p[3] - p[1]) * f, -(p[2] + (p[4] - p[2]) * f)]
                              : [p[1] + R * Math.cos(p[3] + p[4] * f), -(p[2] + R * Math.sin(p[3] + p[4] * f))]);
    }
    return out;
})();

// draws the emblem centred in (x, y, w, h); t = seconds of animation time, sc = px per unit, reveal 0..1
function drawMobius(gr, t, x, y, w, h, sc, colour, reveal = 1) {
    const N = Math.max(4, Math.floor(110 * reveal)), cy_ = Math.cos(.5 * Math.sin(t * .2)), sy_ = Math.sin(.5 * Math.sin(t * .2));
    const cp = Math.cos(.32), spn = Math.sin(.32), segs = [], X = x + w / 2, Y = y + h / 2;
    const rot = (a, b, c) => { const x1 = a * cy_ + c * sy_, z1 = -a * sy_ + c * cy_; return [x1, b * cp - z1 * spn, b * spn + z1 * cp]; };
    const at = u => { const n = INF.length, q = INF[Math.floor(((u / TAU) % 1 + 1) % 1 * n) % n]; return [q[0] * .67, -q[1] * .67, -Math.cos(u) * .55]; };
    for (let i = 0; i < N; i++) {
        const u = i / 110 * TAU, [px, py, pz] = at(u), p1 = at(u + .02), p0 = at(u - .02);
        let tx = p1[0] - p0[0], ty = p1[1] - p0[1], tz = p1[2] - p0[2];
        const tl = Math.hypot(tx, ty, tz); tx /= tl; ty /= tl; tz /= tl;
        let bx = ty, by = -tx;
        const bl = Math.hypot(bx, by) || 1; bx /= bl; by /= bl;
        const nx = by * tz, ny = -bx * tz, nz = bx * ty - by * tx;
        const th = u * 1.5 + t * .32, c = Math.cos(th), s = Math.sin(th), dx = bx * c + nx * s, dy = by * c + ny * s, dz = nz * s, rw = .34;
        const A = rot(px + dx * rw, py + dy * rw, pz + dz * rw), B = rot(px - dx * rw, py - dy * rw, pz - dz * rw);
        const sn = rot(ty * dz - tz * dy, tz * dx - tx * dz, tx * dy - ty * dx);
        segs.push({ ax: X + A[0] * sc, ay: Y - A[1] * sc, bx: X + B[0] * sc, by: Y - B[1] * sc, z: (A[2] + B[2]) / 2, f: Math.abs(sn[2]) });
    }
    segs.sort((a, b) => b.z - a.z);
    const lw = Math.max(1, 0.9 * SCALE);
    for (const sg of segs) gr.DrawLine(sg.ax, sg.ay, sg.bx, sg.by, lw, withAlpha(colour, .3 + .7 * Math.pow(sg.f, .7)));
}

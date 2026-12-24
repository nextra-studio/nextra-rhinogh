# Line, polyline, segments, members and buckling length
keywords: segment segments Segs member element line polyline curve buckling length L_cr ky kz kltb auto reference BucklingRef whole polyline drawn piece split design member span release

**The rule: one polyline = one member.** Its straight pieces are only finite elements. With the reference "whole polyline" the buckling lengths
(ky, kz, kltb), the largest N and M, the moment shape (C_m, C_1), a free end and the deflection belong to the whole polyline; releases act at its
two ends only. Every piece its own member = explode it into lines. So draw one polyline **from support to support (or strut to strut)**, set the
three references to 1 and leave k = 1 when both ends are held in that direction.

Four words, four different things:

| Word | What it is | Set by |
|---|---|---|
| **drawn piece** | one straight piece of what you drew: a line = 1 piece; a polyline = one piece per straight part; a curve = cut into `Segs` straight pieces | your geometry |
| **element** (finite element) | what the solver uses: every drawn piece is cut into **`Segs`** elements (default 4 in the API build, 1 on the component) | `Segs` |
| **design member** | what EC3 / EC5 / EC2 check as one bar: the chain of straight-in-line elements (within 1°) with the same section and material, from one joint / support to the next | found automatically after the analysis |
| **buckling length** L_cr = k × L | the length used for flexural buckling (ky, kz) and lateral-torsional buckling (kltb) | `ky`, `kz`, `kltb`, the reference length, or `Auto` |

```
 drawn:       o=====================o=====================o      a polyline with 2 straight pieces (in line)
 Segs = 4:    o--+--+--+--o--+--+--+--o                            8 elements (Segs never changes L)
 design:      |<-------------- one design member ------------->|  in line, same section, nothing joins in the middle
 L (ref 0):   |<----- L1 ---->|<----- L2 ---->|                    each drawn piece (default)
 L (ref 1):   |<---------- whole polyline --------->|               pieces joined while it turns ≤ 45°
```

## Segs
- Only makes the analysis finer (more points for forces and deflection). It **never changes** L_cr.
- 4-8 per piece is enough for a beam; a curve needs more (it becomes straight pieces).
- Assembly also splits elements where a support or a point load sits on them, and at crossing nodes.

## Buckling length when Auto is off (default)
- L_cr,y = ky × L, L_cr,z = kz × L, L_cr,LT = kltb × L. k = 1 by default (pinned at both ends).
- **L = the drawn piece** (a line: the line; a polyline: each straight part; a curve: the whole curve).
- A polyline can use the **whole polyline** instead: Element 1D settings `$BucklingRefY` / `$BucklingRefZ` /
  `$BucklingRefLtb` = 1 (0 = drawn piece, the default). "Whole" = the pieces joined while it turns by ≤ 45°.
- **A buckling length of your own**: set the reference drop-down to 2 (`$BucklingRefY=2` etc., menu "ky = buckling length"): then the `ky` / `kz` / `kltb` value IS the length in the length unit (e.g. ky = 3.5 → L_cr,y
  = 3.5 m), whatever was drawn. API build: `lcr_y`, `lcr_z`, `lcr_lt` on a member.
  gh_edit (tested): `g7 (kz=2) {$BucklingRefZ=2}` → L_cr,z = 2 m (the EC3 log shows `L_cr,z = 2000`).
  Keys: `$BucklingRefY`, `$BucklingRefZ`, `$BucklingRefLtb` = 0 drawn piece, 1 whole polyline, 2 the value is L_cr.
- So: one column drawn as one line from base to roof = L is the full height. Floors that brace it at each storey:
  draw one line per storey (or a polyline with ref 0), or set k < 1 (two storeys, braced at mid: k = 0.5).
- Brace at mid height out of plane only (column in the x-z plane, default axes): one line base to top with `kz: 0.5` (ky stays 1);
  `kltb: 0.5` only if the brace also holds the flange or the twist. Do not split the column into two lines as well: k then halves
  the half.
- "About y / about z": ky goes with bowing along z (strong axis of an I), kz with bowing along y (weak axis) -
  `references/start/axes.md`.

## Auto = true
- The plug-in walks along in-line elements (within 10°) from the element until it meets a **support**, a **pin**
  (released Ry / Rz) or a **kink**, adds their lengths = L, and picks k from the two ends: both fixed 0.5,
  fixed + pinned 0.7, pinned + pinned 1.0, one end free 2.0 (cantilever). One L, but k per axis: a support is
  fixed about y or z only when the rotation about that member axis is held (torsion, springs and released ends do not count).
- Beams that frame in sideways do **not** stop the walk: a two-storey column with floor beams gets L = both
  storeys. Use Auto for simple members; give ky / kz by hand when floors or bracing hold the member.
- With Auto on, the reference settings are ignored.

## Whole polyline in the checks (since 1.5.0)
- EC3 log: `Whole polyline: 24 elements, 13896 mm`. Up to 1.4.0 the moments and the deflection came from each piece of a bent polyline: wrong both ways.
- A curved polyline left on "segment length" gives the warning "drawn in pieces ... shorter than the member": set the reference to 1.
- A support or beam that joins at a vertex does not shorten "whole polyline": end the polyline there when it holds the member.
- A strut holds only when it cannot move along (bracing). Check with Buckling Analysis: factor of the combination at least 10 (EN 1993-1-1, 5.2.1).

## Releases on a polyline
`R_A` / `R_B` act at the two ends of the whole line or polyline only (not at its inner corners). A truss / tension /
compression member is pinned at every element end.

## Deflection span
The SLS deflection is measured per span. Element 1D Options **deflection span**: *auto* (default: between supports and
columns, over the kinks up to 45° of one polyline; beams framing in do not cut it), *piece* (each drawn line / polyline piece), *polyline* (the whole
polyline, split where it turns > 45°). The limit uses the straight distance of the ends. gh_edit `{$DeflectionRef=2}`; API member `"deflection_span": "polyline"`.

## In the API build
`members[].lines` = drawn pieces (each `[start, end]` is one line), `segments` = Segs. Members with the same `id`
share section, material and Segs; the design member is still found from the geometry (in line, same section).

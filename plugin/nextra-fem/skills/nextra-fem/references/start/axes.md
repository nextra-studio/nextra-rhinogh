# Axes: global and local, "about" and "along"
keywords: local axis global axis coordinate system moment about y z buckling ky kz strong weak axis My Mz Vy Vz direction rotation orientation Rot sign sagging release support Tx Rx

## Two coordinate systems
- **Global X Y Z** = the Rhino document. Z is up. Used by: geometry, **load vectors** (default `Dir=0` global),
  **support DOFs** (Tx Ty Tz = no movement along global X Y Z, Rx Ry Rz = no rotation about them), reactions,
  displacements. Gravity = negative Z (`[0,0,-6]` = 6 kN/m down).
- **Local x y z** = one per element. Used by: **section forces** (N, Vy, Vz, Mt, My, Mz), **releases** (R_A / R_B),
  buckling factors **ky kz**, the section's h (along z) and b (along y), loads with `Dir=1` (local).

## Local axes of a beam (Element 1D)
```
             z (up for a horizontal beam)
             ^
             |      section: h along z, b along y
             |     ┌───┐  ← top flange
             |     │   │
   start o---+-----│---│--------> x   (from the start of the line to its end)
            /      └───┘  ← bottom flange
           v
           y   (horizontal, to the left when you look along x from above)
```
- x: from the line's start to its end (draw the line the other way = x flips).
- Horizontal or sloping member: y is horizontal, z points "up" (z has a positive global Z part).
  A beam along +X has y = +Y, z = +Z.
- Vertical member (column): y = global +Y, z = global −X when the line goes up (start at the bottom).
- `Rot` (degrees) turns y and z about x (e.g. Rot = 90: an I-beam lying on its side, h along global Y).
- **Orientation** (Element 1D Options, as Nextra Design): *auto* (z up, default; Rot and LZ hidden and ignored) |
  *roll* (shows the Rot input: degrees about x) | *local z towards a vector* (shows the LZ input: the vector; empty =
  auto). Rot / LZ is the last menu row. z is that direction made square to the member (the section height h lies along it).
  Only the chosen mode's input counts. Files from before the menu that use Rot / LZ open in roll / vector mode. gh_edit:
  `{$Orientation=2}` with `LZ={0,1,0}` (towards global Y); API build member `"z_axis": [0,1,0]`. A member running
  along that direction keeps the automatic axes (a remark says so). Modify 1D Element `OrientZ` does the same downstream.

## "About" an axis is not "along" it
A moment or a buckling mode is named after the axis the section **rotates about**. The member then **moves along the
other** section axis.

| Name | Rotates about | Member bends / moves along | For an I-section (h along z) |
|---|---|---|---|
| **My** (moment about y) | local y | in the x–z plane: deflection along **z** | strong-axis bending (the normal case for a floor beam) |
| **Mz** (moment about z) | local z | in the x–y plane: deflection along **y** | weak-axis bending (sideways) |
| **Vz** (shear along z) | – | acts along z; goes with My (dMy/dx ~ Vz) | the web carries it |
| **Vy** (shear along y) | – | acts along y; goes with Mz | the flanges carry it |
| **N** | – | along x; tension positive | |
| **Mt** (torsion) | about x | twist | |

```
 bending about y (My): the beam sags      bending about z (Mz): the beam swings sideways
   (seen from the side, x–z plane)          (seen from above, x–y plane)
   o-------------------o                    o-------------------o
    \_______________ _/   moves along z       \_______________ _/   moves along y
```

## Buckling about y and about z
- **Buckling about y-y** (factor **ky**, L_cr,y = ky·L, EC3 χ_y, uses I_y): the member **bows out along z**.
  For an I-section that is the **strong** axis (needs a longer length to buckle).
- **Buckling about z-z** (factor **kz**, L_cr,z = kz·L, χ_z, uses I_z): the member **bows out along y** — the **weak**
  axis of an I-section, usually governing for columns. Bracing that stops movement **along y** shortens L_cr,z.
- **kltb**: lateral-torsional buckling length factor (the compression flange moves along y and the section twists).
- So: "about" names the axis of the curvature, the bow goes the other way. A column braced sideways (along y) at
  mid-height: kz = 0.5, ky stays 1.

## Signs
- Sagging of a horizontal beam (default axes) gives **negative My**; hogging over a support positive My.
- N > 0 tension, N < 0 compression.
- Results in the API (`results {what:"forces"}`) give max |value| per member, so no sign there; with `at: [x, …]` they have their sign.

## Shells (Element 2D)
- Local z = the face normal (from the mesh face order), local x from the default orientation turned by `Rot` (degrees,
  about z); y = z × x. Shell forces (n1 n2 m1 m2 vx vy) and the Shell View layer (−1 bottom, +1 top) use them.
- Area loads (`Shell Load F`) are global by default: `[0,0,-5]` = 5 kN/m² down, whatever the normal.

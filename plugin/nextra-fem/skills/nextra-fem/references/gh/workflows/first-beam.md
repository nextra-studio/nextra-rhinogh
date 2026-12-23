# First beam in Grasshopper (tested)
keywords: first beam simply supported gh_edit shorthand IPE 200 line load workflow example

Simply supported IPE 200 S355, 6 m, 6 kN/m (dead). Expected: Linear `MaxD` 0.0264 m, max My 27 kNm.
```
a = Construct Point
b = Construct Point (X=6)
ln = Line @Curve (A=a, B=b) {hide}
e = Element 1D @Nextra.fem (Line/Pline=ln, ID="B", Mat="S355", Sec="IPE 200", Segs=8)
s1 = Support @Nextra.fem (P=a, Tx=true, Ty=true, Tz=true, Rx=true, Ry=false, Rz=false)
s2 = Support @Nextra.fem (P=b, Tx=false, Ty=true, Tz=true, Rx=false, Ry=false, Rz=false)
lc = Load Case @Nextra.fem (N="G", Cat="Dead")
q = Unit Z (F=-6)
ld = Beam Load @Nextra.fem (Case=lc, L/P/E=e, F=q)
asm = Assemble Model @Nextra.fem (Elem=e, Supp=s1+s2, Load=ld)
lin = Linear @Nextra.fem (Model=asm.Model)
mv = Model View @Nextra.fem (SModel=lin.SModel)
bv = Beam View @Nextra.fem (Model=mv.Model)
```
Check: `query {scope:"gh", filter:"<lin handle>", level:"data"}` → MaxD 0.0264.
The first support also fixes Rx (else the beam can spin about its own axis); the second is a roller along x.
Section forces along the beam: `bf = Beam Forces @Nextra.fem (Model=lin.SModel)` → My per element.

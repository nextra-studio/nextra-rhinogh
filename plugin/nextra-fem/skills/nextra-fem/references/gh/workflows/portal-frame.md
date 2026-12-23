# Portal frame with wind and EC3 (tested)
keywords: portal frame columns rafter wind load case category auto load combinations EC3 steel design design view gh_edit workflow

6 m × 4 m, HEA 200 columns, IPE 200 rafter, S355, fixed bases. G 3 kN/m on the rafter, W 2 kN/m on the columns.
Expected: Linear `MaxD` 0.00955 m; EC3 `MaxUtil` max 0.468 (rafter), Design View "max 47% | 0 > 100%".
```
p0 = Construct Point
p1 = Construct Point (X=6)
p2 = Construct Point (X=6, Z=4)
p3 = Construct Point (Z=4)
cl = Line @Curve (A=p0+p1, B=p3+p2) {hide}
rf = Line @Curve (A=p3, B=p2) {hide}
col = Element 1D @Nextra.fem (Line/Pline=cl, ID="C", Mat="S355", Sec="HEA 200", Segs=4)
raf = Element 1D @Nextra.fem (Line/Pline=rf, ID="R", Mat="S355", Sec="IPE 200", Segs=8)
sup = Support @Nextra.fem (P=p0+p1, Tx=true, Ty=true, Tz=true, Rx=true, Ry=true, Rz=true)
cg = Load Case @Nextra.fem (N="G", Cat="Dead")
cw = Load Case @Nextra.fem (N="W", Cat="Wind")
qg = Unit Z (F=-3)
qw = Unit X (F=2)
lg = Beam Load @Nextra.fem (Case=cg, L/P/E=raf, F=qg)
lw = Beam Load @Nextra.fem (Case=cw, L/P/E=col, F=qw)
cmb = Auto Load Combinations @Nextra.fem (Loads=lg+lw)
asm = Assemble Model @Nextra.fem (Elem=col+raf, Supp=sup, Load=lg+lw, Combo=cmb.Combos)
lin = Linear @Nextra.fem (Model=asm.Model)
mv = Model View @Nextra.fem (SModel=lin.SModel)
bv = Beam View @Nextra.fem (Model=mv.Model) {hide}
ec3 = EC3 Steel Design @Nextra.fem (SModel=bv.Model)
dv = Design View @Nextra.fem (Model=ec3.MModel)
```
Notes: the wind case has `Cat="Wind"` so the combinations use ψ for wind (no category = a warning and default ψ).
`MaxUtil` has one value per element (16 here: 2 × 4 column + 8 rafter elements); its max is the governing check;
`Logs` lists every check. Buckling lengths: Element 1D `ky`, `kz` (see `start/axes.md`).

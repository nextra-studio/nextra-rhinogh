# Concrete slab (shell) (tested)
keywords: slab shell plate concrete mesh Element 2D Shell Load area load pinned edges Shell View gh_edit workflow

6 × 4 m, 200 mm C30/37, pinned on all edges, 5 kN/m². Expected: Linear `MaxD` 0.00044 m.
```
rc = Rectangle @Curve (X=6, Y=4) {hide}
mp = Mesh Plane (B=rc.R, W=12, H=8) {hide}
dl = Divide Length (C=rc.R, L=0.5) {hide}
sh = Element 2D @Nextra.fem (M=mp.M, ID="S1", Mat="C30/37", Sec=0.2)
sup = Support @Nextra.fem (P=dl.P, Tx=true, Ty=true, Tz=true, Rx=false, Ry=false, Rz=false)
cg = Load Case @Nextra.fem (N="G", Cat="Dead")
q = Unit Z (F=-5)
ld = Shell Load @Nextra.fem (Case=cg, M=mp.M, F=q)
asm = Assemble Model @Nextra.fem (Elem=sh, Supp=sup, Load=ld)
lin = Linear @Nextra.fem (Model=asm.Model)
mv = Model View @Nextra.fem (SModel=lin.SModel)
sv = Shell View @Nextra.fem (Model=mv.Model)
```
Notes: support points must sit on mesh nodes - the edge division (0.5 m) matches the mesh (6/12, 4/8).
`Sec=0.2` is the thickness in the length unit (m). Shell forces: `Shell Forces @Nextra.fem (Model=lin.SModel)`.
EC2 slab design: `EC2 Concrete Design (SModel=sv.Model)` → Design View.
Own bars: `rb = Reinforcement @Nextra.fem (Bot="H12@150")`, then `Rebar=rb.Rebar` on the design (see `gh/design.md`).

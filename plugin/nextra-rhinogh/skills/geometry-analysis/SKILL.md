---
name: geometry-analysis
description: Use to read, measure or classify existing geometry (positions, sizes, members, walls, slabs) in Rhino or Grasshopper before answering or editing.
---
# Geometry analysis

Numbers from `query` are exact; a picture is not. Never compute coordinates from an image.
Tool basics are in the main `nextra-rhinogh` skill.

## Go cheap to expensive
1. `query` (level `summary`): units, layers by type, extents.
2. `query {filter:'layer:X'}` (`list`): one line per object with oriented box `LxWxH`, shape class and centre.
3. `query {filter:'r12', level:'detail'}`: faces by normal, areas, topology.
4. `level:'verts'` only when coordinates are really needed.

## Filters (all must match)
`r3 r4`, `layer:X`, `type:curve`, `name:C*`, `sel`, `hidden`, `cells:C3:E5`, `bbox:x0,y0,z0,x1,y1,z1` (touches), `inside:...` (fully inside).
Names and layers match exactly unless the pattern has `*` or `?`. `layer:FE` includes its sub-layers.

## Reading members from the oriented box
- linear vertical: column; linear horizontal: beam
- planar with a vertical normal: slab; planar with a horizontal normal: wall
- the centre line is the long axis of the box

## Looking
Use `view` for shape, style and what is visible. A crowded image returns per-cell counts: zoom with `view {focus:'C3:E5'}`. Tags ending in `*` are behind other geometry.

## Example
`r72 polysurface solid [Slabs] "S_L1" 18600x12600x250 planar n+z @(9000,6000,13875)`
is a 250 thick slab of 18600 by 12600, centred at height 13875, in the model's units.

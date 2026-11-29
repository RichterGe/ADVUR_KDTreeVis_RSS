# 3D k-d Tree Visualization & Ray Casting

## Implementation approach

We built the project in Godot 4.7 with C#.
The code is split in two parts: `Scripts/KDTree/` contains the algorithms (tree, builder, ray caster) and doesn't use any Godot nodes.
`Scripts/Scene/` contains everything Godot-related (mesh extraction, wireframe, camera, ray casting input, HUD).

## k-d tree construction

The tree is built recursively.
Each node is split along the longest side of its own bounding box,
at the median of the triangle centroids on that axis.
We sort the centroids to find the median, which means the tree is only built once and sorting is simpler compared to Quicksort. Triangles are only stored in leaves, as indices into one shared array, so nothing is copied. Triangles that lie on the split plane are put into both children, otherwise a ray could miss them. A node becomes a leaf when the max depth of 16 is reached, when it has at most 4 triangles, or when a split doesn't help (one child would get all triangles, or the median lies outside the cell).

## Performance and traversal

The ray is first tested against the root box. Then the near child is visited first, and the far child only if the ray actually crosses the split plane in the current interval. Empty cells and cells the ray misses are skipped. Because a triangle can be in several cells, we only stop early if the hit lies inside the current cell's interval.

For our test scene (box, sphere, torus, cylinder) we got:

| Triangles | Nodes | Leaves | Max depth | avg triangles per leaf |
|---|---|---|---|-----------------------|
| 652 | 675 | 338 | 14 | 9.22              |

Triangles that cross the split plane get duplicated, and at some point splitting no longer helps, so the node stays a leaf.
A surface area heuristic would probably do better here.
The wireframe of all leaves is drawn as one mesh, so it is a single draw call.
In debug builds every ray cast is compared with a brute-force check, and we found no differences.

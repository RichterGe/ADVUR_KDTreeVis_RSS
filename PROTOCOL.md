# Implementation Protocol — 3D k-d Tree Visualization & Ray Casting

## 1. Implementation Approach

The project is built with **Godot 4.7 (Forward+, C# / .NET 8)** and separates core spatial algorithms from Godot scene and rendering logic:

* **`Scripts/KDTree/` (pure algorithm & data layer):** Contains `Triangle`, `KdTreeNode`, `KdTreeBuilder`, `KdTreeRayCaster`, `KdTreeStats`, `Ray`, and `RayHit`. None of these types inherit from `Node` or touch the scene tree; they operate exclusively on world-space geometry (`Vector3`, `Aabb`).
* **`Scripts/Scene/` (Godot presentation & interaction layer):**
  * `Main` orchestrates startup by invoking geometry extraction, tree construction, and passing the built tree to the scene components.
  * `MeshExtractor` recursively walks `SceneGeometryRoot`, transforms visible `MeshInstance3D` faces into world-space `Triangle` structs, filters out degenerate (zero-area) triangles, and computes a slightly padded enclosing scene `Aabb` (`+0.001` units) to prevent boundary precision misses.
  * `KdTreeVisualizer` renders all leaf cell boundaries as a single batched `ArrayMesh` wireframe (`TopLevel = true`), toggled with `Enter`.
  * `RayCastController` fires a ray from the active camera along its forward direction (`-Basis.Z`) on left click, runs `KdTreeRayCaster.Cast`, and updates two reusable `ImmediateMesh` overlays (the ray line and the highlighted hit triangle, slightly offset along its face normal to prevent z-fighting).
  * `FlyCamera` provides free 3D movement (WASD/QE, sprint, scroll-wheel speed, mouse look) and consumes mouse-recapture clicks in `_Input` so recapturing the cursor does not trigger a ray cast.
  * `HudOverlay` displays the controls hint and the latest ray cast result.

---

## 2. k-d Tree Construction Choices

Tree construction is implemented recursively in `KdTreeBuilder.Build`:

* **Split axis (longest extent):** Each inner node splits along the longest axis of its *own* bounding box (`bounds.GetLongestAxisIndex()`). This keeps cells well-proportioned and avoids thin, elongated boxes.
* **Split position (centroid median):** The split plane is placed at the median of the current node's triangle centroids along the chosen axis. Centroid values are sorted with `Array.Sort` ($O(n \log n)$) rather than Quickselect ($O(n)$): since the tree is built once at startup, sorting is simpler, easier to verify, and fast enough for interactive scene sizes.
* **Leaf-only storage & index references:** Triangles are stored once in a flat `Triangle[]` array. Inner nodes store only `SplitAxis`, `SplitPosition`, `Bounds`, and `Left`/`Right` child references; only leaves store `int[]` indices into the triangle array.
* **Handling straddling triangles:** A triangle is placed into the left child if `triangle.Bounds.Position[axis] <= splitPosition` and into the right child if `triangle.Bounds.End[axis] >= splitPosition`. Triangles crossing a split plane are therefore referenced by *both* children, guaranteeing that ray traversal cannot miss them.
* **Stopping criteria:** Recursion terminates and creates a leaf when any of the following holds:
  1. `depth >= MaxDepth` (default `16`),
  2. `indices.Length <= MinTrianglesPerLeaf` (default `4`),
  3. the computed median falls outside the current cell's bounds (possible when large straddling triangles pull the median outside), or
  4. the split makes no progress (either child would contain all triangles of the parent).

---

## 3. Performance & Traversal Observations

### Observed Tree Statistics (`test_scene.tscn`)
With the default scene (4 meshes: Box, Sphere, Torus, Cylinder; `MaxDepth = 16`, `MinTrianglesPerLeaf = 4`):

| Metric | Value |
| :--- | :--- |
| Extracted triangles | 652 |
| Scene AABB size | `(6.57, 2.00, 6.49)` |
| Total nodes | 675 |
| Leaf nodes | 338 |
| Max depth reached | 14 |
| Triangles per leaf (avg / max) | 9.22 / 28 |

Even with `MinTrianglesPerLeaf = 4`, the average leaf holds `9.22` triangles (max `28`). This is an expected consequence of centroid-median splits combined with duplicating references for triangles that straddle split planes—once remaining triangles span the median plane, further splits make no progress and terminate early. A Surface Area Heuristic (SAH) splitter would reduce leaf overlap and triangle duplication on denser meshes at the cost of a more complex build step.

### Ray Traversal & Runtime Performance
* **Custom intersection math:** `KdTreeRayCaster` uses the slab method for the initial ray–root AABB test and two-sided Möller–Trumbore for ray–triangle tests, without relying on Godot's physics engine.
* **Front-to-back pruning & early exit:** Inner nodes determine `near` and `far` children from the ray origin and direction, traversing `near` first and only visiting `far` if the ray crosses the split plane inside `[tMin, tMax]` and no valid hit was already found. Because triangles can span multiple leaves, early exit is only taken when `BestT <= tMax + IntervalEpsilon`, ensuring a hit found in a later cell through a straddling triangle does not prematurely terminate traversal.
* **Edge cases & allocations:** Parallel rays (`|direction| < 1e-8`), split planes behind the ray origin (`tSplit < 0`, stay in `near`), and crossings before cell entry (`0 <= tSplit < tMin`, visit `far` only) are handled explicitly. Traversal state is held in a stack-allocated `TraversalState` struct to avoid heap allocations per cast.
* **Rendering overhead:** All 338 leaf bounding boxes are combined into a single `ArrayMesh` (one draw call instead of one `MeshInstance3D` per node), and dynamic ray/highlight visuals reuse two `ImmediateMesh` instances.
* **Validation:** In debug builds, every ray cast is automatically compared against `KdTreeRayCaster.CastBruteForce` for both hits and misses. Additional verification across 1,000 random and axis-parallel rays confirmed 0 mismatches in hit detection or hit distance.

using System;
using Godot;

namespace KDTreeVis.KdTree;

public sealed class KdTreeNode
{
    private readonly int[] _triangleIndices;

    public Aabb Bounds { get; }

    public int SplitAxis { get; }

    public float SplitPosition { get; }

    public KdTreeNode Left { get; }

    public KdTreeNode Right { get; }

    public ReadOnlySpan<int> TriangleIndices => _triangleIndices;

    public bool IsLeaf => Left == null;

    private KdTreeNode(Aabb bounds, int splitAxis, float splitPosition,
        KdTreeNode left, KdTreeNode right, int[] triangleIndices)
    {
        Bounds = bounds;
        SplitAxis = splitAxis;
        SplitPosition = splitPosition;
        Left = left;
        Right = right;
        _triangleIndices = triangleIndices;
    }

    public static KdTreeNode CreateLeaf(Aabb bounds, int[] triangleIndices) =>
        new(bounds, 0, 0f, null, null, triangleIndices);

    public static KdTreeNode CreateInner(Aabb bounds, int splitAxis, float splitPosition,
        KdTreeNode left, KdTreeNode right) =>
        new(bounds, splitAxis, splitPosition, left, right, Array.Empty<int>());
}

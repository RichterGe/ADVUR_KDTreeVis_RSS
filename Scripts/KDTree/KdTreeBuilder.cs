using System;
using Godot;

namespace KDTreeVis.KdTree;
public static class KdTreeBuilder
{
    // Builds the tree. Triangles crossing a split plane are referenced by both children
    public static KdTreeNode Build(Triangle[] triangles, Aabb sceneBounds, int maxDepth, int minTrianglesPerLeaf)
    {
        var allIndices = new int[triangles.Length];
        for (int i = 0; i < allIndices.Length; i++)
            allIndices[i] = i;

        var sortBuffer = new float[triangles.Length]; //is reused by all calls to keep the GC down
        return BuildNode(allIndices, sceneBounds, 0);

        KdTreeNode BuildNode(int[] indices, Aabb bounds, int depth)
        {
            if (depth >= maxDepth || indices.Length <= minTrianglesPerLeaf)
                return KdTreeNode.CreateLeaf(bounds, indices);

            int axis = (int)bounds.GetLongestAxisIndex();
            float splitPosition = MedianCentroid(triangles, indices, axis, sortBuffer);

            // Triangles spanning an earlier split plane can pull the median outside this cell, so we just make it a leaf
            // could also fallback to different axis or algorithm
            if (splitPosition <= bounds.Position[axis] || splitPosition >= bounds.End[axis])
                return KdTreeNode.CreateLeaf(bounds, indices);

            // counting left/right sizes, should be fast because buffer is hot and avoids list resizes.
            // Alternatively we could just make both arrays full size but because of C# stuff that would probably be just as slow
            int leftCount = 0;
            int rightCount = 0;
            foreach (int index in indices)
            {
                Aabb triangleBounds = triangles[index].Bounds;
                if (triangleBounds.Position[axis] <= splitPosition)
                    leftCount++;
                // no else, triangle can be in both children
                if (triangleBounds.End[axis] >= splitPosition)
                    rightCount++;
            }

            //if all tris are in a left/right child the split is effectively pointless -> just make a leaf
            if (leftCount == indices.Length || rightCount == indices.Length)
                return KdTreeNode.CreateLeaf(bounds, indices);

            var leftIndices = new int[leftCount];
            var rightIndices = new int[rightCount];
            int leftWrite = 0;
            int rightWrite = 0;
            foreach (int index in indices)
            {
                Aabb triangleBounds = triangles[index].Bounds;
                if (triangleBounds.Position[axis] <= splitPosition)
                    leftIndices[leftWrite++] = index;
                if (triangleBounds.End[axis] >= splitPosition)
                    rightIndices[rightWrite++] = index;
            }

            SplitBounds(bounds, axis, splitPosition, out Aabb leftBounds, out Aabb rightBounds);

            //the two children could be called in parallel, but would need separate sortBuffers
            KdTreeNode left = BuildNode(leftIndices, leftBounds, depth + 1);
            KdTreeNode right = BuildNode(rightIndices, rightBounds, depth + 1);
            return KdTreeNode.CreateInner(bounds, axis, splitPosition, left, right);
        }
    }

    // Sorting is O(n log n) instead of Quickselect's O(n), but the tree is built only once and a sort is simpler and less error-prone
    private static float MedianCentroid(Triangle[] triangles, int[] indices, int axis, float[] sortBuffer)
    {
        for (int i = 0; i < indices.Length; i++)
            sortBuffer[i] = triangles[indices[i]].Centroid[axis];

        Array.Sort(sortBuffer, 0, indices.Length);
        return sortBuffer[indices.Length / 2];
    }

    private static void SplitBounds(Aabb bounds, int axis, float splitPosition, out Aabb left, out Aabb right)
    {
        Vector3 leftSize = bounds.Size;
        leftSize[axis] = splitPosition - bounds.Position[axis];
        left = new Aabb(bounds.Position, leftSize);

        Vector3 rightPosition = bounds.Position;
        rightPosition[axis] = splitPosition;
        Vector3 rightSize = bounds.Size;
        rightSize[axis] = bounds.End[axis] - splitPosition;
        right = new Aabb(rightPosition, rightSize);
    }
}

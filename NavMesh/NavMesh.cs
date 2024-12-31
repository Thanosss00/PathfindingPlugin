
using Frosty.Core;
using FrostySdk.Ebx;
using FrostySdk.IO;
using SharpDX;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.NetworkInformation;
using System.Text;
using System.Threading.Tasks;
using PathfindingPluginNamespace;
using System.Security.Cryptography;
using System.Runtime;
using static NavMeshPlugin.Resources.NavGraph;
using System.Collections;
using Frosty.Core.Windows;

namespace NavMeshPlugin.Resources
{
    public struct BBox
    {
        public Vector3 min, max;
    }
    public enum Axis : uint
    {
        X,
        Y,
        Z,
        //NegX,
        //NegY,
        //NegZ,
    }
    public enum AreaUsageFlags : uint
    {
        Flat = 1,
        Steps = 8
    }
    public enum EdgeType
    {
        Normal,
        Portal,
        NormalAdjSmallHole
    }
    public static class Extensions
    {
        public static Vector3 ReadVec3(this NativeReader reader, Endian inEndian = Endian.Little)
        {
            return new Vector3(reader.ReadFloat(inEndian), reader.ReadFloat(inEndian), reader.ReadFloat(inEndian));
        }
        public static BoundingBox ReadBBox(this NativeReader reader, Endian inEndian = Endian.Little)
        {
            BoundingBox bbox = new BoundingBox(reader.ReadVec3(inEndian), reader.ReadVec3(inEndian));
            return bbox;
        }

        public static void Write(this NativeWriter writer, float value, Endian inEndian = Endian.Little)
        {
            if (inEndian == Endian.Big)
            {
                byte[] buffer = BitConverter.GetBytes(value);
                uint temp = (uint)((buffer[3] << 0) | (buffer[2] << 8) | (buffer[1] << 16) | (buffer[0] << 24));
                writer.Write(temp);
            }
            else
            {
                writer.Write(value);
            }
        }
        public static void Write(this NativeWriter writer, Vector3 value, Endian inEndian = Endian.Little)
        {
            writer.Write(value.X, inEndian);
            writer.Write(value.Y, inEndian);
            writer.Write(value.Z, inEndian);
        }
        public static void Write(this NativeWriter writer, BoundingBox value, Endian inEndian = Endian.Little)
        {
            writer.Write(value.Minimum, inEndian);
            writer.Write(value.Maximum, inEndian);
        }
        public static Vector3 PerpendicularPointTo(this Vector3 vec3, Vector3 lineStart, Vector3 lineEnd)
        {
            Vector3 lineDirection = (lineEnd - lineStart);
            lineDirection.Normalize();
            Vector3 pointToLineStart = (vec3 - lineStart);
            float distanceFromStartToPerpendicularPoint = Vector3.Dot(pointToLineStart, lineDirection);
            Vector3 perpendicularPoint = lineStart + (lineDirection * distanceFromStartToPerpendicularPoint);

            return perpendicularPoint;
        }
    }
    public class Edge
    {
        public Vector3 Pos => m_pos;
        public int ObID
        {
            get => (int)m_flags1 & 0x7FFF;
            set => m_flags1 = (m_flags1 & ~0x7FFFu) | ((uint)value & 0x7FFFu);
        }
        public bool Partition
        {
            get => (m_flags1 & 0x1000) != 0;
            set => m_flags1 = (m_flags1 & ~0x1000u) | (value ? 0x1000u : 0);
        }
        public EdgeType EdgeType
        {
            get => (EdgeType)((m_flags1 & 0x8000) >> 15);
            set => m_flags1 = (m_flags1 & ~0x8000u) | ((uint)value << 15);
        }

        private Vector3 m_pos;

        public uint m_flags1;
        public uint m_flags2;

        private int m_areaIndex;
        public ulong pAdjArea;
        public Area adjArea;

        public long m_edgeOffset;
        public Edge(Vector3 inPos, int inObID = 0, bool inPartion = false, EdgeType inEdgeType = EdgeType.Normal)
        {
            m_pos = inPos;
            m_flags1 = 4294901760;
            m_flags2 = 0;
            ObID = inObID;
            Partition = inPartion;
            EdgeType = inEdgeType;
        }

        public Edge(NativeReader reader, Endian endian, uint ptrSize)
        {
            pAdjArea = ptrSize == 1 ? reader.ReadULong(endian) : reader.ReadUInt(endian);
            m_pos = reader.ReadVec3(endian);

            m_flags1 = reader.ReadUInt(endian);
            m_flags2 = reader.ReadUInt(endian);

            //if (m_flags2 != 0 || pAdjArea != 0)
            //    App.Logger.Log($"{pAdjArea}\t{m_flags2}");

            if (ptrSize == 1)
            {
                reader.Position += 4; // pad
            }
        }

        public void Write(NativeWriter writer, Endian endian, AreaHelper helper)
        {
            m_edgeOffset = writer.BaseStream.Position;
            //helper.WriteAreaPtr(writer, m_areaIndex);

            //pAdjArea
            writer.Write(0xDEADBEEFDEADBEEF, endian);
            //writer.Write(pAdjArea, endian);

            writer.Write(m_pos, endian);
            writer.Write(m_flags1, endian);
            writer.Write(m_flags2, endian);
            writer.Write(0, endian); // pad
        }

        public void SetAreaIndex(int index)
        {
            m_areaIndex = index;
        }
    }
    public class Area
    {
        public uint m_areaOffset;
        public List<Edge> Edges => m_edges;
        public Vector3 Pos => m_pos;
        public int IslandNum
        {
            get => (int)(m_flags1 >> 7) & 0x3FFFF;
            set => m_flags1 = (m_flags1 & ~0x1FFFF80u) | (((uint)value & 0x3FFFFu) << 7);
        }
        public int BasisVert => m_basisVert;

        public Vector3 m_pos;
        public float m_radius;
        public AreaUsageFlags m_usageFlags;

        public int m_numEdges
        {
            get => (int)(m_flags1 & 0x7F);
            set => m_flags1 = (m_flags1 & ~0x7Fu) | ((uint)value & 0x7Fu);
        }
        public uint m_flags1;
        public int m_areaUsageCount
        {
            get => (int)(m_flags2 & 0x3FF);
            set => m_flags2 = (m_flags2 & ~0x3FFu) | ((uint)value & 0x3FFu);
        }
        public int m_obCostMult
        {
            get => (int)((m_flags2 & 0x000F0000) >> 16);
            set => m_flags2 = (m_flags2 & ~0x000F0000u) | ((InRange(value, 1, 15) << 16) & 0x000F0000u);
        }
        public int m_staticCostMult
        {
            get => (int)((m_flags2 & 0x00F00000) >> 20);
            set => m_flags2 = (m_flags2 & ~0x00F00000u) | ((InRange(value, 1, 15) << 20) & 0x00F00000u);
        }
        public int m_basisVert
        {
            get => (int)((m_flags2 & 0x7F000000) >> 24);
            set => m_flags2 = (m_flags2 & ~0x7F000000u) | ((uint)(value << 24) & 0x7F000000u);
        }
        public uint m_flags2;
        public uint m_flags3;
        public uint m_flags4;

        public List<Edge> m_edges;

        public Area(List<Edge> inEdges, AreaUsageFlags inUsageFlags = 0, int inIslandCount = 262143, int inAreaUsageCount = 0, int inObCostMult = 1, int inStaticCostMult = 1)
        {
            m_edges = inEdges;
            m_usageFlags = inUsageFlags;
            m_flags1 = 0;
            m_flags2 = 0;
            m_flags3 = 0;
            m_flags4 = 0;
            IslandNum = inIslandCount;
            m_numEdges = m_edges.Count;
            m_areaUsageCount = inAreaUsageCount;
            m_obCostMult = inObCostMult;
            m_staticCostMult = inStaticCostMult;
            CalcBasisVert();
            CalcPos();
            CalcRadius();
        }

        public Area(NativeReader reader, Endian endian, uint ptrSize, uint navMeshStartOffset)
        {
            m_areaOffset = (uint)(reader.BaseStream.Position - navMeshStartOffset);
            ulong pProxy = ptrSize == 1 ? reader.ReadULong(endian) : reader.ReadUInt(endian);
            ulong dynAreaData = ptrSize == 1 ? reader.ReadULong(endian) : reader.ReadUInt(endian);
            ulong pFirstLink = ptrSize == 1 ? reader.ReadULong(endian) : reader.ReadUInt(endian);
            ulong pSearchParent = ptrSize == 1 ? reader.ReadULong(endian) : reader.ReadUInt(endian);

            m_pos = reader.ReadVec3(endian);
            m_radius = reader.ReadFloat(endian);
            uint searchCost = reader.ReadUInt(endian);

            m_usageFlags = (AreaUsageFlags)reader.ReadUInt(endian);

            m_flags1 = reader.ReadUInt(endian);
            m_flags2 = reader.ReadUInt(endian);
            m_flags3 = reader.ReadUInt(endian);
            m_flags4 = reader.ReadUInt(endian);

            m_edges = new List<Edge>(m_numEdges);
            for (int i = 0; i < m_numEdges; i++)
            {
                m_edges.Add(new Edge(reader, endian, ptrSize));
            }
        }
        public Area()
        {

        }

        public void Write(NativeWriter writer, Endian endian, AreaHelper helper, uint navMeshStartOffset)
        {
            m_areaOffset = (uint)(writer.BaseStream.Position - navMeshStartOffset);
            writer.Write(ulong.MinValue, endian);
            writer.Write(ulong.MinValue, endian);
            writer.Write(ulong.MinValue, endian);
            writer.Write(ulong.MinValue, endian);

            writer.Write(m_pos, endian);
            writer.Write(m_radius, endian);
            writer.Write(uint.MaxValue, endian);

            writer.Write((uint)m_usageFlags, endian);
            writer.Write(m_flags1, endian);
            writer.Write(m_flags2, endian);
            writer.Write(m_flags3, endian);
            writer.Write(m_flags4, endian);

            foreach (Edge edge in m_edges)
            {
                edge.Write(writer, endian, helper);
            }
        }

        public Vector3 CalcNormal()
        {
            Vector3 v0 = m_edges[0].Pos;
            Vector3 v1 = m_edges[1].Pos;
            Vector3 basis = m_edges[m_basisVert].Pos;

            Vector3 vec1 = v1 - v0;
            Vector3 vec2 = basis - v0;
            Vector3 cross = Vector3.Cross(vec1, vec2);
            cross.Normalize();
            return cross;
        }

        public BoundingBox CalcBBox()
        {
            List<Vector3> points = new List<Vector3>();
            foreach (Edge edge in m_edges)
            {
                points.Add(edge.Pos);
            }
            return BoundingBox.FromPoints(points.ToArray());
        }

            public void CalcBasisVert()
            {
                int basisVert = 0;
                float maxDist = float.MinValue;

                for (int i = 0; i < m_numEdges; i++)
                {
                    Vector3 perpendicularPoint = m_edges[i].Pos.PerpendicularPointTo(m_edges[0].Pos, m_edges[1].Pos);
                    float dist = Vector3.Distance(perpendicularPoint, m_edges[i].Pos);
                    if (dist > maxDist)
                    {
                        basisVert = i;
                        maxDist = dist;
                    }
                }

                m_basisVert = basisVert >= 2 ? basisVert : 2;
            }

        public void CalcPos()
        {
            BoundingBox bbox = CalcBBox();

            m_pos = (bbox.Minimum + bbox.Maximum) * 0.5f;
        }
        public Vector3 GetBboxCenter()
        {
            BoundingBox bbox = CalcBBox();
            return (bbox.Minimum + bbox.Maximum) * 0.5f;
        }
        public Vector3 GetPointsCenter()
        {
            Vector3 sum = Vector3.Zero; // Initialize sum to (0,0,0)

            foreach (Vector3 vector in m_edges.Select(edge => edge.Pos))
                sum += vector; // Accumulate the sum by adding each vector

            return sum / (m_edges.Count());
        }
        public Vector3 GetWeightedVertexCentre()
        {
            List<Vector3> points = m_edges.Select(edge => edge.Pos).ToList();

            double sx = 0;
            double sy = 0;
            double sz = 0;
            double sL = 0;

            for (int i = 0; i < points.Count; i++)
            {
                Vector3 point0 = points[(i - 1 + points.Count) % points.Count];
                Vector3 point1 = points[i];

                double L = Vector3.Distance(point1, point0);

                sx += (point0.X + point1.X) / 2 * L;
                sy += (point0.Y + point1.Y) / 2 * L;
                sz += (point0.Z + point1.Z) / 2 * L;
                sL += L;
            }

            double xc = sx / sL;
            double yc = sy / sL;
            double zc = sz / sL;

            return new Vector3((float)xc, (float)yc, (float)zc);
        }
        public Vector3 GetEdgesCenter()
        {
            List<Vector3> vertexList = m_edges.Select(edge => edge.Pos).ToList();
            List<Vector3> edgeList = new List<Vector3>();

            for (int i = 0; i < vertexList.Count; i++)
            {
                Vector3 point0 = vertexList[(i - 1 + vertexList.Count) % vertexList.Count];
                Vector3 point1 = vertexList[i];
                edgeList.Add((point1 + point0) / 2);
            }

            Vector3 sum = Vector3.Zero;

            foreach (Vector3 vector in edgeList)
                sum += vector;

            return sum / (edgeList.Count());
        }
        public Vector3 GetWeightedEdgesCenter()
        {
            List<Vector3> vertexList = m_edges.Select(edge => edge.Pos).ToList();
            List<Vector3> edgeList = new List<Vector3>();

            for (int i = 0; i < vertexList.Count; i++)
            {
                Vector3 point0 = vertexList[(i - 1 + vertexList.Count) % vertexList.Count];
                Vector3 point1 = vertexList[i];
                edgeList.Add((point1 + point0) / 2);
            }

            double sx = 0;
            double sy = 0;
            double sz = 0;
            double sL = 0;

            for (int i = 0; i < edgeList.Count; i++)
            {
                Vector3 point0 = edgeList[(i - 1 + edgeList.Count) % edgeList.Count];
                Vector3 point1 = edgeList[i];

                double L = Vector3.Distance(point1, point0);

                sx += (point0.X + point1.X) / 2 * L;
                sy += (point0.Y + point1.Y) / 2 * L;
                sz += (point0.Z + point1.Z) / 2 * L;
                sL += L;
            }

            double xc = sx / sL;
            double yc = sy / sL;
            double zc = sz / sL;

            return new Vector3((float)xc, (float)yc, (float)zc); ;
        }

        public Vector3 GetPolygonBarryCenter()
        {
            List<Vector3> vertexList = m_edges.Select(edge => edge.Pos).ToList();

            Vector3 barycenterSum = Vector3.Zero;
            float totalArea = 0;

            // Triangulate the polygon and calculate barycenter for each triangle
            for (int i = 0; i < vertexList.Count - 2; i++)
            {
                Vector3 p1 = vertexList[i];
                Vector3 p2 = vertexList[i + 1];
                Vector3 p3 = vertexList[i + 2];

                // Calculate triangle area
                Vector3 crossProduct = Vector3.Cross(p2 - p1, p3 - p1);
                float area = crossProduct.Length() / 2;

                // Calculate triangle barycenter
                Vector3 triangleBarycenter = (p1 + p2 + p3) / 3;

                // Accumulate weighted barycenter
                barycenterSum += triangleBarycenter * area;
                totalArea += area;
            }

            // Calculate the final barycenter
            Vector3 finalBarycenter = barycenterSum / totalArea;
            return finalBarycenter;
        }
        public Vector3 GetPolylineBarryCenter()
        {
            List<Vector3> vertexList = m_edges.Select(edge => edge.Pos).ToList();

            Vector3 center = Vector3.Zero;
            float length = 0;

            for (int i = 0; i < vertexList.Count; i++)
            {
                Vector3 edge0 = vertexList[(i - 1 + vertexList.Count) % vertexList.Count];
                Vector3 edge1 = vertexList[i];
                float len = Vector3.Distance(edge1, edge0);
                Vector3 middle = (edge1 - edge0) / 2 + edge0;
                center += middle * len;
                length += len;
            }

            center /= length;

            return center;
        }

        public void CalcRadius()
        {
            m_radius = 0.0f;
            foreach (Edge edge in m_edges)
            {
                float distance = (m_pos - edge.Pos).Length();
                m_radius = Math.Max(distance, m_radius);
            }
        }

        private uint InRange(int value, uint min, uint max)
        {
            if (value > max)
            {
                return max;
            }
            else if (value < min)
            {
                return min;
            }
            else
            {
                return (uint)value;
            }
        }
    }

    public class KDNode
    {
        public Axis SplitAxis => m_splitAxis;
        public bool IsLeaf => m_isLeaf;
        public KDNode Left => m_left;
        public float DLeft => m_dLeft;
        public KDNode Right => m_right;
        public float DRight => m_dRight;

        private Axis m_splitAxis
        {
            get => (Axis)((m_data >> 28) & 7);
            set => m_data = (m_data & ~0x70000000u) | (((uint)value & 7) << 28);
        }
        private bool m_isLeaf
        {
            get => (m_data & 0x80000000) != 0;
            set => m_data = (m_data & ~0x80000000) | (value ? 0x80000000 : 0);
        }
        private uint m_data;
        private uint m_rightOffset
        {
            get => m_data & 0xFFFFFFFu;
            set => m_data = (m_data & ~0xFFFFFFFu) | value;
        }
        private uint m_primeOffset
        {
            get => m_data & 0x7FFFFFFFu;
            set => m_data = (m_data & ~0x7FFFFFFFu) | value;
        }
        private float m_dLeft;
        private float m_dRight;

        private KDNode m_left;
        private KDNode m_right;

        public Area m_leafArea;

        public KDNode(bool inIsLeaf, Axis inAxis = Axis.X, KDNode inLeft = null, float inDLeft = 0.0f, KDNode inRigth = null, float inDRight = 0.0f, Area leafArea = null)
        {
            m_isLeaf = inIsLeaf;
            if (!m_isLeaf)
            {
                m_splitAxis = inAxis;
                m_left = inLeft;
                m_dLeft = inDLeft;
                m_right = inRigth;
                m_dRight = inDRight;
            }
            else
                m_leafArea = leafArea;
        }

        public KDNode(NativeReader reader, Endian endian, List<Area> m_areas)
        {
            long curPos = reader.Position;
            m_data = reader.ReadUInt(endian);
            if (!IsLeaf)
            {
                m_dLeft = reader.ReadFloat(endian);
                m_dRight = reader.ReadFloat(endian);

                m_left = new KDNode(reader, endian, m_areas);

                reader.Position = curPos + m_rightOffset;
                m_right = new KDNode(reader, endian, m_areas);
            }
            else
            {
                Dictionary<uint, Area> offsetsToAreas = m_areas.ToDictionary(area => area.m_areaOffset, area => area);
                m_leafArea = offsetsToAreas[m_primeOffset];
            }
        }

        public void Write(NativeWriter writer, Endian endian)
        {
            long startPos = writer.Position;
            if (IsLeaf)
            {
                m_primeOffset = m_leafArea.m_areaOffset;
            }
            writer.Write(m_data, endian);
            if (!IsLeaf)
            {
                writer.Write(m_dLeft, endian);
                writer.Write(m_dRight, endian);

                long curPos = writer.Position;

                m_left.Write(writer, endian);

                m_rightOffset = (uint)(writer.Position - startPos);
                m_right.Write(writer, endian);

                curPos = writer.Position;
                writer.Position = startPos;

                writer.Write(m_data, endian);
                writer.Position = curPos;
            }
        }

        public (List<Area>, List<Area>) GetChildAreasSplit()
        {
            List<Area> leftAreas = new List<Area>();
            List<Area> rightAreas = new List<Area>();
            void SearchTree(KDNode node, List<Area> areaList)
            {
                if (!node.IsLeaf)
                {
                    SearchTree(node.Left, areaList);
                    SearchTree(node.Right, areaList);
                }
                else
                    areaList.Add(node.m_leafArea);
            }
            SearchTree(m_left, leftAreas);
            SearchTree(m_right, rightAreas);
            return (leftAreas, rightAreas);
        }

        public List<Area> GetChildAreas()
        {
            List<Area> areas = new List<Area>();
            if (!IsLeaf)
            {
                void SearchTree(KDNode node, List<Area> areaList)
                {
                    if (!node.IsLeaf)
                    {
                        SearchTree(node.Left, areaList);
                        SearchTree(node.Right, areaList);
                    }
                    else
                        areaList.Add(node.m_leafArea);
                }
                SearchTree(m_left, areas);
                SearchTree(m_right, areas);
            }
            else
                areas.Add(m_leafArea);
            return areas;
        }
        public BoundingBox GetNodeBoundingBox()
        {
            List<BoundingBox> boxes = GetChildAreas().Select(area => area.CalcBBox()).ToList();
            BoundingBox totalBox = boxes[0];
            foreach (BoundingBox bBox in boxes)
                totalBox = BoundingBox.Merge(totalBox, bBox);
            return totalBox;
        }
    }
    public class KDTreeData
    {
        private class KDTreeParseHelper
        {
            public KDNode Node;
            public BoundingBox BBox;
            public KDTreeParseHelper(KDNode node, BoundingBox bBox)
            {
                Node = node;
                BBox = bBox;
            }
        }

        private class KDTreeBuildHelper
        {
            public KDNode Node;
            public int StartIndex;
            public int NumItems;
            public KDTreeBuildHelper(int startIndex, int numItems, KDNode node)
            {
                StartIndex = startIndex;
                NumItems = numItems;
                Node = node;
            }
        }

        public BoundingBox m_bBox;
        public KDNode m_rootKDNode;

        private List<BoundingBox> m_bBoxes;

        public KDTreeData(List<BoundingBox> inBBoxes)
        {
            m_bBoxes = inBBoxes;
        }

        public KDTreeData(NativeReader reader, Endian endian, List<Area> m_areas)
        {
            m_bBox = reader.ReadBBox(endian);
            uint size = reader.ReadUInt(endian);

            long end = reader.Position + size;

            m_rootKDNode = new KDNode(reader, endian, m_areas);

            Debug.Assert(reader.Position == end);

            ParseTree();
        }

        public void Write(NativeWriter writer, Endian endian)
        {
            writer.Write(m_bBox, endian);
            writer.Write(0xDEADBEEF, endian);
            long startPos = writer.Position;
            m_rootKDNode.Write(writer, endian);
            uint size = (uint)(writer.Position - startPos);
            long temp = writer.Position;
            writer.Position = startPos - 4;
            writer.Write(size, endian);
            writer.Position = temp;
        }

        private void ParseTree()
        {
            List<KDTreeParseHelper> kdNodes = new List<KDTreeParseHelper>();
            m_bBoxes = new List<BoundingBox>();

            kdNodes.Add(new KDTreeParseHelper(m_rootKDNode, m_bBox));

            while (kdNodes.Count != 0)
            {
                KDTreeParseHelper parent = kdNodes.Last();
                kdNodes.Remove(parent);
                if (parent.Node.IsLeaf)
                {
                    m_bBoxes.Add(parent.BBox);
                }
                else
                {
                    Axis splitAxis = parent.Node.SplitAxis;

                    // left
                    kdNodes.Add(new KDTreeParseHelper(parent.Node.Left, parent.BBox));
                    kdNodes.Last().BBox.Maximum[(int)splitAxis] = parent.Node.DLeft;

                    // right
                    kdNodes.Add(new KDTreeParseHelper(parent.Node.Right, parent.BBox));
                    kdNodes.Last().BBox.Minimum[(int)splitAxis] = parent.Node.DRight;
                }
            }
        }

        private KDNode Create(int startIndex, int endIndex, int index)
        {
            // TODO: doesnt work
            if (startIndex >= endIndex)
            {
                return new KDNode(true);
            }

            int axis = (index % 3);

            int meanIndex = startIndex + (endIndex - startIndex) / 2;

            index = (index + 1) % m_bBoxes.Count;

            KDNode left = Create(startIndex, meanIndex, index);
            float dLeft = left.IsLeaf ? 0.0f : m_bBoxes[index].Maximum[axis];
            KDNode right = Create(meanIndex + 1, endIndex, index);
            float dRight = left.IsLeaf ? 0.0f : m_bBoxes[index].Minimum[axis];

            return new KDNode(false, (Axis)axis, left, dLeft, right, dRight);
        }

        public int GetDepth()
        {
            int depth = 0;
            void SearchTree(KDNode node, int curDepth)
            {
                if (curDepth > depth)
                    depth = curDepth;
                if (!node.IsLeaf)
                {
                    SearchTree(node.Left, curDepth + 1);
                    SearchTree(node.Right, curDepth + 1);
                }
            }
            SearchTree(m_rootKDNode, 1);
            return depth;
        }
    }

    public class AreaHelper
    {
        private Dictionary<int, long> m_areas = new Dictionary<int, long>();
        private Dictionary<long, int> m_edges = new Dictionary<long, int>();

        public void AddArea(int index, long postion)
        {
            m_areas.Add(index, postion);
        }

        public void WriteAreaPtr(NativeWriter writer, int index)
        {
            m_edges.Add(writer.Position, index);
            writer.Write(0xDEADBEEFDEADBEEF);
        }

        public void FixUp(NativeWriter writer, Endian endian)
        {
            long curPos = writer.Position;
            foreach (var edge in m_edges)
            {
                writer.Position = edge.Key;
                writer.Write(m_areas[edge.Value], endian);
            }
            writer.Position = curPos;
        }
    }

    public class NavGraph
    {
        public IEnumerable<Area> Areas => m_areas;
        public BoundingBox BBox => m_bbox;

        public uint m_version;
        public uint m_layer;
        public int m_sizeofSerializedLinkDat;
        public float m_buildScale;
        public float m_voxSize;
        public float m_radius;
        public float m_stepHeight;
        public float m_height;
        private BoundingBox m_bbox;
        private Axis m_buildUpAxis;
        private byte[] m_pad;

        private byte[] m_padData =
        {
            0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
            0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
            0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
            0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
            0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
            0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
            0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
            0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0xBF, 0x14, 0xD6, 0x7E,
            0x2D, 0xDC, 0x8E, 0x66, 0x83, 0xEF, 0x57, 0x49, 0x61, 0xFF, 0x69, 0x8F, 0x61, 0xCD, 0xD1, 0x1E,
            0x9D, 0x9C, 0x16, 0x72, 0x72, 0xE6, 0x1D, 0xF0, 0x84, 0x4F, 0x4A, 0x77, 0x02, 0xD7, 0xE8, 0x39,
            0x2C, 0x53, 0xCB, 0xC9, 0x12, 0x1E, 0x33, 0x74, 0x9E, 0x0C, 0xF4, 0xD5, 0xD4, 0x9F, 0xD4, 0xA4,
            0x59, 0x7E, 0x35, 0xCF, 0x32, 0x22, 0xF4, 0xCC, 0xCF, 0xD3, 0x90, 0x2D, 0x48, 0xD3, 0x8F, 0x75,
            0xE6, 0xD9, 0x1D, 0x2A, 0xE5, 0xC0, 0xF7, 0x2B, 0x78, 0x81, 0x87, 0x44, 0x0E, 0x5F, 0x50, 0x00,
            0xD4, 0x61, 0x8D, 0xBE, 0x7B, 0x05, 0x15, 0x07, 0x3B, 0x33, 0x82, 0x1F, 0x18, 0x70, 0x92, 0xDA,
            0x64, 0x54, 0xCE, 0xB1, 0x85, 0x3E, 0x69, 0x15, 0xF8, 0x46, 0x6A, 0x04, 0x96, 0x73, 0x0E, 0xD9,
            0x16, 0x2F, 0x67, 0x68, 0xD4, 0xF7, 0x4A, 0x4A, 0xD0, 0x57, 0x68, 0x76
        };

        public List<Area> m_areas;

        public KDTreeData m_kDTreeData;

        public NavGraph(List<Area> inAreas, KDTreeData inKDTreeData, float inVoxSize, float inRadius, float inStepHeight, uint inVersion = 43, uint inLayer = 0, int inSizeofSerializedLinkDat = 0x38, float inBuildScale = 1.8f, float inHeight = 1.8f, Axis inBuildUpAxis = Axis.Y)
        {
            m_version = inVersion;
            m_layer = inLayer;
            m_sizeofSerializedLinkDat = inSizeofSerializedLinkDat;
            m_buildScale = inBuildScale;
            m_voxSize = inVoxSize;
            m_radius = inRadius;
            m_stepHeight = inStepHeight;
            m_height = inHeight;
            m_buildUpAxis = inBuildUpAxis;
            m_pad = m_padData;
            m_areas = inAreas;
            m_kDTreeData = inKDTreeData;
            CalcBBox();
            SetAreaPtrs();
        }

        public NavGraph(NativeReader reader, Endian endian, uint ptrSize)
        {
            long startPos = reader.Position;

            // NavGraphHeader
            m_version = reader.ReadUInt(endian);
            m_layer = reader.ReadUInt(endian);
            int areaBytes = reader.ReadInt(endian);
            int kdTreeBytes = reader.ReadInt(endian);
            int linkRecordBytes = reader.ReadInt(endian);
            Debug.Assert(linkRecordBytes == 0);
            if (m_version >= 43)
            {
                int linkDatBytes = reader.ReadInt(endian);
                Debug.Assert(linkDatBytes == 0);
                m_sizeofSerializedLinkDat = reader.ReadInt(endian);
                //App.Logger.Log(m_sizeofSerializedLinkDat.ToString());
                int numLinkDat = reader.ReadInt(endian);
                Debug.Assert(numLinkDat == 0);
            }
            int totalBytes = reader.ReadInt(endian);
            m_buildScale = reader.ReadFloat(endian);
            m_voxSize = reader.ReadFloat(endian);
            m_radius = reader.ReadFloat(endian);
            m_stepHeight = reader.ReadFloat(endian);
            m_height = reader.ReadFloat(endian);
            m_bbox = reader.ReadBBox(endian);
            m_buildUpAxis = (Axis)reader.ReadUInt(endian);
            m_pad = reader.ReadBytes(252); // not all 0s, can have some data

            long end = reader.Position + areaBytes;
            m_areas = new List<Area>();

            //long areaReferencePos = reader.Position - 48;
            while (reader.Position < end)
            {
                m_areas.Add(new Area(reader, endian, ptrSize, (uint)startPos));
            }

            Debug.Assert(reader.Position == end);

            //Fix up area pointers
            Dictionary<uint, Area> offsetsToAreas = m_areas.ToDictionary(area => area.m_areaOffset, area => area);
            //using (StreamWriter sw = new StreamWriter(@"E:\Modding\UE5\SWBF2-LevelEditor\PathfindingBlobs\2017\cloudcity_01_pathfindingblobs_8f4a3071-5cfc-4c65-ba51-3b28ca0a1fed_edge2.csv"))
            //{
            //    sw.WriteLine("Flags2,PointsDistance,BboxDistance,ReadDistance,AreaCost,Area2Cost, AreaCost2,Area2Cost2");
            //    foreach (Area area in m_areas)
            //    {
            //        foreach (Edge edge in area.Edges)
            //        {
            //            edge.adjArea = edge.pAdjArea != 0 ? offsetsToAreas[(uint)edge.pAdjArea] : null;
            //            if (edge.adjArea != null)
            //            {
            //                uint flags2 = edge.m_flags2;
            //                float pointsDistance = Vector3.Distance(area.GetPointsCenter(), edge.adjArea.GetPointsCenter());
            //                float bboxDistance = Vector3.Distance(area.GetBboxCenter(), edge.adjArea.GetBboxCenter());
            //                float posDistance = Vector3.Distance(area.m_pos, edge.adjArea.m_pos);
            //                int area1ObCost = area.m_obCostMult;
            //                int area1StaticCost = area.m_staticCostMult;
            //                int area2ObCost = edge.adjArea.m_obCostMult;
            //                int area2StaticCost = edge.adjArea.m_staticCostMult;

            //                //.WriteLine($"{edge.m_flags2},{Vector3.Distance(area.GetPointsCenter(), edge.adjArea.GetPointsCenter())},{Vector3.Distance(area.GetBboxCenter(), edge.adjArea.GetBboxCenter())},{Vector3.Distance(edge.Pos, edge.adjArea.GetPointsCenter())},{Vector3.Distance(edge.Pos, edge.adjArea.GetBboxCenter())}");
            //                sw.WriteLine($"{flags2},{pointsDistance},{bboxDistance},{posDistance},{area1ObCost},{area1StaticCost},{area2ObCost},{area2StaticCost}");
            //            }
            //        }
            //    }
            //}


            m_kDTreeData = new KDTreeData(reader, endian, m_areas);

            Debug.Assert(reader.Position == end + kdTreeBytes);
        }

        public void Write(NativeWriter writer, Endian endian)
        {
            long startPos = writer.Position;
            writer.Write(m_version, endian);
            writer.Write(m_layer, endian);
            writer.Write(0xDEADBEEF, endian);
            writer.Write(0xDEADBEEF, endian);
            writer.Write(0, endian);
            if (m_version >= 43)
            {
                writer.Write(0, endian);
                writer.Write(m_sizeofSerializedLinkDat, endian);
                writer.Write(0, endian);
            }
            writer.Write(0xDEADBEEF, endian);
            writer.Write(m_buildScale, endian);
            writer.Write(m_voxSize, endian);
            writer.Write(m_radius, endian);
            writer.Write(m_stepHeight, endian);
            writer.Write(m_height, endian);
            writer.Write(m_bbox, endian);
            writer.Write((uint)m_buildUpAxis, endian);
            writer.Write(m_pad);
            //SetAreaPtrs();

            AreaHelper helper = new AreaHelper();
            long areaStart = writer.Position;
            for (int i = 0; i < m_areas.Count; i++)
            {
                helper.AddArea(i, writer.Position - startPos);
                m_areas[i].Write(writer, endian, helper, (uint)startPos);
            }
            int areaBytes = (int)(writer.Position - areaStart);
            long kDTreeStart = writer.Position;

            //Fix up edge pointers
            foreach (Area area in m_areas)
            {
                foreach (Edge edge in area.Edges)
                {
                    writer.BaseStream.Position = edge.m_edgeOffset;
                    writer.Write((ulong)(edge.adjArea != null ? edge.adjArea.m_areaOffset : 0), endian);
                }
            }
            writer.BaseStream.Position = kDTreeStart;


            //Write KD Tree
            m_kDTreeData.Write(writer, endian);
            int kdTreeBytes = (int)(writer.Position - kDTreeStart);

            int size = (int)(writer.Position - startPos);

            // write header sizes
            writer.Position = startPos + 8;
            writer.Write(areaBytes, endian);
            writer.Write(kdTreeBytes, endian);
            writer.Position += m_version >= 43 ? 4 * 4 : 1 * 4;
            writer.Write(size, endian);

            // fixup edge area ptrs
            //helper.FixUp(writer, endian);
        }

        public void CalcBBox()
        {
            List<Vector3> points = new List<Vector3>();
            foreach (Area area in m_areas)
            {
                foreach (Edge edge in area.Edges)
                {
                    points.Add(edge.Pos);
                }
            }
            m_bbox = BoundingBox.FromPoints(points.ToArray());
        }

        private void SetAreaPtrs()
        {
            for (int i = 0; i < m_areas.Count; i++)
            {
                for (int j = 0; j < m_areas[i].Edges.Count; j++)
                {
                    int edgeIndex = 0;
                    int areaIndex = m_areas.FindIndex(a => (edgeIndex = a.Edges.FindIndex(e => e.Pos == m_areas[i].Edges[j].Pos)) != -1);
                    if (areaIndex != -1)
                    {
                        if (HasSameEdge(j, i, edgeIndex, areaIndex, out bool t))
                        {
                            m_areas[i].Edges[j].SetAreaIndex(areaIndex);
                            int mod(int x, int m)
                            {
                                return (x % m + m) % m;
                            }
                            m_areas[areaIndex].Edges[t && edgeIndex != 0 ? edgeIndex : mod(edgeIndex - 1, m_areas[areaIndex].Edges.Count)].SetAreaIndex(i);
                        }
                    }
                }
            }
        }

        private bool HasSameEdge(int edgeIndex1, int areaIndex1, int edgeIndex2, int areaIndex2, out bool t)
        {
            if (m_areas[areaIndex1].Edges[(edgeIndex1 + 1) % m_areas[areaIndex1].Edges.Count].Pos == m_areas[areaIndex2].Edges[(edgeIndex2 + 1) % m_areas[areaIndex2].Edges.Count].Pos)
            {
                t = true;
                return true;
            }
            t = false;
            int mod(int x, int m)
            {
                return (x % m + m) % m;
            }
            return m_areas[areaIndex1].Edges[mod((edgeIndex1 + 1), m_areas[areaIndex1].Edges.Count)].Pos == m_areas[areaIndex2].Edges[mod((edgeIndex2 - 1),m_areas[areaIndex2].Edges.Count)].Pos;
            //return m_areas[areaIndex1].Edges[(edgeIndex1 + 1) % m_areas[areaIndex1].Edges.Count].Pos == m_areas[areaIndex2].Edges[(edgeIndex2 - 1) % m_areas[areaIndex2].Edges.Count].Pos;
        }

        public class ActualEdge
        {
            Vector3 vertex1;
            Vector3 vertex2;
            public Area area;
            public Edge edge;
            private bool IsVertexEqual(Vector3 vert1, Vector3 vert2)
            {
                return Vector3.Distance(vert1, vert2) < 0.000000001;
            }
            public override bool Equals(object obj)
            {
                ActualEdge edge2 = (ActualEdge)obj;
                return ((IsVertexEqual(edge2.vertex1, vertex1) && IsVertexEqual(edge2.vertex2, vertex2))
                    || (IsVertexEqual(edge2.vertex1, vertex2) && IsVertexEqual(edge2.vertex2, vertex1)));
            }
            public ActualEdge()
            {

            }
            public ActualEdge(Vector3 vertex1, Vector3 vertex2, Area area, Edge edge)
            {
                this.vertex1 = vertex1;
                this.vertex2 = vertex2;
                this.area = area;
                this.edge = edge;
            }
        }

        public void ImportAreas(List<List<Vector3>> areasList)
        {
            //List<List<Vector3>> areasList = m_areas.Select(area => area.Edges.Select(edge => edge.Pos).ToList()).ToList();
            List<ActualEdge> realEdgeList = new List<ActualEdge>();
            List<ActualEdge> usedEdgeList = new List<ActualEdge>();

            List<Area> newAreaList = new List<Area>();

            foreach (List<Vector3> areaVertices in areasList)
            {
                Area newArea = new Area();
                List<Edge> newEdges = areaVertices.Select(pos => new Edge(pos)).ToList();

                newArea.m_edges = newEdges;
                newArea.IslandNum = 262143;
                newArea.m_numEdges = newEdges.Count;
                newArea.m_areaUsageCount = 0;
                newArea.m_obCostMult = newArea.m_staticCostMult = 1;

                newArea.CalcBasisVert();
                newArea.m_pos = newArea.GetWeightedVertexCentre();
                newArea.CalcRadius();


                for (int i = 0; i < newEdges.Count; i++)
                {
                    Vector3 startPos = newEdges[i].Pos;
                    Vector3 endPos = newEdges[(i+1)%newEdges.Count].Pos;
                    ActualEdge realEdge = new ActualEdge(startPos, endPos, newArea, newEdges[i]);

                    if (realEdgeList.Contains(realEdge))
                    {
                        ActualEdge alternateEdge = realEdgeList[realEdgeList.IndexOf(realEdge)];
                        realEdgeList.Remove(alternateEdge);
                        usedEdgeList.Add(alternateEdge);

                        uint flags2Distance = (uint)(Vector3.Distance(alternateEdge.area.m_pos, newArea.m_pos) * Math.Floor(1000.0f / m_buildScale) + 1);
                        alternateEdge.edge.m_flags2 = flags2Distance;
                        newEdges[i].m_flags2 = flags2Distance;

                        alternateEdge.edge.adjArea = newArea;
                        newEdges[i].adjArea = alternateEdge.area;
                    }
                    else if (usedEdgeList.Contains(realEdge))
                    {
                        int existingIndex = usedEdgeList.IndexOf(realEdge);
                        ActualEdge alternateEdge = usedEdgeList[usedEdgeList.IndexOf(realEdge)];
                        throw new Exception("Multiple intersecting edges found on imported pathfinding mesh. Please don't do whatever the hell you did. Report me if you did nothing wrong");
                    }
                    else
                        realEdgeList.Add(realEdge);
                }
                newAreaList.Add(newArea);
            }
            m_areas = newAreaList;
        }


        public void UpdateAreaPos()
        {
            foreach (Area area in m_areas)
            {
                area.m_pos = area.GetWeightedVertexCentre();
                area.CalcRadius();
            }
            foreach (Area area in m_areas)
            {
                foreach (Edge edge in area.Edges.Where(edge => edge.adjArea != null))
                    edge.m_flags2 = (uint)(Vector3.Distance(edge.adjArea.m_pos, area.m_pos) * Math.Floor(1000.0f / m_buildScale)+1);
            }
        }

        public void RebuildKDTrees()
        {
            KDNode CreateNode(List<Area> areas)
            {
                if (areas.Count > 1)
                {
                    Dictionary<Axis, float> standardDeviations = areas.Select(area => area.CalcBBox()).ToList().GetBboxStandardDeviations();
                    Axis targAxis = standardDeviations.Aggregate((x, y) => x.Value > y.Value ? x : y).Key;

                    int splitValue = (int)Math.Floor((float)(areas.Count / 2));

                    areas = areas.OrderBy(area => area.CalcBBox().Center[(int)targAxis]).ToList();

                    List<Area> leftAreas = new List<Area>(areas).Take(splitValue).ToList();
                    List<Area> rightAreas = new List<Area>(areas).Skip(splitValue).ToList();

                    KDNode leftNode = CreateNode(leftAreas);
                    KDNode rightNode = CreateNode(rightAreas);

                    float dLeft = leftNode.GetNodeBoundingBox().Maximum[(int)targAxis];
                    float dRight = rightNode.GetNodeBoundingBox().Minimum[(int)targAxis];

                    return new KDNode(false, targAxis, leftNode, dLeft, rightNode, dRight);
                }

                return new KDNode(true, leafArea: areas[0]);
            }
            m_kDTreeData.m_rootKDNode = CreateNode(m_areas);
            m_kDTreeData.m_bBox = m_kDTreeData.m_rootKDNode.GetNodeBoundingBox();
        }
    }

    public class NavSet
    {
        public List<NavGraph> NavGraphs => m_graphs;

        public Endian m_endian;
        public uint m_version;
        private List<NavGraph> m_graphs;

        public NavSet(Endian inEndian = Endian.Big, uint inVersion = 43)
        {
            m_endian = inEndian;
            m_version = inVersion;
            m_graphs = new List<NavGraph>();
        }

        public NavSet(NativeReader reader, uint ptrSize)
        {
            // NavSetHeader
            uint endianFlag = reader.ReadUInt();
            if (endianFlag == uint.MaxValue)
            {
                m_endian = Endian.Big;
            }
            else if (endianFlag == uint.MinValue)
            {
                m_endian = Endian.Little;
            }
            else
            {
                throw new InvalidDataException("endian flag");
            }

            m_version = reader.ReadUInt(m_endian);
            int numGraphs = reader.ReadInt(m_endian); // number of NavGraphs
            //App.Logger.Log(string.Format("\tVersion: {0}", m_version.ToString()));
            m_graphs = new List<NavGraph>(numGraphs);
            for (int i = 0; i < numGraphs; i++)
            {
                m_graphs.Add(new NavGraph(reader, m_endian, ptrSize));
            }
        }

        public void Write(NativeWriter writer)
        {
            if (m_endian == Endian.Big)
            {
                writer.Write(uint.MaxValue);
            }
            else
            {
                writer.Write(uint.MinValue);
            }
            writer.Write(m_version, m_endian);
            writer.Write(m_graphs.Count, m_endian);
            foreach (NavGraph graph in m_graphs)
            {
                graph.Write(writer, m_endian);
            }
        }
    }

    public class NavMesh
    {
        public NavSet NavSet => m_navSet;
        public uint readCheckSum;
        private Endian m_endian;
        public uint m_version;
        private uint m_runtimeFlags;
        private uint m_constantFlags;

        private uint m_id;
        public uint m_pointerSize;
        private NavSet m_navSet;

        public NavMesh(Endian inEndian = Endian.Big, uint inVersion = 2)
        {
            m_endian = inEndian;
            m_version = inVersion;
            m_runtimeFlags = 0;
            m_constantFlags = 0;
            m_id = 0x10000;
            m_pointerSize = 1;
            m_navSet = new NavSet(inEndian);
        }

        public void Read(NativeReader reader)
        {
            // Header
            uint endianFlag = reader.ReadUInt();
            if (endianFlag == uint.MaxValue)
            {
                m_endian = Endian.Big;
            }
            else if (endianFlag == uint.MinValue)
            {
                m_endian = Endian.Little;
            }
            else
            {
                throw new InvalidDataException("endian flag");
            }

            m_version = reader.ReadUInt(m_endian);
            Debug.Assert(m_version == 2);

            uint imageSize = reader.ReadUInt(m_endian); // size of file without header
            readCheckSum = reader.ReadUInt(m_endian); // checksum of file without header
            m_runtimeFlags = reader.ReadUInt(m_endian);
            m_constantFlags = reader.ReadUInt(m_endian);

            // SectionHeader
            m_id = reader.ReadUInt(m_endian);
            uint size = reader.ReadUInt(m_endian);
            m_pointerSize = reader.ReadUInt(m_endian);

            m_navSet = new NavSet(reader, m_pointerSize);
            //App.Logger.Log(string.Format("\tEndian Flag: {0}", endianFlag.ToString()));
            //App.Logger.Log(string.Format("\tRuntime Flags: {0}", m_runtimeFlags.ToString()));
            //App.Logger.Log(string.Format("\tConstant Flags: {0}", m_constantFlags.ToString()));
            //App.Logger.Log(string.Format("\tId: {0}", m_id.ToString()));
            //App.Logger.Log(string.Format("\tPointer Size: {0}", m_pointerSize.ToString()));
        }

        public byte[] Write()
        {
            using (NativeWriter writer = new NativeWriter(new MemoryStream()))
            {
                if (m_endian == Endian.Big)
                {
                    writer.Write(uint.MaxValue);
                }
                else
                {
                    writer.Write(uint.MinValue);
                }
                writer.Write(m_version, m_endian);

                writer.Write(0xDEADBEEF, m_endian);
                writer.Write(0xDEADBEEF, m_endian);
                writer.Write(m_runtimeFlags, m_endian);
                writer.Write(m_constantFlags, m_endian);

                byte[] section = WriteSection();
                writer.Write(section);

                writer.Position = 8;
                writer.Write((uint)section.LongLength, m_endian);
                using (NativeReader reader = new NativeReader(new MemoryStream(section)))
                    writer.Write(CalculateChecksum(reader), m_endian);
                //writer.Write(CalcChecksum(section), m_endian);

                return writer.ToByteArray();
            }
        }

        public byte[] WriteSection()
        {

            using (NativeWriter writer = new NativeWriter(new MemoryStream()))
            {
                writer.Write(m_id, m_endian);
                writer.Write(0xDEADBEEF, m_endian);
                writer.Write(m_pointerSize, m_endian);

                m_navSet.Write(writer);

                writer.Position = 4;
                writer.Write((uint)(writer.Length - 3 * 4), m_endian);
                return writer.ToByteArray();
            }
        }

        private uint CalcChecksum(byte[] data)
        {
            uint size = (uint)data.Length;
            if (size % 4 != 0)
            {
                size -= size % 4;
            }

            if (size <= 0)
            {
                return 0;
            }

            uint checksum = 0;

            uint groupCount = size / 4;
            for (int i = 0; i < groupCount; i++)
            {
                //checksum += (uint)(data[i + 3] | data[i + 2] << 8 | data[i + 1] << 16 | data[i + 0] << 24);
                checksum += (uint)((data[i++] << 24) | (data[i++] << 16) | (data[i++] << 8) | (data[i++]));
            }

            readCheckSum = checksum;
            return checksum;
        }

        private uint CalculateChecksum(NativeReader reader)
        {
            uint size = (uint)reader.Length;
            if (size % 4 != 0)
            {
                size -= size % 4;
            }

            if (size <= 0)
            {
                return 0;
            }

            uint checksum = 0;

            uint groupCount = size / 4;
            reader.Position = 0;
            for (int i = 0; i < groupCount; i++)
            {
                checksum += reader.ReadUInt(Endian.Big);
            }

            readCheckSum = checksum;
            return checksum;
        }

        public void ImportMesh(string filePath)
        {
            using (StreamReader reader = new StreamReader(filePath))
            {
                List<List<Vector3>> faces = new List<List<Vector3>>();
                List<Vector3> vertices = new List<Vector3>();

                while (reader.BaseStream.Position < reader.BaseStream.Length)
                {
                    string line = reader.ReadLine();
                    string[] parts = line.Split(' ');

                    if (parts[0] == "v") // Vertex
                    {
                        float x = float.Parse(parts[1]);
                        float y = float.Parse(parts[2]);
                        float z = float.Parse(parts[3]);
                        vertices.Add(new Vector3(x, y, z));
                    }
                    else if (parts[0] == "f") // Face
                    {
                        var faceVertices = new List<Vector3>();
                        for (int i = 1; i < parts.Length; i++)
                        {
                            string[] vertexIndex = parts[i].Split('/');
                            int index = int.Parse(vertexIndex[0]) - 1; // -1 because OBJ indices are 1-based
                            faceVertices.Add(vertices[index]);
                        }
                        faces.Add(faceVertices);
                    }
                }
                NavSet.NavGraphs.ForEach(graph => graph.ImportAreas(faces));
                NavSet.NavGraphs.ForEach(graph => graph.RebuildKDTrees());
            }
        }

        public bool ImportMesh2(string filePath, FrostyTaskWindow task)
        {
            List<ImportVertex> importVertexs = new List<ImportVertex>();
            List<ImportEdge> importEdges = new List<ImportEdge>();
            List<ImportFace> importFaces = new List<ImportFace>();


            List<string> importLog = new List<string>();
            importLog.Add($"Imported {Path.GetFileNameWithoutExtension(filePath)}");

            int duplicateVertexCount = 0;
            int duplicateFaceCount = 0;
            List<ImportEdge> illegalEdges = new List<ImportEdge>();
            int vertexStartIndex = 0;
            int faceStartIndex = 0;

            int lineCount = 0;
            using (StreamReader reader = new StreamReader(filePath))
            {
                while (reader.ReadLine() != null)
                    lineCount++;
            }

            task.Update("Importing Object");

            using (StreamReader reader = new StreamReader(filePath))
            {
                string line;
                int idx = 0;
                while ((line = reader.ReadLine()) != null)
                {
                    idx++;
                    task.Update(progress: ((double)idx / (double)lineCount * (double)100));
                    if (line.StartsWith("v "))
                    {
                        if (vertexStartIndex == 0)
                            vertexStartIndex = idx;
                        string[] parts = line.Split(' ');
                        float x = float.Parse(parts[1]);
                        float y = float.Parse(parts[2]);
                        float z = float.Parse(parts[3]);
                        ImportVertex newVertex = new ImportVertex(new Vector3(x, y, z));
                        if (importVertexs.Contains(newVertex))
                        {
                            duplicateVertexCount++;
                            newVertex = importVertexs[importVertexs.IndexOf(newVertex)];
                        }
                        importVertexs.Add(newVertex);
                    }
                    else if (line.StartsWith("f "))
                    {
                        if (faceStartIndex == 0)
                            faceStartIndex = idx;
                        string[] parts = line.Split(' ');
                        List<ImportVertex> vertexSubList = new List<ImportVertex>();
                        for (int i = 1; i < parts.Length; i++)
                        {
                            string[] vertexIndices = parts[i].Split('/');
                            int vertexIndex = int.Parse(vertexIndices[0]) - 1; // OBJ indices are 1-based
                            ImportVertex vertexToImport = importVertexs[vertexIndex];
                            if (!vertexSubList.Contains(vertexToImport))
                                vertexSubList.Add(vertexToImport);
                        }
                        ImportFace newFace = new ImportFace(vertexSubList);
                        if (importFaces.Contains(newFace))
                        {
                            duplicateFaceCount++;
                            continue;
                        }
                        importFaces.Add(newFace);

                        for (int i = 0; i < vertexSubList.Count(); i++)
                        {
                            ImportEdge newEdge = new ImportEdge(vertexSubList[i], vertexSubList[(i + 1) % vertexSubList.Count()], newFace);
                            newEdge.PairedImportIndexs.Add(idx);
                            if (importEdges.Contains(newEdge))
                            {
                                newEdge = importEdges[importEdges.IndexOf(newEdge)];
                                newEdge.PairedImportFaces.Add(newFace);
                                newEdge.PairedImportIndexs.Add(idx);
                                if (newEdge.PairedImportFaces.Count == 3)
                                    illegalEdges.Add(newEdge);
                            }
                            else
                                importEdges.Add(newEdge);
                        }
                    }
                }
            }
            importLog.Add($"Imported {importVertexs.Count()} vertices");
            importLog.Add($"Imported {importEdges.Count()} edges ({importEdges.Where(edge => edge.PairedImportFaces.Count() > 1).Count()} adjecent)");
            importLog.Add($"Imported {importFaces.Count()} faces");

            task.Update("Compiling Navmesh");




            if (duplicateVertexCount != 0)
                importLog.Add($"Warning: {duplicateVertexCount} duplicate vertexs detected. Please merge your mesh vertices by distance");
            if (duplicateFaceCount != 0)
                importLog.Add($"Warning: {duplicateFaceCount} duplicate faces detected. Please merge your mesh faces");
            if (illegalEdges.Count() != 0)
            {
                importLog.Add($"ERROR: {illegalEdges.Count()} illegal adjacent edges detected. Please make sure your mesh edges are not shared between three or more faces. Import cancelled");
                foreach (ImportEdge edgeImport in illegalEdges)
                    importLog.Add($"ILLEGAL EDGE: {edgeImport.Vertex1.Location} - {edgeImport.Vertex2.Location} ({vertexStartIndex + importVertexs.IndexOf(edgeImport.Vertex1)} - {vertexStartIndex + importVertexs.IndexOf(edgeImport.Vertex2)}). Shared between {edgeImport.PairedImportFaces.Count()} faces in .obj lines:\t{string.Join("\t", edgeImport.PairedImportIndexs)}");
            }
            else
            {
                NavGraph graph = NavSet.NavGraphs[0];

                List<Area> newAreaList = new List<Area>();
                importEdges = importEdges.Where(edge => edge.PairedImportFaces.Count() > 1).ToList();

                foreach (ImportFace faceImport in importFaces)
                {
                    Area newArea = new Area();
                    List<Edge> newEdges = faceImport.Vertices.Select(vertex => new Edge(vertex.Location)).ToList();

                    newArea.m_edges = newEdges;
                    newArea.IslandNum = 262143;
                    newArea.m_numEdges = newEdges.Count;
                    newArea.m_areaUsageCount = 0;
                    newArea.m_obCostMult = newArea.m_staticCostMult = 1;

                    newArea.CalcBasisVert();
                    newArea.m_pos = newArea.GetWeightedVertexCentre();
                    newArea.CalcRadius();

                    for (int i = 0; i < newEdges.Count; i++)
                    {
                        ImportVertex startVertex = faceImport.Vertices[i];
                        ImportVertex endVertex = faceImport.Vertices[(i + 1) % newEdges.Count];
                        ImportEdge edgeImport = new ImportEdge(startVertex, endVertex, null);
                        if (importEdges.Contains(edgeImport))
                        {
                            edgeImport = importEdges[importEdges.IndexOf(edgeImport)];
                            switch(edgeImport.PairedRealAreas.Count())
                            {
                                case 0:
                                    edgeImport.PairedRealAreas.Add(newArea);
                                    edgeImport.PairedRealEdges.Add(newEdges[i]);
                                    break;
                                case 1:
                                    Area alternateArea = edgeImport.PairedRealAreas[0];
                                    Edge alternateEdge = edgeImport.PairedRealEdges[0];
                                    edgeImport.PairedRealAreas.Add(newArea);
                                    edgeImport.PairedRealEdges.Add(newEdges[i]);

                                    uint flags2Distance = (uint)(Vector3.Distance(alternateArea.m_pos, newArea.m_pos) * Math.Floor(1000.0f / graph.m_buildScale) + 1);
                                    alternateEdge.m_flags2 = flags2Distance;
                                    newEdges[i].m_flags2 = flags2Distance;

                                    alternateEdge.adjArea = newArea;
                                    newEdges[i].adjArea = alternateArea;
                                    break;
                                default:
                                    throw new Exception("MAJOR ERROR");
                            }
                        }
                    }
                    newAreaList.Add(newArea);
                }

                graph.m_areas = newAreaList;
                graph.RebuildKDTrees();
            }



            App.Logger.Log(string.Join("\r\n", importLog));

            return true;
        }
    }

    public class ImportVertex
    {
        public Vector3 Location;
        public ImportVertex(Vector3 location)
        {
            Location = location;
        }

        private const float epsilon = 0.0000000000001f; // Adjust this tolerance as needed

        public bool ApproximatelyEqual(ImportVertex altVertex)
        {
            return Math.Abs(Location.X - altVertex.Location.X) < epsilon &&
                   Math.Abs(Location.Y - altVertex.Location.Y) < epsilon &&
                   Math.Abs(Location.Z - altVertex.Location.Z) < epsilon;
        }

        public override bool Equals(object obj)
        {
            return ApproximatelyEqual((ImportVertex)obj);
        }
    }

    public class ImportEdge
    {
        public ImportVertex Vertex1;
        public ImportVertex Vertex2;
        public List<ImportFace> PairedImportFaces = new List<ImportFace>();
        public List<int> PairedImportIndexs = new List<int>();

        public List<Area> PairedRealAreas = new List<Area>();
        public List<Edge> PairedRealEdges = new List<Edge>();


        public override bool Equals(object obj)
        {
            ImportEdge altEdge = (ImportEdge)obj;
            return (Vertex1 == altEdge.Vertex1 && Vertex2 == altEdge.Vertex2) || (Vertex2 == altEdge.Vertex1 && Vertex1 == altEdge.Vertex2);
        }
        public ImportEdge(ImportVertex vertex1, ImportVertex vertex2, ImportFace srcFace)
        {
            Vertex1 = vertex1;
            Vertex2 = vertex2;
            PairedImportFaces = new List<ImportFace>() { srcFace };
        }
    }

    public class ImportFace
    {
        public List<ImportVertex> Vertices = new List<ImportVertex>();

        public override bool Equals(object obj)
        {
            ImportFace altFace = (ImportFace)obj;
            if (altFace.Vertices.Count() != Vertices.Count())
                return false;


            foreach (ImportVertex vertex in Vertices)
            {
                if (!altFace.Vertices.Contains(vertex))
                    return false;
            }
            return true;
        }
        public ImportFace(List<ImportVertex> vertices)
        {
            Vertices = vertices;
        }
    }
}
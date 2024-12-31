using FrostySdk.IO;
using SharpDX;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PathfindingPluginNamespace.NavMeshFormat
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

        public void Write(NativeWriter writer, Endian endian)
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

        public void Write(NativeWriter writer, Endian endian, uint navMeshStartOffset)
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
                edge.Write(writer, endian);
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
}

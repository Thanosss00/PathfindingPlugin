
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
using System.Collections;
using Frosty.Core.Windows;

namespace PathfindingPluginNamespace.NavMeshFormat
{

    #region NavMesh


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

#if SWBF2TEST
            //Match pAdjacentAreas to the Areas now that we have them all in memory
            Dictionary<uint, Area> pAdjAreaPositions = m_areas.ToDictionary(area => area.m_areaOffset, area => area);
            m_areas.ForEach(area => area.Edges.Where(edge => edge.pAdjArea != 0).ToList().ForEach(edge => edge.adjArea = pAdjAreaPositions[(uint)edge.pAdjArea]));
#endif

            Debug.Assert(reader.Position == end);

            //Fix up area pointers
            Dictionary<uint, Area> offsetsToAreas = m_areas.ToDictionary(area => area.m_areaOffset, area => area);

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

            long areaStart = writer.Position;
            for (int i = 0; i < m_areas.Count; i++)
            {
                m_areas[i].Write(writer, endian, (uint)startPos);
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

        //public bool ImportMesh2(string filePath, FrostyTaskWindow task)
        //{
        //    List<ImportVertex> importVertexs = new List<ImportVertex>();
        //    List<ImportEdge> importEdges = new List<ImportEdge>();
        //    List<ImportFace> importFaces = new List<ImportFace>();


        //    List<string> importLog = new List<string>();
        //    importLog.Add($"Imported {Path.GetFileNameWithoutExtension(filePath)}");

        //    int duplicateVertexCount = 0;
        //    int duplicateFaceCount = 0;
        //    List<ImportEdge> illegalEdges = new List<ImportEdge>();
        //    int vertexStartIndex = 0;
        //    int faceStartIndex = 0;

        //    int lineCount = 0;
        //    using (StreamReader reader = new StreamReader(filePath))
        //    {
        //        while (reader.ReadLine() != null)
        //            lineCount++;
        //    }

        //    task.Update("Importing Object");

        //    using (StreamReader reader = new StreamReader(filePath))
        //    {
        //        string line;
        //        int idx = 0;
        //        while ((line = reader.ReadLine()) != null)
        //        {
        //            idx++;
        //            task.Update(progress: ((double)idx / (double)lineCount * (double)100));
        //            if (line.StartsWith("v "))
        //            {
        //                if (vertexStartIndex == 0)
        //                    vertexStartIndex = idx;
        //                string[] parts = line.Split(' ');
        //                float x = float.Parse(parts[1]);
        //                float y = float.Parse(parts[2]);
        //                float z = float.Parse(parts[3]);
        //                ImportVertex newVertex = new ImportVertex(new Vector3(x, y, z));
        //                if (importVertexs.Contains(newVertex))
        //                {
        //                    duplicateVertexCount++;
        //                    newVertex = importVertexs[importVertexs.IndexOf(newVertex)];
        //                }
        //                importVertexs.Add(newVertex);
        //            }
        //            else if (line.StartsWith("f "))
        //            {
        //                if (faceStartIndex == 0)
        //                    faceStartIndex = idx;
        //                string[] parts = line.Split(' ');
        //                List<ImportVertex> vertexSubList = new List<ImportVertex>();
        //                for (int i = 1; i < parts.Length; i++)
        //                {
        //                    string[] vertexIndices = parts[i].Split('/');
        //                    int vertexIndex = int.Parse(vertexIndices[0]) - 1; // OBJ indices are 1-based
        //                    ImportVertex vertexToImport = importVertexs[vertexIndex];
        //                    if (!vertexSubList.Contains(vertexToImport))
        //                        vertexSubList.Add(vertexToImport);
        //                }
        //                ImportFace newFace = new ImportFace(vertexSubList);
        //                if (importFaces.Contains(newFace))
        //                {
        //                    duplicateFaceCount++;
        //                    continue;
        //                }
        //                importFaces.Add(newFace);

        //                for (int i = 0; i < vertexSubList.Count(); i++)
        //                {
        //                    ImportEdge newEdge = new ImportEdge(vertexSubList[i], vertexSubList[(i + 1) % vertexSubList.Count()], newFace);
        //                    newEdge.PairedImportIndexs.Add(idx);
        //                    if (importEdges.Contains(newEdge))
        //                    {
        //                        newEdge = importEdges[importEdges.IndexOf(newEdge)];
        //                        newEdge.PairedImportFaces.Add(newFace);
        //                        newEdge.PairedImportIndexs.Add(idx);
        //                        if (newEdge.PairedImportFaces.Count == 3)
        //                            illegalEdges.Add(newEdge);
        //                    }
        //                    else
        //                        importEdges.Add(newEdge);
        //                }
        //            }
        //        }
        //    }
        //    importLog.Add($"Imported {importVertexs.Count()} vertices");
        //    importLog.Add($"Imported {importEdges.Count()} edges ({importEdges.Where(edge => edge.PairedImportFaces.Count() > 1).Count()} adjecent)");
        //    importLog.Add($"Imported {importFaces.Count()} faces");

        //    task.Update("Compiling Navmesh");




        //    if (duplicateVertexCount != 0)
        //        importLog.Add($"Warning: {duplicateVertexCount} duplicate vertexs detected. Please merge your mesh vertices by distance");
        //    if (duplicateFaceCount != 0)
        //        importLog.Add($"Warning: {duplicateFaceCount} duplicate faces detected. Please merge your mesh faces");
        //    if (illegalEdges.Count() != 0)
        //    {
        //        importLog.Add($"ERROR: {illegalEdges.Count()} illegal adjacent edges detected. Please make sure your mesh edges are not shared between three or more faces. Import cancelled");
        //        foreach (ImportEdge edgeImport in illegalEdges)
        //            importLog.Add($"ILLEGAL EDGE: {edgeImport.Vertex1.Location} - {edgeImport.Vertex2.Location} ({vertexStartIndex + importVertexs.IndexOf(edgeImport.Vertex1)} - {vertexStartIndex + importVertexs.IndexOf(edgeImport.Vertex2)}). Shared between {edgeImport.PairedImportFaces.Count()} faces in .obj lines:\t{string.Join("\t", edgeImport.PairedImportIndexs)}");
        //    }
        //    else
        //    {
        //        NavGraph graph = NavSet.NavGraphs[0];

        //        List<Area> newAreaList = new List<Area>();
        //        importEdges = importEdges.Where(edge => edge.PairedImportFaces.Count() > 1).ToList();

        //        foreach (ImportFace faceImport in importFaces)
        //        {
        //            Area newArea = new Area();
        //            List<Edge> newEdges = faceImport.Vertices.Select(vertex => new Edge(vertex.Location)).ToList();

        //            newArea.m_edges = newEdges;
        //            newArea.IslandNum = 262143;
        //            newArea.m_numEdges = newEdges.Count;
        //            newArea.m_areaUsageCount = 0;
        //            newArea.m_obCostMult = newArea.m_staticCostMult = 1;

        //            newArea.CalcBasisVert();
        //            newArea.m_pos = newArea.GetWeightedVertexCentre();
        //            newArea.CalcRadius();

        //            for (int i = 0; i < newEdges.Count; i++)
        //            {
        //                ImportVertex startVertex = faceImport.Vertices[i];
        //                ImportVertex endVertex = faceImport.Vertices[(i + 1) % newEdges.Count];
        //                ImportEdge edgeImport = new ImportEdge(startVertex, endVertex, null);
        //                if (importEdges.Contains(edgeImport))
        //                {
        //                    edgeImport = importEdges[importEdges.IndexOf(edgeImport)];
        //                    switch(edgeImport.PairedRealAreas.Count())
        //                    {
        //                        case 0:
        //                            edgeImport.PairedRealAreas.Add(newArea);
        //                            edgeImport.PairedRealEdges.Add(newEdges[i]);
        //                            break;
        //                        case 1:
        //                            Area alternateArea = edgeImport.PairedRealAreas[0];
        //                            Edge alternateEdge = edgeImport.PairedRealEdges[0];
        //                            edgeImport.PairedRealAreas.Add(newArea);
        //                            edgeImport.PairedRealEdges.Add(newEdges[i]);

        //                            uint flags2Distance = (uint)(Vector3.Distance(alternateArea.m_pos, newArea.m_pos) * Math.Floor(1000.0f / graph.m_buildScale) + 1);
        //                            alternateEdge.m_flags2 = flags2Distance;
        //                            newEdges[i].m_flags2 = flags2Distance;

        //                            alternateEdge.adjArea = newArea;
        //                            newEdges[i].adjArea = alternateArea;
        //                            break;
        //                        default:
        //                            throw new Exception("MAJOR ERROR");
        //                    }
        //                }
        //            }
        //            newAreaList.Add(newArea);
        //        }

        //        graph.m_areas = newAreaList;
        //        graph.RebuildKDTrees();
        //    }



        //    App.Logger.Log(string.Join("\r\n", importLog));

        //    return true;
        //}

        public class Vector3Comparer : IEqualityComparer<Vector3>
        {
            private const float Tolerance = 0.0001f; // Optional: for floating-point precision

            public bool Equals(Vector3 v1, Vector3 v2)
            {
                return Math.Abs(v1.X - v2.X) < Tolerance &&
                       Math.Abs(v1.Y - v2.Y) < Tolerance &&
                       Math.Abs(v1.Z - v2.Z) < Tolerance;
            }

            public int GetHashCode(Vector3 v)
            {
                return v.X.GetHashCode() ^ v.Y.GetHashCode() ^ v.Z.GetHashCode();
            }
        }
        public class Edge3Comparer : IEqualityComparer<ImportEdge>
        {

            public bool Equals(ImportEdge x, ImportEdge y)
            {
                return x.VertexOrdered.Item1 == y.VertexOrdered.Item1 && x.VertexOrdered.Item2 == y.VertexOrdered.Item2;
            }

            public int GetHashCode(Vector3 v)
            {
                return v.X.GetHashCode() ^ v.Y.GetHashCode() ^ v.Z.GetHashCode();
            }

            public int GetHashCode(ImportEdge obj)
            {
                return GetHashCode(obj.VertexOrdered.Item1) * GetHashCode(obj.VertexOrdered.Item2);
            }
        }

        public bool ImportMesh3(string filePath, FrostyTaskWindow task)
        {
            List<ImportEdge> importEdges = new List<ImportEdge>();
            List<ImportFace> importFaces = new List<ImportFace>();

            // Create a new Stopwatch instance
            Stopwatch stopwatch = new Stopwatch();

            // Start the stopwatch
            stopwatch.Start();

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

            task.Update("Importing Object (Verts)");



            HashSet<Vector3> importVertexsHashset = new HashSet<Vector3>(new Vector3Comparer()) { };
            List<Vector3> importVertexsList = new List<Vector3>();
            HashSet<ImportEdge> importEdgeHashset = new HashSet<ImportEdge>(new Edge3Comparer());

            using (StreamReader reader = new StreamReader(filePath))
            {
                string line;
                int idx = 0;
                while ((line = reader.ReadLine()) != null)
                {
                    task.Update(progress: ((double)idx++ / (double)lineCount * (double)100));
                    if (line.StartsWith("v "))
                    {
                        if (vertexStartIndex == 0)
                            vertexStartIndex = idx;
                        string[] parts = line.Split(' ');
                        float x = float.Parse(parts[1]);
                        float y = float.Parse(parts[2]);
                        float z = float.Parse(parts[3]);

                        Vector3 vec = new Vector3(x, y, z);

                        //if (importVertexsHashset.Contains(vec))
                        //{
                        //    vec = importVertexsList[importVertexsList.IndexOf(vec)];
                        //}
                        //else
                        //    importVertexsHashset.Add(vec);
                        importVertexsList.Add(vec);

                    }
                    else if (line.StartsWith("f "))
                    {
                        if (faceStartIndex == 0)
                        {
                            task.Update("Importing Object (Faces)");
                            faceStartIndex = idx;
                        }
                        string[] parts = line.Split(' ');

                        List<Vector3> vertexSubList = new List<Vector3>();
                        for (int i = 1; i < parts.Length; i++)
                        {
                            string[] vertexIndices = parts[i].Split('/');
                            int vertexIndex = int.Parse(vertexIndices[0]) - 1; // OBJ indices are 1-based

                            Vector3 vec = importVertexsList[vertexIndex];
                            if (!vertexSubList.Contains(vec))
                                vertexSubList.Add(vec);
                        }

                        ImportFace newFace = new ImportFace(vertexSubList);
                        importFaces.Add(newFace);

                        for (int i = 0; i < vertexSubList.Count(); i++)
                        {
                            ImportEdge newEdge = new ImportEdge(vertexSubList[i], vertexSubList[(i + 1) % vertexSubList.Count()], newFace);
                            newEdge.PairedImportIndexs.Add(idx);
                            if (importEdgeHashset.Contains(newEdge))
                            {
                                if (importEdgeHashset.TryGetValue(newEdge, out newEdge))
                                {
                                    newEdge.PairedImportFaces.Add(newFace);
                                    newEdge.PairedImportIndexs.Add(idx);
                                    if (newEdge.PairedImportFaces.Count == 3)
                                        illegalEdges.Add(newEdge);
                                }
                                else
                                    throw new Exception();
                            }
                            else
                                importEdgeHashset.Add(newEdge);
                        }
                    }
                }
            }


            importLog.Add($"Imported {importVertexsList.Count()} vertices");
            importLog.Add($"Imported {importEdgeHashset.Count()} edges ({importEdgeHashset.Where(edge => edge.PairedImportFaces.Count() > 1).Count()} adjecent)");
            importLog.Add($"Imported {importFaces.Count()} faces");

            task.Update("Compiling Navmesh");



            bool imported = false;
            if (duplicateVertexCount != 0)
                importLog.Add($"Warning: {duplicateVertexCount} duplicate vertexs detected. Please merge your mesh vertices by distance");
            if (duplicateFaceCount != 0)
                importLog.Add($"Warning: {duplicateFaceCount} duplicate faces detected. Please merge your mesh faces");
            if (illegalEdges.Count() != 0)
            {
                importLog.Add($"ERROR: {illegalEdges.Count()} illegal adjacent edges detected. Please make sure your mesh edges are not shared between three or more faces. Import cancelled");
                foreach (ImportEdge edgeImport in illegalEdges)
                    importLog.Add($"ILLEGAL EDGE: {edgeImport.Vertex1} - {edgeImport.Vertex2} ({vertexStartIndex + importVertexsList.IndexOf(edgeImport.Vertex1)} - {vertexStartIndex + importVertexsList.IndexOf(edgeImport.Vertex2)}). Shared between {edgeImport.PairedImportFaces.Count()} faces in .obj lines:\t{string.Join("\t", edgeImport.PairedImportIndexs)}");
            }
            else
            {
                NavGraph graph = NavSet.NavGraphs[0];

                List<Area> newAreaList = new List<Area>();
                importEdges = importEdgeHashset.Where(edge => edge.PairedImportFaces.Count() > 1).ToList();

                foreach (ImportFace faceImport in importFaces)
                {
                    Area newArea = new Area();
                    List<Edge> newEdges = faceImport.Vertices.Select(vertex => new Edge(vertex)).ToList();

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
                        ImportEdge edgeImport = new ImportEdge(faceImport.Vertices[i], faceImport.Vertices[(i + 1) % newEdges.Count], null);
                        if (importEdgeHashset.Contains(edgeImport))
                        {
                            if (importEdgeHashset.TryGetValue(edgeImport, out edgeImport))
                            {
                                switch (edgeImport.PairedRealAreas.Count())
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
                            else
                                throw new Exception();
                        }
                    }
                    newAreaList.Add(newArea);
                }

                graph.m_areas = newAreaList;
                graph.RebuildKDTrees();
                imported = true;
            }


            stopwatch.Stop();
            importLog.Add($"Time taken: {stopwatch.Elapsed.TotalSeconds} seconds");

            App.Logger.Log(string.Join("\r\n", importLog));

            return imported;
        }
    }

#endregion

    #region Importing

    #endregion
}
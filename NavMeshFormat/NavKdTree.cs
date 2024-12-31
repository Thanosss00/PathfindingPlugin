using FrostySdk.IO;
using SharpDX;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;

namespace PathfindingPluginNamespace.NavMeshFormat
{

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
}

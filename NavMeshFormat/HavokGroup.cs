//using FrostySdk.IO;
//using FrostySdk.Managers;
//using FrostySdk.Resources;
//using FrostySdk;
//using System;
//using System.Collections.Generic;
//using System.IO;
//using System.Linq;
//using SharpDX;
//using PathfindingPluginNamespace.NavMeshFormat.Hkx;

//namespace PathfindingPluginNamespace.NavMeshFormat
//{
//    public struct Vec3
//    {
//        public float x, y, z;
//        internal float pad;
//    }
//    public struct Vec2
//    {
//        public float x, y;
//    }
//    public struct AxisAlignedBox2
//    {
//        public Vec2 min;
//        public Vec2 max;
//    }
//    public struct AxisAlignedBox
//    {
//        public Vec3 min, max;
//    }
//    public struct LinearTransform
//    {
//        public Vec3 right, up, forward, trans;
//    }
//    static class ReaderExtensions
//    {
//        public static string ReadTerminatedString(this NativeReader reader, byte terminate)
//        {
//            string result = "";
//            while (true)
//            {
//                char c = (char)reader.ReadByte();
//                if (c == terminate)
//                    return result;
//                if (c == 0x00)
//                    continue;
//                result += c;
//            }
//        }

//        public static Vec3 ReadVec3(this NativeReader reader)
//        {
//            Vec3 vec = new Vec3
//            {
//                x = reader.ReadFloat(),
//                y = reader.ReadFloat(),
//                z = reader.ReadFloat(),
//                pad = reader.ReadFloat() // padding
//            };

//            return vec;
//        }
//        public static Vec2 ReadVec2(this NativeReader reader)
//        {
//            Vec2 vec = new Vec2
//            {
//                x = reader.ReadFloat(),
//                y = reader.ReadFloat()
//            };
//            return vec;
//        }
//        public static AxisAlignedBox2 ReadAxisAlignedBox2(this NativeReader reader)
//        {
//            AxisAlignedBox2 aab = new AxisAlignedBox2
//            {
//                min = reader.ReadVec2(),
//                max = reader.ReadVec2()
//            };
//            return aab;
//        }
//        public static AxisAlignedBox ReadAxisAlignedBox(this NativeReader reader)
//        {
//            AxisAlignedBox aab = new AxisAlignedBox
//            {
//                min = reader.ReadVec3(),
//                max = reader.ReadVec3()
//            };
//            return aab;
//        }
//        public static LinearTransform ReadLinearTransform(this NativeReader reader)
//        {
//            LinearTransform lt = new LinearTransform
//            {
//                right = reader.ReadVec3(),
//                up = reader.ReadVec3(),
//                forward = reader.ReadVec3(),
//                trans = reader.ReadVec3()
//            };
//            return lt;
//        }
//    }
//    namespace Hkx
//    {
//        public class hkBaseClass
//        {
//            public long Offset;

//            public virtual void Serialize(NativeReader reader, HkxHeader header)
//            {
//            }
//        }

//        public class hkpStaticCompoundShape : hkBaseClass
//        {
//            public class hkpInstance
//            {
//                public Vector3 Translation { get; set; }
//                public Vector4 Rotation { get; set; }
//                public Vector3 Scale { get; set; }
//                public uint FilterInfo { get; set; }
//                public uint ChildFilterInfoMask { get; set; }
//                public uint UserData { get; set; }

//                public long DataOffset { get; set; }

//                public void Serialize(NativeReader reader)
//                {
//                    DataOffset = reader.Position;
//                    Translation = new Vector3(
//                        reader.ReadFloat(),
//                        reader.ReadFloat(),
//                        reader.ReadFloat()
//                    );
//                    reader.ReadFloat();

//                    Rotation = new Vector4(
//                        reader.ReadFloat(),
//                        reader.ReadFloat(),
//                        reader.ReadFloat(),
//                        reader.ReadFloat()
//                    );

//                    Scale = new Vector3(
//                        reader.ReadFloat(),
//                        reader.ReadFloat(),
//                        reader.ReadFloat()
//                    );
//                    reader.ReadFloat();

//                    reader.ReadUInt();
//                    FilterInfo = reader.ReadUInt();
//                    ChildFilterInfoMask = reader.ReadUInt();
//                    UserData = reader.ReadUInt();
//                }
//            }

//            public class hkpTreeNode
//            {
//                public List<int> XYZ { get; set; }
//                public int HiData { get; set; }
//                public int LoData { get; set; }
//            }

//            public class hkpDomain
//            {
//                public Vector4 Min { get; set; }
//                public Vector4 Max { get; set; }

//                public void Serialize(NativeReader reader)
//                {
//                    Min = new Vector4(
//                        reader.ReadFloat(),
//                        reader.ReadFloat(),
//                        reader.ReadFloat(),
//                        reader.ReadFloat()
//                        );
//                    Max = new Vector4(
//                        reader.ReadFloat(),
//                        reader.ReadFloat(),
//                        reader.ReadFloat(),
//                        reader.ReadFloat()
//                        );
//                }
//            }

//            public class hkpTree
//            {
//                public List<hkpTreeNode> Nodes { get; set; }
//                public hkpDomain Domain { get; set; }

//                public void Serialize(NativeReader reader)
//                {
//                    Nodes = new List<hkpTreeNode>();
//                    Domain = new hkpDomain();

//                    int NumTreeNodes = reader.ReadInt();
//                    reader.BaseStream.Seek(8, SeekOrigin.Current);

//                    Domain.Serialize(reader);
//                }
//            }

//            public byte DispatchType { get; set; }
//            public byte BitsPerKey { get; set; }
//            public byte ShapeInfoCodecType { get; set; }
//            public uint UserData { get; set; }
//            public byte BvTreeType { get; set; }
//            public byte NumBitsForChildShapeKey { get; set; }
//            public List<hkpInstance> Instances { get; set; }
//            public hkpTree Tree { get; set; }

//            public hkpStaticCompoundShape()
//            {
//            }

//            public override void Serialize(NativeReader reader, HkxHeader header)
//            {
//                reader.BaseStream.Seek(9, SeekOrigin.Current);
//                DispatchType = reader.ReadByte();
//                BitsPerKey = reader.ReadByte();
//                ShapeInfoCodecType = reader.ReadByte();
//                UserData = reader.ReadUInt();
//                BvTreeType = reader.ReadByte();
//                reader.BaseStream.Seek(7, SeekOrigin.Current);
//                NumBitsForChildShapeKey = reader.ReadByte();
//                reader.BaseStream.Seek(11, SeekOrigin.Current);
//                int NumInstances = reader.ReadInt();
//                reader.BaseStream.Seek(28, SeekOrigin.Current);

//                Tree = new hkpTree();
//                Tree.Serialize(reader);

//                reader.BaseStream.Seek(16, SeekOrigin.Current);
//                Instances = new List<hkpInstance>();

//                for (int i = 0; i < NumInstances; i++)
//                {
//                    hkpInstance CurInstance = new hkpInstance();
//                    CurInstance.Serialize(reader);

//                    Instances.Add(CurInstance);
//                }
//            }
//        }

//        public class hknpShape : hkBaseClass
//        {
//            public int unknown;
//            public hkRefCountedProperties Properties;

//            public override void Serialize(NativeReader reader, HkxHeader header)
//            {
//                reader.Position += 0x11;
//                unknown = reader.ReadByte();
//                reader.Position += 0x0E;
//                Properties = header.ReadObject(reader) as hkRefCountedProperties;
//            }
//        }

//        public class hknpCapsuleShape : hknpShape
//        {
//        }
//        public class hknpConvexPolytopeShape : hknpShape
//        {
//            public List<Vector4> Vertices = new List<Vector4>();
//            public List<Vector4> Planes = new List<Vector4>();
//            public List<byte[]> Faces = new List<byte[]>();
//            public List<byte> Indices = new List<byte>();

//            public override void Serialize(NativeReader reader, HkxHeader header)
//            {
//                base.Serialize(reader, header);
//                reader.Position += 0x08;

//                int numVertices = header.BeginRelArrayRead(reader);
//                for (int i = 0; i < numVertices; i++)
//                {
//                    Vertices.Add(new Vector4(
//                        reader.ReadFloat(),
//                        reader.ReadFloat(),
//                        reader.ReadFloat(),
//                        reader.ReadFloat()
//                        ));
//                }
//                header.EndRelArrayRead(reader);

//                reader.Position += 0x0c;

//                int numPlanes = header.BeginRelArrayRead(reader);
//                for (int i = 0; i < numPlanes; i++)
//                {
//                    Planes.Add(new Vector4(
//                        reader.ReadFloat(),
//                        reader.ReadFloat(),
//                        reader.ReadFloat(),
//                        reader.ReadFloat()
//                        ));
//                }
//                header.EndRelArrayRead(reader);

//                int numFaces = header.BeginRelArrayRead(reader);
//                for (int i = 0; i < numFaces; i++)
//                {
//                    Faces.Add(new byte[]
//                    {
//                        reader.ReadByte(),
//                        reader.ReadByte(),
//                        reader.ReadByte(),
//                        reader.ReadByte()
//                    });
//                }
//                header.EndRelArrayRead(reader);

//                int numIndices = header.BeginRelArrayRead(reader);
//                for (int i = 0; i < numIndices; i++)
//                {
//                    Indices.Add(reader.ReadByte());
//                }
//                header.EndRelArrayRead(reader);
//            }
//        }
//        public class hknpSphereShape : hknpShape
//        {
//        }
//        public class hknpCompressedMeshShapeData : hkBaseClass
//        {
//        }
//        public class hknpCompressedMeshShape : hknpShape
//        {
//        }

//        public class hknpStaticCompoundShape : hknpShape
//        {
//            public class hknpInstance
//            {
//                public Matrix Transform;
//                public Matrix Rotation;
//                public Vector3 Translation;
//                public Vector3 Scale;
//                public float Test;
//                public hkBaseClass shape;
//                //public ushort shapeTag;
//                //public ushort destructionTag;
//                public uint[] unknowns = new uint[10];
//                public long DataOffset { get; set; }

//                public uint tmp1;
//                public uint tmp2;
//                public uint tmp3;
//                public uint tmp4;
//                public uint tmp5;

//                public void Serialize(NativeReader reader, HkxHeader header)
//                {
//                    DataOffset = reader.Position;

//                    Matrix m = new Matrix();
//                    m.M11 = reader.ReadFloat(); m.M12 = reader.ReadFloat(); m.M13 = reader.ReadFloat(); tmp1 = reader.ReadUInt();
//                    m.M21 = reader.ReadFloat(); m.M22 = reader.ReadFloat(); m.M23 = reader.ReadFloat(); tmp2 = reader.ReadUInt();
//                    m.M31 = reader.ReadFloat(); m.M32 = reader.ReadFloat(); m.M33 = reader.ReadFloat(); tmp3 = reader.ReadUInt();
//                    m.M41 = reader.ReadFloat(); m.M42 = reader.ReadFloat(); m.M43 = reader.ReadFloat(); tmp4 = reader.ReadUInt();
//                    Transform = m;
//                    Rotation = m;//Quaternion.RotationMatrix(m);

//                    //Translation = new Vector3(reader.ReadFloat(), reader.ReadFloat(), reader.ReadFloat());
//                    //tmp4 = reader.ReadFloat();

//                    Scale = new Vector3(reader.ReadFloat(), reader.ReadFloat(), reader.ReadFloat());
//                    tmp5 = reader.ReadUInt();

//                    shape = header.ReadObject(reader);
//                    //shapeTag = reader.ReadUShort();
//                    //destructionTag = reader.ReadUShort();

//                    for (int i = 0; i < 10; i++)
//                        unknowns[i] = reader.ReadUInt();
//                }
//            }

//            public List<hknpInstance> Instances = new List<hknpInstance>();
//            public Vector4 Unknown1;
//            public Vector4 Unknown2;
//            public hknpStaticCompoundShapeData ShapeData;

//            public hknpStaticCompoundShape()
//            {
//            }

//            public override void Serialize(NativeReader reader, HkxHeader header)
//            {
//                base.Serialize(reader, header);

//                reader.Position += 0x38;
//                long arrayOffset = header.ReadArray(reader);
//                int numInstances = reader.ReadInt();

//                reader.Position += 0x14;
//                Unknown1 = new Vector4(
//                    reader.ReadFloat(),
//                    reader.ReadFloat(),
//                    reader.ReadFloat(),
//                    reader.ReadFloat()
//                    );
//                Unknown2 = new Vector4(
//                    reader.ReadFloat(),
//                    reader.ReadFloat(),
//                    reader.ReadFloat(),
//                    reader.ReadFloat()
//                    );

//                reader.Position += 0x20;
//                ShapeData = header.ReadObject(reader) as hknpStaticCompoundShapeData;

//                reader.Position = arrayOffset;
//                for (int i = 0; i < numInstances; i++)
//                {
//                    hknpInstance inst = new hknpInstance();
//                    inst.Serialize(reader, header);

//                    Instances.Add(inst);
//                }
//            }
//        }

//        public class hknpStaticCompoundShapeData : hkBaseClass
//        {
//            public class TreeNode
//            {
//                public ushort Index;
//                public byte X;
//                public byte Y;
//                public byte Z;

//                public bool HasChildren;
//                public List<TreeNode> Children = new List<TreeNode>();

//                public TreeNode(byte[] data)
//                {
//                    X = data[0];
//                    Y = data[1];
//                    Z = data[2];
//                    HasChildren = data[3] != 0;
//                    Index = BitConverter.ToUInt16(data, 4);
//                }
//            }

//            public Vector4 Unknown1;
//            public Vector4 Unknown2;
//            public List<byte[]> Unknowns = new List<byte[]>();
//            public long ArrayOffset;
//            public TreeNode RootNode;

//            public override void Serialize(NativeReader reader, HkxHeader header)
//            {
//                base.Serialize(reader, header);
//                reader.Position += 0x10;

//                ArrayOffset = header.ReadArray(reader);
//                int numItems = reader.ReadInt();
//                reader.Position += 4;

//                Unknown1 = new Vector4(
//                    reader.ReadFloat(),
//                    reader.ReadFloat(),
//                    reader.ReadFloat(),
//                    reader.ReadFloat()
//                    );
//                Unknown2 = new Vector4(
//                    reader.ReadFloat(),
//                    reader.ReadFloat(),
//                    reader.ReadFloat(),
//                    reader.ReadFloat()
//                    );

//                reader.Position = ArrayOffset;
//                for (int i = 0; i < numItems; i++)
//                {
//                    Unknowns.Add(reader.ReadBytes(6));
//                }
//            }
//        }

//        public class hkRefCountedProperties : hkBaseClass
//        {
//            public List<hkBaseClass> Properties = new List<hkBaseClass>();

//            public override void Serialize(NativeReader reader, HkxHeader header)
//            {
//                base.Serialize(reader, header);

//                long arrayOffset = header.ReadArray(reader);
//                int numItems = reader.ReadInt();

//                reader.Position = arrayOffset;
//                for (int i = 0; i < numItems; i++)
//                {
//                    Properties.Add(header.ReadObject(reader));
//                }
//            }
//        }

//        public class hknpShapeMassProperties : hkBaseClass
//        {
//            public Vector4 Unknown1;
//            public Vector4 Unknown2;

//            public override void Serialize(NativeReader reader, HkxHeader header)
//            {
//                base.Serialize(reader, header);
//                reader.Position += 0x10;

//                Unknown1 = new Vector4(
//                    reader.ReadFloat(),
//                    reader.ReadFloat(),
//                    reader.ReadFloat(),
//                    reader.ReadFloat()
//                    );
//                Unknown2 = new Vector4(
//                    reader.ReadFloat(),
//                    reader.ReadFloat(),
//                    reader.ReadFloat(),
//                    reader.ReadFloat()
//                    );
//            }
//        }

//        public class HavokPhysicsContainer : hkBaseClass
//        {
//            public List<hkBaseClass> Objects = new List<hkBaseClass>();

//            public override void Serialize(NativeReader reader, HkxHeader header)
//            {
//                base.Serialize(reader, header);
//                reader.Position += 0x10;

//                long arrayOffset = header.ReadArray(reader);
//                int numItems = reader.ReadInt();

//                reader.Position = arrayOffset;
//                for (int i = 0; i < numItems; i++)
//                {
//                    Objects.Add(header.ReadObject(reader));
//                }
//            }
//        }

//        //public class hkRootLevelContainer : hkBaseClass
//        //{
//        //}
//    }

//    public class HkxHeader
//    {
//        public uint StartOffset;
//        public uint Magic1;
//        public uint Magic2;
//        public uint UserTag;
//        public uint FileVersion;
//        public uint LayoutRules;
//        public uint NumSections;
//        public uint ContentsSectionIndex;
//        public uint ContentsSectionOffset;
//        public uint ContentsClassNameSectionIndex;
//        public uint ContentsClassNameSectionOffset;
//        public String ContentsVersion;
//        public uint Flags;
//        public uint Padding;
//        public int Bits;

//        public Dictionary<long, long> ArrayOffsets = new Dictionary<long, long>();
//        public Dictionary<long, Hkx.hkBaseClass> ObjectOffsets = new Dictionary<long, Hkx.hkBaseClass>();

//        private List<long> stackOffsets = new List<long>();

//        public bool IsValid() { return (Magic1 == 0x57e0e057 && Magic2 == 0x10c0c010); }

//        public void Serialize(NativeReader reader, int bits)
//        {
//            Bits = bits;
//            Magic1 = reader.ReadUInt();
//            if (Magic1 != 0x57e0e057)
//            {
//                do
//                {
//                    reader.BaseStream.Seek(-3, SeekOrigin.Current);
//                    Magic1 = reader.ReadUInt();
//                }
//                while (Magic1 != 0x57e0e057);
//            }

//            StartOffset = (uint)reader.BaseStream.Position - 4;
//            Magic2 = reader.ReadUInt();
//            if (Magic2 == 0x10c0c010)
//            {
//                UserTag = reader.ReadUInt();
//                FileVersion = reader.ReadUInt();
//                LayoutRules = reader.ReadUInt();
//                NumSections = reader.ReadUInt();
//                ContentsSectionIndex = reader.ReadUInt();
//                ContentsSectionOffset = reader.ReadUInt();
//                ContentsClassNameSectionIndex = reader.ReadUInt();
//                ContentsClassNameSectionOffset = reader.ReadUInt();
//                ContentsVersion = reader.ReadTerminatedString(0xff);
//                Flags = reader.ReadUInt();
//                Padding = reader.ReadUInt();
//            }
//        }

//        public Hkx.hkBaseClass ReadObject(NativeReader reader)
//        {
//            reader.ReadInt();
//            if (Bits == 64)
//                reader.ReadInt();

//            if (!ObjectOffsets.ContainsKey(reader.Position - (Bits == 64 ? 8 : 4)))
//                return null;
//            return ObjectOffsets[reader.Position - (Bits == 64 ? 8 : 4)];
//        }

//        public long ReadArray(NativeReader reader)
//        {
//            long arrayOffset = ArrayOffsets[reader.Position];
//            reader.ReadInt();
//            if (Bits == 64)
//                reader.ReadInt();

//            return arrayOffset;
//        }

//        public int BeginRelArrayRead(NativeReader reader)
//        {
//            ushort numEntries = reader.ReadUShort();
//            ushort offset = reader.ReadUShort();

//            stackOffsets.Add(reader.Position);
//            reader.Position += (offset - 4);

//            return numEntries;
//        }

//        public void EndRelArrayRead(NativeReader reader)
//        {
//            reader.Position = stackOffsets[stackOffsets.Count - 1];
//            stackOffsets.RemoveAt(stackOffsets.Count - 1);
//        }
//    }

//    class HkxInstance
//    {
//        public class HkxClassDescriptor
//        {
//            public uint Signature;
//            public byte Version;
//            public String Name;

//            public HkxClassDescriptor()
//            {
//            }

//            public void Serialize(NativeReader reader)
//            {
//                Signature = reader.ReadUInt();
//                Version = reader.ReadByte();
//                Name = reader.ReadNullTerminatedString();
//            }
//        }

//        public HkxHeader Header { get; set; }
//        public List<Hkx.hkBaseClass> Objects => objList.Values.ToList();

//        public int LocalFixupSize;
//        public int GlobalFixupSize;
//        public int AbsoluteDataStart;

//        int virtualFixupsOffset;
//        public int endOffset;

//        Dictionary<ulong, HkxClassDescriptor> Classes = new Dictionary<ulong, HkxClassDescriptor>();
//        Dictionary<long, Hkx.hkBaseClass> objList = new Dictionary<long, Hkx.hkBaseClass>();

//        public void Serialize(NativeReader reader, int bits)
//        {
//            Header = new HkxHeader();
//            Header.Serialize(reader, bits);

//            int ClassSectionOffset = 0;
//            int ClassSectionSize = 0;
//            int TypesSectionOffset = 0;
//            int exportsOffset = 0;
//            int importsOffset = 0;
//            int CurrentSection = 0;

//            while (CurrentSection < Header.NumSections)
//            {
//                String BlockType = reader.ReadTerminatedString(0xff);
//                if (BlockType.Contains("__classnames__"))
//                {
//                    ClassSectionOffset = reader.ReadInt();
//                    reader.ReadLong();
//                    ClassSectionSize = reader.ReadInt();
//                    reader.BaseStream.Seek(12, SeekOrigin.Current);
//                    CurrentSection++;
//                }
//                else if (BlockType.Contains("__types__"))
//                {
//                    TypesSectionOffset = reader.ReadInt();
//                    reader.BaseStream.Seek(24, SeekOrigin.Current);
//                    CurrentSection++;
//                }
//                else if (BlockType.Contains("__data__"))
//                {
//                    AbsoluteDataStart = reader.ReadInt();
//                    LocalFixupSize = reader.ReadInt();
//                    GlobalFixupSize = reader.ReadInt();
//                    virtualFixupsOffset = reader.ReadInt();
//                    exportsOffset = reader.ReadInt();
//                    importsOffset = reader.ReadInt();
//                    endOffset = reader.ReadInt();
//                    CurrentSection++;
//                }
//            }

//            reader.Position = Header.StartOffset + ClassSectionOffset;
//            while (reader.BaseStream.Position < (Header.StartOffset + ClassSectionOffset + ClassSectionSize))
//            {
//                ulong ClassOffset = (ulong)(reader.BaseStream.Position - (Header.StartOffset + ClassSectionOffset));
//                HkxClassDescriptor Class = new HkxClassDescriptor();
//                Class.Serialize(reader);

//                Classes.Add(ClassOffset + 5, Class);
//            }

//            reader.Position = Header.StartOffset + AbsoluteDataStart + virtualFixupsOffset;

//            int TotalSize = (int)Header.StartOffset + AbsoluteDataStart + endOffset;

//            while (reader.BaseStream.Position < TotalSize)
//            {
//                long DataOffset = reader.ReadLong();
//                int ClassType = reader.ReadInt();

//                if (ClassType != -1 && reader.BaseStream.Position < TotalSize)
//                {
//                    HkxClassDescriptor CurrentClassDescriptor = Classes[(ulong)ClassType];
//                    Type type = Type.GetType("SublevelCompleter.Hkx." + CurrentClassDescriptor.Name);
//                    if (type != null)
//                    {
//                        Hkx.hkBaseClass BaseClass = (Hkx.hkBaseClass)Activator.CreateInstance(type);
//                        BaseClass.Offset = Header.StartOffset + AbsoluteDataStart + DataOffset;
//                        objList.Add(BaseClass.Offset, BaseClass);
//                    }
//                    //else if (CurrentClassDescriptor.Name != "hkRootLevelContainer")
//                    //    App.Logger.LogError($"Could not find type: {CurrentClassDescriptor.Name}");
//                }
//            }

//            reader.Position = Header.StartOffset + AbsoluteDataStart + endOffset;
//        }

//        public void ReadObjects(NativeReader reader)
//        {
//            foreach (long offset in objList.Keys)
//            {
//                Hkx.hkBaseClass value = objList[offset];
//                if (value != null)
//                {
//                    reader.Position = offset;
//                    value.Serialize(reader, Header);
//                }
//            }
//        }

//        public Hkx.hkBaseClass GetObject(long offset)
//        {
//            if (!objList.ContainsKey(offset))
//                return null;
//            return objList[offset];
//        }
//    }
//    public class HavokPhysicsData : Resource
//    {

//        public Hkx.hknpStaticCompoundShape RootShape => (inst64.Objects[0] as Hkx.HavokPhysicsContainer).Objects[0] as Hkx.hknpStaticCompoundShape;

//        private int partCount;
//        private List<Vec3> partTranslations = new List<Vec3>();
//        private List<AxisAlignedBox> localAabbs = new List<AxisAlignedBox>();
//        private List<byte> materialIndices = new List<byte>();
//        private List<uint> materialFlagsAndIndices = new List<uint>();
//        private List<ushort> unknownIndices = new List<ushort>();
//        private byte materialCountUsed;
//        private byte highestMaterialIndex;

//        private HkxInstance inst32;
//        private HkxInstance inst64;

//        private byte[] resData;
//        private ResAssetEntry resEntry;

//        public override void Read(NativeReader reader, AssetManager am, ResAssetEntry entry, ModifiedResource inModifiedData)
//        {
//            base.Read(reader, am, entry, inModifiedData);

//            resData = reader.ReadToEnd();
//            resEntry = entry;

//            reader.Position = 0;

//            {
//                partCount = reader.ReadInt();

//                int partTranslationsCount = reader.ReadInt();
//                reader.ReadLong();
//                int localAabbsCount = reader.ReadInt();
//                reader.ReadLong();
//                int materialIndicesCount = reader.ReadInt();
//                reader.ReadLong();
//                int materialFlagsAndIndicesCount = reader.ReadInt();
//                reader.ReadLong();

//                int unknownCount = 0;
//                if (ProfilesLibrary.DataVersion != 20141118 && ProfilesLibrary.DataVersion != 20141117)
//                {
//                    unknownCount = reader.ReadInt();
//                    reader.ReadLong();
//                }

//                materialCountUsed = reader.ReadByte();
//                highestMaterialIndex = reader.ReadByte();
//                reader.ReadBytes(2);
//                reader.Pad(16);

//                for (int i = 0; i < partTranslationsCount; i++)
//                    partTranslations.Add(reader.ReadVec3());
//                reader.Pad(16);
//                for (int i = 0; i < localAabbsCount; i++)
//                    localAabbs.Add(reader.ReadAxisAlignedBox());
//                reader.Pad(16);
//                for (int i = 0; i < materialIndicesCount; i++)
//                    materialIndices.Add(reader.ReadByte());
//                reader.Pad(16);
//                for (int i = 0; i < materialFlagsAndIndicesCount; i++)
//                    materialFlagsAndIndices.Add(reader.ReadUInt());
//                reader.Pad(16);

//                if (ProfilesLibrary.DataVersion != 20141118 && ProfilesLibrary.DataVersion != 20141117)
//                {
//                    for (int i = 0; i < unknownCount; i++)
//                        unknownIndices.Add(reader.ReadUShort());
//                    reader.Pad(16);
//                }
//            }

//            inst32 = new HkxInstance();
//            inst32.Serialize(reader, 32);

//            if (ProfilesLibrary.DataVersion != 20140225)
//            {
//                inst64 = new HkxInstance();
//                inst64.Serialize(reader, 64);
//            }

//            int fixupSize32 = reader.ReadInt();
//            int fixupSize64 = reader.ReadInt();

//            long pos = reader.Position;
//            long fileOffset = inst32.Header.StartOffset + inst32.AbsoluteDataStart;

//            while (reader.Position < (pos + inst32.GlobalFixupSize))
//            {
//                int offset = reader.ReadInt();
//                int objOffset = reader.ReadInt();

//                if (offset != -1)
//                    inst32.Header.ArrayOffsets.Add(fileOffset + offset, fileOffset + objOffset);
//            }
//            while (reader.Position < (pos + inst32.LocalFixupSize - inst32.GlobalFixupSize))
//            {
//                int offset = reader.ReadInt();
//                int unknown = reader.ReadInt();
//                int objOffset = reader.ReadInt();

//                inst32.Header.ObjectOffsets.Add(fileOffset + offset, inst32.GetObject(fileOffset + objOffset));
//            }

//            reader.Position = (pos + fixupSize32);
//            pos = reader.Position;

//            fileOffset = inst64.Header.StartOffset + inst64.AbsoluteDataStart;

//            while (reader.Position < (pos + inst64.GlobalFixupSize))
//            {
//                int offset = reader.ReadInt();
//                int objOffset = reader.ReadInt();

//                if (offset != -1)
//                    inst64.Header.ArrayOffsets.Add(fileOffset + offset, fileOffset + objOffset);
//            }
//            pos = reader.Position;
//            while (reader.Position < (pos + (inst64.LocalFixupSize - inst64.GlobalFixupSize)))
//            {
//                int offset = reader.ReadInt();
//                int unknown = reader.ReadInt();
//                int objOffset = reader.ReadInt();

//                inst64.Header.ObjectOffsets.Add(fileOffset + offset, inst64.GetObject(fileOffset + objOffset));
//            }

//            //inst32.ReadObjects(reader);
//            inst64.ReadObjects(reader);
//        }


//        public Matrix GetTransform(int index, string name)
//        {
//            string name2 = name + "";
//            Matrix outTransform;;

//            Matrix preScale = Matrix.Identity;
//            //if (RootShape.Instances.Count() <= index)
//            //    return new Matrix();
//            hknpStaticCompoundShape.hknpInstance instance = RootShape.Instances[(int)index];
//            hknpShape shape = instance.shape as Hkx.hknpShape;

//            if (shape != null && (shape.unknown & 0x10) != 0)
//            {
//                preScale = Matrix.Scaling(-1, 1, 1);
//            }

//            return
//                preScale *
//                Matrix.Scaling(instance.Scale) *
//                instance.Transform;
//            //instance.Rotation * 
//            //Matrix.Translation(instance.Translation);
//        }

//        public string GetPhysicsShapeType(int index)
//        {
//            hknpStaticCompoundShape.hknpInstance instance = RootShape.Instances[index];
//            return instance.shape.GetType().Name;
//        }
//    }
//}

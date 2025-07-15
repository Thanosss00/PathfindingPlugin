using Frosty.Core;
using FrostySdk;
using FrostySdk.IO;
using FrostySdk.Managers;
using SharpDX;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Xsl;
using System.Xml;
using FrostySdk.Ebx;
using System.Xml.Linq;
using System.Diagnostics;
using PathfindingPluginNamespace;
using System.Collections;
using Frosty.Core.Windows;
using Frosty.Controls;
using static FrostySdk.GeometryDeclarationDesc;
using System.Windows.Shapes;
using Stream = System.IO.Stream;

namespace PathfindingPluginNamespace.NavMeshFormat
{
    public class NavMeshAssetDefinition : AssetDefinition
    {
        public override void GetSupportedExportTypes(List<AssetExportType> exportTypes)
        {
            exportTypes.Add(new AssetExportType("obj", "Wavefront OBJ"));
            base.GetSupportedExportTypes(exportTypes);
        }

        public override bool Export(EbxAssetEntry entry, string path, string filterType)
        {
            if (!base.Export(entry, path, filterType))
            {
                if (filterType == "obj")
                {
                    return NavMeshExporter.Export(entry, path);
                }
            }
            return false;
        }

        public override void GetSupportedImportTypes(List<AssetImportType> importTypes)
        {
            importTypes.Add(new AssetImportType("obj", "Wavefront OBJ"));
            base.GetSupportedImportTypes(importTypes);
        }

        public override bool Import(EbxAssetEntry entry, string path, AssetImportType filterType)
        {
            if (!base.Import(entry, path, filterType))
            {
                if (filterType.Extension == "obj")
                    return NavMeshImporter.Import(entry, path);
            }
            return false;
        }
    }

    public static class NavMeshExporter
    {
        public static bool Export(EbxAssetEntry entry, string path, bool showTaskWindow = true)
        {
            if (entry.Type == "PathfindingBlobAsset")
            {
                EbxAsset asset = App.AssetManager.GetEbx(entry);
                dynamic root = asset.RootObject;


                if (ProfilesLibrary.IsLoaded(ProfileVersion.StarWarsBattlefrontII))
                {
                    NavMesh navMesh = new NavMesh();
                    ChunkAssetEntry blob = App.AssetManager.GetChunkEntry(root.Blob.BlobId);
                    Stream stream = App.AssetManager.GetChunk(blob);

                    if (showTaskWindow)
                    {
                        FrostyTaskWindow.Show("Exporting NavMesh", "", (task) =>
                        {
                            ExportSwbf2PathfindingMesh(stream, path, navMesh);
                        });
                    }
                    else
                        ExportSwbf2PathfindingMesh(stream, path, navMesh);
                }
                else //SWBF2015
                {
                    for (int i = 0; i < root.Blobs.Count; i++)
                    {
                        ChunkAssetEntry blob = App.AssetManager.GetChunkEntry(root.Blobs[i].BlobId);
                        long start = 0;
                        for (int i2 = 0; i2 < root.Blobs[i].ChunkSizes.Count; i2++)
                        {
                            NavMesh navMesh = new NavMesh();
                            Stream stream = App.AssetManager.GetChunk(blob);
                            using (NativeReader reader = new NativeReader(stream))
                            {
                                reader.BaseStream.Position = start;
                                navMesh.Read(reader);
                            }
                            string tempPath = path.Replace(".obj", string.Format("_{0}_{1}.obj", (i + 1).ToString().PadLeft(2, '0'), (i2 + 1).ToString().PadLeft(2, '0')));

                            using (NativeWriter writer = new NativeWriter(new FileStream(tempPath, FileMode.Create, FileAccess.Write)))
                            {
                                List<string> faces = new List<string>();
                                int index = 1;
                                foreach (Area area in navMesh.NavSet.NavGraphs[0].Areas)
                                {
                                    string l = "f";
                                    foreach (Edge edge in area.Edges)
                                    {
                                        l += $" {index++}";
                                        writer.WriteLine($"v {edge.Pos.X} {edge.Pos.Y} {edge.Pos.Z}");
                                    }
                                    faces.Add(l);
                                }

                                foreach (string face in faces)
                                {
                                    writer.WriteLine(face);
                                }
                            }

                            start += root.Blobs[i].ChunkSizes[i2];
                        }
                    }
                }
                    
            }
            else if (entry.Type == "PathfindingRuntimeResourceAsset")
            {
                EbxAsset asset = App.AssetManager.GetEbx(entry);
                dynamic root = asset.RootObject;

                ResAssetEntry blob = App.AssetManager.GetResEntry(root.Resource);

                long start = 0; 
                for (int i = 0; i < root.ChunkSizes.Count; i++)
                {
                    Stream stream = App.AssetManager.GetRes(blob);
                    NavMesh navMesh = new NavMesh();
                    using (NativeReader reader = new NativeReader(stream))
                    {
                        reader.BaseStream.Position = start;
                        navMesh.Read(reader);
                    }
                    string tempPath = path;
                    if (i != 0)
                        tempPath = tempPath.Replace(".obj", string.Format("_{0}.obj", (i + 1).ToString().PadLeft(2, '0')));
                    if (navMesh.NavSet.NavGraphs.Count() > 0)
                    {
                        using (NativeWriter writer = new NativeWriter(new FileStream(tempPath, FileMode.Create, FileAccess.Write)))
                        {
                            List<string> faces = new List<string>();
                            int index = 1;
                            foreach (Area area in navMesh.NavSet.NavGraphs[0].Areas)
                            {
                                string l = "f";
                                foreach (Edge edge in area.Edges)
                                {
                                    l += $" {index++}";
                                    writer.WriteLine($"v {edge.Pos.X} {edge.Pos.Y} {edge.Pos.Z}");
                                }
                                faces.Add(l);
                            }

                            foreach (string face in faces)
                            {
                                writer.WriteLine(face);
                            }
                        }
                        start += root.ChunkSizes[i];
                    }
                }
            }
            return false;
        }

        public static void ExportSwbf2PathfindingMesh(Stream stream, string path, NavMesh navMesh)
        {
            using (NativeReader reader = new NativeReader(stream))
            {
                navMesh.Read(reader);
            }

            using (NativeWriter writer = new NativeWriter(new FileStream(path.Replace("*", ""), FileMode.Create, FileAccess.Write)))
            {
                List<string> faces = new List<string>();
                int index = 1;
                foreach (Area area in navMesh.NavSet.NavGraphs[0].Areas)
                {
                    string l = "f";
                    foreach (Edge edge in area.Edges)
                    {
                        l += $" {index++}";
                        writer.WriteLine($"v {edge.Pos.X} {edge.Pos.Y} {edge.Pos.Z}");
                    }
                    faces.Add(l);
                }

                foreach (string face in faces)
                {
                    writer.WriteLine(face);
                }
            }
#if SWBF2TEST
                    void WriteVector3(XmlWriter xmlWriter, Vector3 vec3, string name)
                    {
                        xmlWriter.WriteStartElement(name);
                        xmlWriter.WriteElementString("X", vec3.X.ToString());
                        xmlWriter.WriteElementString("Y", vec3.Y.ToString());
                        xmlWriter.WriteElementString("Z", vec3.Z.ToString());
                        xmlWriter.WriteEndElement();
                    }
                    void WriteBoundingBox(XmlWriter xmlWriter, BoundingBox bbox, string nameOverride = "BoundingBox")
                    {
                        xmlWriter.WriteStartElement(nameOverride);

                        WriteVector3(xmlWriter, bbox.Minimum, "Minimum");
                        WriteVector3(xmlWriter, bbox.Maximum, "Maximum");
                        Debug.Assert(bbox.Minimum.X < bbox.Maximum.X);
                        Debug.Assert(bbox.Minimum.Y < bbox.Maximum.Y);
                        Debug.Assert(bbox.Minimum.Z < bbox.Maximum.Z);

                        //xmlWriter.WriteElementString("MinX", bbox.Minimum.X.ToString());
                        //xmlWriter.WriteElementString("MinY", bbox.Minimum.X.ToString());
                        //xmlWriter.WriteElementString("MinZ", bbox.Minimum.X.ToString());

                        xmlWriter.WriteEndElement();
                    }
                    void WriteKdNode(XmlWriter xmlWriter, KDNode node, BoundingBox bbox, Dictionary<Area, int> areaIdentifiers)
                    {
                        WriteBoundingBox(xmlWriter, bbox);
                        xmlWriter.WriteElementString("IsLeaf", node.IsLeaf.ToString());
                        if (!node.IsLeaf)
                        {
                            (List<Area>, List<Area>) areaSplit = node.GetChildAreasSplit();
                            List<BoundingBox> allAreas = new List<Area>(areaSplit.Item1).Concat(areaSplit.Item2).Select(area => area.CalcBBox()).ToList();
                            Dictionary<Axis, float> standardDeviations = allAreas.GetBboxStandardDeviations();
                            Axis stanDevArea = standardDeviations.Aggregate((x, y) => x.Value > y.Value ? x : y).Key;


                            xmlWriter.WriteElementString("SplitAxis", node.SplitAxis.ToString());
                            xmlWriter.WriteElementString("StandAxis", stanDevArea.ToString());
                            xmlWriter.WriteElementString("DLeft", node.DLeft.ToString());
                            xmlWriter.WriteElementString("DRight", node.DRight.ToString());
                            xmlWriter.WriteElementString("CrossedDistance", (node.DRight > node.DLeft).ToString());
                            xmlWriter.WriteElementString("LeftAreas", (areaSplit.Item1.Count()).ToString());
                            xmlWriter.WriteElementString("RightAreas", (areaSplit.Item2.Count()).ToString());


                            xmlWriter.WriteStartElement("LeftNode");
                            BoundingBox leftBox = new BoundingBox(bbox.Minimum, bbox.Maximum);
                            leftBox.Maximum[(int)node.SplitAxis] = node.DLeft;
                            WriteKdNode(xmlWriter, node.Left, leftBox, areaIdentifiers);
                            xmlWriter.WriteEndElement();


                            xmlWriter.WriteStartElement("RightNode");
                            BoundingBox rightBox = new BoundingBox(bbox.Minimum, bbox.Maximum);
                            rightBox.Minimum[(int)node.SplitAxis] = node.DRight;

                            WriteKdNode(xmlWriter, node.Right, rightBox, areaIdentifiers);
                            xmlWriter.WriteEndElement();
                        }
                        else
                        {
                            xmlWriter.WriteElementString("AreaIdentifier", areaIdentifiers[node.m_leafArea].ToString());
                            BoundingBox areaBbox = node.m_leafArea.CalcBBox();
                            WriteBoundingBox(xmlWriter, areaBbox, "AreaBoundingBox");
                            if ((areaBbox.Minimum.X < bbox.Minimum.X)
                                || (areaBbox.Minimum.Y < bbox.Minimum.Y)
                                || (areaBbox.Minimum.Z < bbox.Minimum.Z)
                                || (areaBbox.Maximum.X > bbox.Maximum.X)
                                || (areaBbox.Maximum.Y > bbox.Maximum.Y)
                                || (areaBbox.Maximum.Z > bbox.Maximum.Z))
                                throw new Exception("Error");
                            //Debug.Assert(areaBbox.Minimum.X == bbox.Minimum.X);
                            //Debug.Assert(areaBbox.Minimum.Y == bbox.Minimum.Y);
                            //Debug.Assert(areaBbox.Minimum.Z == bbox.Minimum.Z);

                            //Debug.Assert(areaBbox.Maximum.X == bbox.Maximum.X);
                            //Debug.Assert(areaBbox.Maximum.Y == bbox.Maximum.Y);
                            //Debug.Assert(areaBbox.Maximum.Z == bbox.Maximum.Z);

                        }
                    } 
                    using (XmlWriter xmlWriter = XmlWriter.Create(path.Replace(".obj", "_kdtree.xml").Replace("*",""), new XmlWriterSettings
                    {
                        Indent = true,
                        IndentChars = "    ", // Set the number of spaces for each level of indentation
                        NewLineChars = "\n",   // Set the newline character
                        NewLineHandling = NewLineHandling.Replace
                    }))
                    {
                        xmlWriter.WriteStartDocument();
                        xmlWriter.WriteStartElement("KDTree");
                        KDTreeData tree = navMesh.NavSet.NavGraphs[0].m_kDTreeData;
                        xmlWriter.WriteElementString("TreeDepth", tree.GetDepth().ToString());

                        int seed = 123; // Change this to any integer value you want
                        Random rand = new Random(seed);
                        List<Area> areas = navMesh.NavSet.NavGraphs[0].Areas.ToList();
                        Dictionary<Area, int> areaIdentifiers = areas.ToDictionary(area => area, area => rand.Next());

                        xmlWriter.WriteStartElement("RootNode");
                        Dictionary<string, float> scores = new Dictionary<string, float>();
                        foreach (Area area in areas)
                        {
                            xmlWriter.WriteStartElement("Area");
                            xmlWriter.WriteElementString("AreaIdentifier", areaIdentifiers[area].ToString());
                            xmlWriter.WriteElementString("DefPosition", area.m_pos.ToString());
                            //area.CalcPos();

                            float bestMin = 100000000;
                            string bestName = null;

                            Dictionary<string, Vector3> posPairs = new Dictionary<string, Vector3>()
                            {
                                {"BoundingBoxCentre", area.GetBboxCenter()},
                                {"VertexCentre", area.GetPointsCenter()},
                                {"WeightedVertexCentre", area.GetWeightedVertexCentre() },
                                {"EdgesCentre", area.GetEdgesCenter() },
                                {"WeightedEdgesCentre", area.GetWeightedEdgesCenter() },
                                {"PolygonBarryCentre", area.GetPolygonBarryCenter() },
                                {"PolylineBarryCentre", area.GetPolylineBarryCenter() },
                            };
                            foreach(KeyValuePair<string, Vector3> pairs in posPairs)
                            {
                                if (!scores.ContainsKey(pairs.Key))
                                    scores.Add(pairs.Key, 0);
                                xmlWriter.WriteElementString(pairs.Key, pairs.Value.ToString());
                                float distance = (Vector3.Distance(pairs.Value, area.m_pos)) * 1000;
                                scores[pairs.Key] += distance;
                                if (distance < bestMin)
                                {
                                    bestMin = distance;
                                    bestName = pairs.Key;
                                }
                            }

                            xmlWriter.WriteElementString("BestGuessName", bestName);
                            xmlWriter.WriteElementString("BestGuessError", bestMin.ToString());


                            xmlWriter.WriteElementString("DefRadius", area.m_radius.ToString());
                            area.CalcRadius();
                            xmlWriter.WriteElementString("CalRadius", area.m_radius.ToString());

                            xmlWriter.WriteElementString("UsageFlags", area.m_usageFlags.ToString());
                            xmlWriter.WriteElementString("AreaFlags1", area.m_flags1.ToString());
                            xmlWriter.WriteElementString("AreaFlags2", area.m_flags2.ToString());
                            xmlWriter.WriteElementString("AreaFlags3", area.m_flags3.ToString());
                            xmlWriter.WriteElementString("AreaFlags4", area.m_flags4.ToString());

                            xmlWriter.WriteElementString("Flag_IslandNum", area.IslandNum.ToString());
                            xmlWriter.WriteElementString("Flag_NumEdges", area.m_numEdges.ToString());
                            xmlWriter.WriteElementString("Flag_AreaUsage", area.m_areaUsageCount.ToString());
                            xmlWriter.WriteElementString("Flag_ObCostMult", area.m_obCostMult.ToString());
                            xmlWriter.WriteElementString("Flag_StCostMult", area.m_staticCostMult.ToString());
                            xmlWriter.WriteElementString("Flag_DefBasicVert", area.m_basisVert.ToString());
                            area.CalcBasisVert();
                            xmlWriter.WriteElementString("Flag_CalBasicVert", area.m_basisVert.ToString());

                            area.IslandNum = 0;
                            area.m_numEdges = 0;
                            area.m_areaUsageCount = 0;
                            area.m_obCostMult = 0;
                            area.m_staticCostMult = 0;
                            area.m_basisVert = 0;
                            xmlWriter.WriteElementString("AreaNewFlags1", area.m_flags1.ToString());
                            xmlWriter.WriteElementString("AreaNewFlags2", area.m_flags2.ToString());


                            xmlWriter.WriteStartElement("Edges");
                            foreach(Edge edge in area.Edges)
                            {
                                xmlWriter.WriteStartElement("Edge");
                                xmlWriter.WriteElementString("AdjacentArea", (edge.pAdjArea != 0).ToString());
                                xmlWriter.WriteElementString("AdjacentIdentifier", edge.pAdjArea == 0 ? "null" : areaIdentifiers[edge.adjArea].ToString());
                                xmlWriter.WriteElementString("Position", edge.Pos.ToString());
                                xmlWriter.WriteElementString("EdgeFlags1", edge.m_flags1.ToString());
                                xmlWriter.WriteElementString("EdgeFlags2", edge.m_flags2.ToString());


                                xmlWriter.WriteElementString("Flag_ObID", edge.ObID.ToString());
                                xmlWriter.WriteElementString("Flag_Partition", edge.Partition.ToString());
                                xmlWriter.WriteElementString("Flag_EdgeType", edge.EdgeType.ToString());
                                edge.ObID = 0;
                                edge.Partition = false;
                                edge.EdgeType = 0;
                                xmlWriter.WriteElementString("EdgeNewFlags1", edge.m_flags1.ToString());
                                xmlWriter.WriteEndElement();
                            }
                            xmlWriter.WriteEndElement();

                            xmlWriter.WriteEndElement();
                        }
                        xmlWriter.WriteEndElement();

                        foreach(KeyValuePair<string, float> scorePair in scores)
                        {
                            App.Logger.Log($"{scorePair.Key}:\t\t{scorePair.Value}");
                        }


                        xmlWriter.WriteStartElement("RootNode");
                        BoundingBox rootBox = tree.m_bBox;
                        WriteKdNode(xmlWriter, tree.m_rootKDNode, rootBox, areaIdentifiers);
                        xmlWriter.WriteEndElement();

                        xmlWriter.WriteEndElement();
                        xmlWriter.WriteEndDocument();
                    }
#endif
        }
    }

    public static class NavMeshImporter
    {
        public static bool Import(EbxAssetEntry entry, string path)
        {
            if (entry.Type == "PathfindingBlobAsset")
            {
                FrostyTaskWindow.Show("Importing NavMesh", "", (task) =>
                {
                    EbxAsset asset = App.AssetManager.GetEbx(entry);
                    dynamic root = asset.RootObject;
                    NavMesh navMesh = new NavMesh();
                    ChunkAssetEntry blob = App.AssetManager.GetChunkEntry(root.Blob.BlobId);

                    Stream stream = App.AssetManager.GetChunk(App.AssetManager.GetChunkEntry(new Guid("ceacc043-a7a9-12c9-a6c3-a29b9bb1c4e1")));
                    using (NativeReader reader = new NativeReader(stream))
                        navMesh.Read(reader);
                    bool importWorked = navMesh.ImportMesh3(path, task);
                    if (importWorked)
                    {

                        byte[] navMeshBytes = navMesh.Write();
                        App.AssetManager.ModifyChunk(root.Blob.BlobId, navMeshBytes);
                        root.Blob.BlobSize = (uint)navMeshBytes.Length;
                        root.Blob.ChunkSizes = new List<uint>() { (uint)navMeshBytes.Length };
                        App.AssetManager.ModifyEbx(entry.Name, asset);
                        entry.LinkAsset(App.AssetManager.GetChunkEntry(root.Blob.BlobId));

                        //App.AssetManager.ModifyChunk(blob.Id, navMesh.Write());
                    }
                    else
                        FrostyMessageBox.Show("Obj had invalid faces. Please make sure no edge is shared between more than two faces.", "Import Failed" );
                });
                return true;
            }
            return false;
        }
    }
}

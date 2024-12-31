using Frosty.Core;
using FrostySdk.IO;
using FrostySdk.Managers;
using RootInstanceEntiresPlugin;
using System.Collections.Generic;
using System;
using Frosty.Core.Windows;
using FrostySdk.Ebx;
using System.IO;
using Path = System.IO.Path;
using System.Linq;
using XmlSerializer = System.Xml.Serialization.XmlSerializer;
using PathfindingPluginNamespace.NavMeshFormat;

namespace PathfindingPluginNamespace.MenuExtensions
{
    public class MenuExtensions
    {
        public class ExportAllPathfindingMenuExtension : MenuExtension
        {
            public override string TopLevelMenuName => "Tools";

            public override string SubLevelMenuName => "UE5 Level Editor";

            public override string MenuItemName => "Export All Pathfinding";


            public override RelayCommand MenuItemClicked => new RelayCommand((o) =>
            {
                foreach (EbxAssetEntry parEntry in App.AssetManager.EnumerateEbx(type: "PathfindingBlobAsset"))
            {
#if SWBF2017
                    if (!parEntry.Name.ToLower().Contains("cloudcity_01".ToLower()))
                        continue;
#endif

                    EbxAsset parAsset = App.AssetManager.GetEbx(parEntry);
                    PathfindingBlobAsset parRoot = (PathfindingBlobAsset)parAsset.RootObject;

#if SWBF2017
                    Guid parGuid = parRoot.Blob.BlobId;
                    using (NativeWriter writer = new NativeWriter(new FileStream($@"E:\Modding\UE5\SWBF2-LevelEditor\PathfindingBlobs\2017\{parEntry.DisplayName.Replace("*", "")}_orig.chunk", FileMode.Create), false, true))
                    {
                        using (NativeReader reader = new NativeReader(App.AssetManager.GetChunk(App.AssetManager.GetChunkEntry(parGuid))))
                            writer.Write(reader.ReadToEnd());
                    }

                    NavMesh navMesh = new NavMesh();
                    ChunkAssetEntry blob = App.AssetManager.GetChunkEntry(parGuid);
                    Stream stream = App.AssetManager.GetChunk(blob);
                    using (NativeReader reader = new NativeReader(stream))
                    {
                        navMesh.Read(reader);
                    }
                    using (NativeWriter writer = new NativeWriter(new FileStream($@"E:\Modding\UE5\SWBF2-LevelEditor\PathfindingBlobs\2017\{parEntry.DisplayName.Replace("*", "")}_modi.chunk", FileMode.Create), false, true))
                    {
                        writer.Write(navMesh.Write());
                    }
                    App.Logger.Log(navMesh.m_version.ToString());
                    App.Logger.Log(navMesh.NavSet.m_version.ToString());
                    navMesh.NavSet.NavGraphs.ForEach(graph => App.Logger.Log(graph.m_version.ToString()));


                    NavMeshExporter.Export(parEntry, $@"E:\Modding\UE5\SWBF2-LevelEditor\PathfindingBlobs\2017\{parEntry.DisplayName.Replace("*", "")}.obj", true);
                }
#else
                    if (!parEntry.Name.ToLower().Contains("xp_offline/levels/forest/forest_06_offline".ToLower()))
                        continue;
                    int blobIdx = 0;
                    foreach (PathfindingBlob blob in parRoot.Blobs)
                    {
                        Guid parGuid = blob.BlobId;

                        using (NativeWriter writer = new NativeWriter(new FileStream($@"E:\Modding\UE5\SWBF2-LevelEditor\PathfindingBlobs\2015\{parEntry.DisplayName}_blob{blobIdx}_orig.chunk", FileMode.Create), false, true))
                        {
                            using (NativeReader reader = new NativeReader(App.AssetManager.GetChunk(App.AssetManager.GetChunkEntry(parGuid))))
                                writer.Write(reader.ReadToEnd());
                        }
                        int chkIdx = 0;
                        uint chkCurrentSize = 0;
                        NavMeshExporter.Export(parEntry, $@"E:\Modding\UE5\SWBF2-LevelEditor\PathfindingBlobs\2015\{parEntry.DisplayName}.obj");
                        foreach (uint chunkSize in blob.ChunkSizes)
                        {
                            NavMesh navMesh = new NavMesh();
                            ChunkAssetEntry blobEntry = App.AssetManager.GetChunkEntry(parGuid);
                            Stream stream = App.AssetManager.GetChunk(blobEntry);
                            using (NativeReader reader = new NativeReader(stream))
                            {
                                reader.BaseStream.Position = chkCurrentSize;
                                navMesh.Read(reader);
                            }
                            using (NativeWriter writer = new NativeWriter(new FileStream($@"E:\Modding\UE5\SWBF2-LevelEditor\PathfindingBlobs\2015\{parEntry.DisplayName}_blob{blobIdx}_chunk{chkIdx.ToString().PadLeft(2, '0')}_2015.chunk", FileMode.Create), false, true))
                                writer.Write(navMesh.Write());
                            navMesh.m_pointerSize = 1;
                            navMesh.NavSet.m_version = 43;
                            navMesh.NavSet.NavGraphs.ForEach(graph => graph.m_sizeofSerializedLinkDat = 56);
                            navMesh.NavSet.NavGraphs.ForEach(graph => graph.m_version = 43);
                            //navMesh.m_version = 43;
                            using (NativeWriter writer = new NativeWriter(new FileStream($@"E:\Modding\UE5\SWBF2-LevelEditor\PathfindingBlobs\2015\{parEntry.DisplayName}_blob{blobIdx}_chunk{chkIdx.ToString().PadLeft(2, '0')}_2017.chunk", FileMode.Create), false, true))
                                writer.Write(navMesh.Write());


                            chkIdx++;
                            chkCurrentSize = chkCurrentSize + chunkSize;
                        }

                        blobIdx++;
                    }
                }
#endif
            });

        }

#if SWBF2017
        public class UpdatePathfindingMenuExtension : MenuExtension
        {
            public override string TopLevelMenuName => "Tools";

            public override string SubLevelMenuName => "UE5 Level Editor";

            public override string MenuItemName => "Update All Pathfinding";


            public override RelayCommand MenuItemClicked => new RelayCommand((o) =>
            {
                foreach (EbxAssetEntry parEntry in App.AssetManager.EnumerateEbx(type: "PathfindingBlobAsset"))
                {
                    if (!parEntry.Name.ToLower().Contains("cloudcity".ToLower()))
                        continue;
                    EbxAsset parAsset = App.AssetManager.GetEbx(parEntry);
                    PathfindingBlobAsset parRoot = (PathfindingBlobAsset)parAsset.RootObject;
                    if (parRoot.Blob.ChunkSizes.Count != 1)
                        continue;

                    Guid parGuid = parRoot.Blob.BlobId;
                    //using (NativeWriter writer = new NativeWriter(new FileStream($@"E:\Modding\UE5\SWBF2-LevelEditor\PathfindingBlobs\2017\{parEntry.DisplayName}_orig.chunk", FileMode.Create), false, true))
                    //{
                    //    using (NativeReader reader = new NativeReader(App.AssetManager.GetChunk(App.AssetManager.GetChunkEntry(parGuid))))
                    //        writer.Write(reader.ReadToEnd());
                    //}

                    NavMesh navMesh = new NavMesh();
                    ChunkAssetEntry blob = App.AssetManager.GetChunkEntry(parGuid);
                    Stream stream = App.AssetManager.GetChunk(blob);
                    using (NativeReader reader = new NativeReader(stream))
                    {
                        navMesh.Read(reader);
                    }

                    navMesh.ImportMesh(@"E:\Modding\UE5\SWBF2-LevelEditor\PathfindingBlobs\2017\crait_new_pathfinding - Copy.obj");

                    //navMesh.NavSet.NavGraphs.ForEach(graph => graph.RemakeAreas());
                    //navMesh.NavSet.NavGraphs.ForEach(graph => graph.UpdateAreaPos());
                    //navMesh.NavSet.NavGraphs.ForEach(graph => graph.Areas.ToList().ForEach(area => area.Edges.ForEach(edge => edge.EdgeType = EdgeType.Normal))); //.ToList().ForEach(edge => edge.EdgeType = ed));; //.ToList().ForEach(area => area.)
                    //navMesh.NavSet.NavGraphs.ForEach(graph => graph.RebuildKDTrees());

                    byte[] navMeshBytes = navMesh.Write();
                    //using (NativeWriter writer = new NativeWriter(new FileStream($@"E:\Modding\UE5\SWBF2-LevelEditor\PathfindingBlobs\2017\{parEntry.DisplayName}_modi.chunk", FileMode.Create), false, true))
                    //{
                    //    writer.Write(navMeshBytes);
                    //}

                    parGuid = new Guid("858e4e73-e8ee-1e00-6a18-fd88fc8fd3e2");
                    EbxAssetEntry nabEntry = App.AssetManager.GetEbxEntry("s1/levels/crait_01/crait_01_pathfindingblobs_1f09159c-63b1-49c7-a155-9f9b8487563e");
                    EbxAsset nabAsset = App.AssetManager.GetEbx(nabEntry);
                    PathfindingBlobAsset nabRoot = (PathfindingBlobAsset)nabAsset.RootObject;

                    App.AssetManager.ModifyChunk(parGuid, navMeshBytes);
                    nabRoot.Blob.BlobSize = (uint)navMeshBytes.Length;
                    nabRoot.Blob.ChunkSizes = new List<uint>() { (uint)navMeshBytes.Length };
                    App.AssetManager.ModifyEbx(nabEntry.Name, nabAsset);


                    //App.AssetManager.ModifyChunk(parGuid, navMeshBytes);
                    //parRoot.Blob.BlobSize = (uint)navMeshBytes.Length;
                    //parRoot.Blob.ChunkSizes = new List<uint>() { (uint)navMeshBytes.Length };
                    //App.AssetManager.ModifyEbx(parEntry.Name, parAsset);

                    //App.Logger.Log(navMesh.m_version.ToString());
                    //App.Logger.Log(navMesh.NavSet.m_version.ToString());
                    //navMesh.NavSet.NavGraphs.ForEach(graph => App.Logger.Log(graph.m_version.ToString()));


                    //NavMeshExporter.Export(parEntry, $@"E:\Modding\UE5\SWBF2-LevelEditor\PathfindingBlobs\2017\{parEntry.DisplayName}.obj", true);
                }
            });

        }
#endif
    }
}
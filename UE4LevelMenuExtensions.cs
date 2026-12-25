using Frosty.Core;
using Frosty.Core.Windows;
using FrostySdk.Ebx;
using FrostySdk.IO;
using FrostySdk.Managers;
using PathfindingPluginNamespace.NavMeshFormat;
using RootInstanceEntiresPlugin;
//using RootInstanceEntriesPlugin; // ignore this its for my fork :)
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using static System.Net.WebRequestMethods;
using Path = System.IO.Path;
using XmlSerializer = System.Xml.Serialization.XmlSerializer;

namespace PathfindingPluginNamespace.MenuExtensions
{
    public class MenuExtensions
    {
        private static string GetPathfindingDirectory(string version)
        {
            string directory = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "PathfindingBlobs", version);
            Directory.CreateDirectory(directory);
            return directory;
        }
//#if SWBF2TEST
#if SWBF2TEST || SWBF2015
        public class ExportAllPathfindingMenuExtension : MenuExtension
        {
            public override string TopLevelMenuName => "Tools";

            public override string SubLevelMenuName => "UE5 Level Editor";

            public override string MenuItemName => "Export All Pathfinding";


            public override RelayCommand MenuItemClicked => new RelayCommand((o) =>
            {
#if SWBF2017
                string outputDirectory = GetPathfindingDirectory("2017");
#else
                string outputDirectory = GetPathfindingDirectory("2015");
#endif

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
                    //using (NativeWriter writer = new NativeWriter(new FileStream($@"E:\Modding\UE5\SWBF2-LevelEditor\PathfindingBlobs\2017\{parEntry.DisplayName.Replace("*", "")}_orig.chunk", FileMode.Create), false, true))
                    using (NativeWriter writer = new NativeWriter(new FileStream($@"{outputDirectory}\{parEntry.DisplayName.Replace("*", "")}_orig.chunk", FileMode.Create), false, true))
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
                    //using (NativeWriter writer = new NativeWriter(new FileStream($@"E:\Modding\UE5\SWBF2-LevelEditor\PathfindingBlobs\2017\{parEntry.DisplayName.Replace("*", "")}_modi.chunk", FileMode.Create), false, true))
                    using (NativeWriter writer = new NativeWriter(new FileStream($@"{outputDirectory}\{parEntry.DisplayName.Replace("*", "")}_modi.chunk", FileMode.Create), false, true))
                    {
                        writer.Write(navMesh.Write());
                    }
                    App.Logger.Log(navMesh.m_version.ToString());
                    App.Logger.Log(navMesh.NavSet.m_version.ToString());
                    navMesh.NavSet.NavGraphs.ForEach(graph => App.Logger.Log(graph.m_version.ToString()));


                    //NavMeshExporter.Export(parEntry, $@"E:\Modding\UE5\SWBF2-LevelEditor\PathfindingBlobs\2017\{parEntry.DisplayName.Replace("*", "")}.obj");
                    NavMeshExporter.Export(parEntry, $@"{outputDirectory}\{parEntry.DisplayName.Replace("*", "")}.obj");
                }
#else
                    if (!parEntry.Name.ToLower().Contains("xp_offline/levels/forest/forest_06_offline".ToLower()))
                        continue;
                    int blobIdx = 0;
                    foreach (PathfindingBlob blob in parRoot.Blobs)
                    {
                        Guid parGuid = blob.BlobId;

                        //using (NativeWriter writer = new NativeWriter(new FileStream($@"E:\Modding\UE5\SWBF2-LevelEditor\PathfindingBlobs\2015\{parEntry.DisplayName}_blob{blobIdx}_orig.chunk", FileMode.Create), false, true))
                        using (NativeWriter writer = new NativeWriter(new FileStream($@"{outputDirectory}\{parEntry.DisplayName}_blob{blobIdx}_orig.chunk", FileMode.Create), false, true))
                        {
                            using (NativeReader reader = new NativeReader(App.AssetManager.GetChunk(App.AssetManager.GetChunkEntry(parGuid))))
                                writer.Write(reader.ReadToEnd());
                        }
                        int chkIdx = 0;
                        uint chkCurrentSize = 0;
                        //NavMeshExporter.Export(parEntry, $@"E:\Modding\UE5\SWBF2-LevelEditor\PathfindingBlobs\2015\{parEntry.DisplayName}.obj");
                        NavMeshExporter.Export(parEntry, $@"{outputDirectory}\{parEntry.DisplayName}.obj");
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
                            //using (NativeWriter writer = new NativeWriter(new FileStream($@"E:\Modding\UE5\SWBF2-LevelEditor\PathfindingBlobs\2015\{parEntry.DisplayName}_blob{blobIdx}_chunk{chkIdx.ToString().PadLeft(2, '0')}_2015.chunk", FileMode.Create), false, true))
                            using (NativeWriter writer = new NativeWriter(new FileStream($@"{outputDirectory}\{parEntry.DisplayName}_blob{blobIdx}_chunk{chkIdx.ToString().PadLeft(2, '0')}_2015.chunk", FileMode.Create), false, true))
                                writer.Write(navMesh.Write());
                            navMesh.m_pointerSize = 1;
                            navMesh.NavSet.m_version = 43;
                            navMesh.NavSet.NavGraphs.ForEach(graph => graph.m_sizeofSerializedLinkDat = 56);
                            navMesh.NavSet.NavGraphs.ForEach(graph => graph.m_version = 43);
                            //navMesh.m_version = 43;
                            //using (NativeWriter writer = new NativeWriter(new FileStream($@"E:\Modding\UE5\SWBF2-LevelEditor\PathfindingBlobs\2015\{parEntry.DisplayName}_blob{blobIdx}_chunk{chkIdx.ToString().PadLeft(2, '0')}_2017.chunk", FileMode.Create), false, true))
                            using (NativeWriter writer = new NativeWriter(new FileStream($@"{outputDirectory}\{parEntry.DisplayName}_blob{blobIdx}_chunk{chkIdx.ToString().PadLeft(2, '0')}_2017.chunk", FileMode.Create), false, true))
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
        public class UpdatePathfindingMenuExtension : MenuExtension
        {
            public override string TopLevelMenuName => "Tools";

            public override string SubLevelMenuName => "UE5 Level Editor";

            public override string MenuItemName => "Update All Pathfinding";


            public override RelayCommand MenuItemClicked => new RelayCommand((o) =>
            {
#if SWBF2017
                string inputDirectory = GetPathfindingDirectory("2017");
#else
                string inputDirectory = GetPathfindingDirectory("2015");
#endif
                foreach (EbxAssetEntry parEntry in App.AssetManager.EnumerateEbx(type: "PathfindingBlobAsset"))
                {
#if SWBF2017
                    if (!parEntry.Name.ToLower().Contains("cloudcity".ToLower()))
                        continue;
                    EbxAsset parAsset = App.AssetManager.GetEbx(parEntry);
                    PathfindingBlobAsset parRoot = (PathfindingBlobAsset)parAsset.RootObject;
                    if (parRoot.Blob.ChunkSizes.Count != 1)
                        continue;

                    Guid parGuid = parRoot.Blob.BlobId;
                    //using (NativeWriter writer = new NativeWriter(new FileStream($@"E:\Modding\UE5\SWBF2-LevelEditor\PathfindingBlobs\2017\{parEntry.DisplayName}_orig.chunk", FileMode.Create), false, true))
                    //using (NativeWriter writer = new NativeWriter(new FileStream($@"{outputDirectory}\{parEntry.DisplayName}_orig.chunk", FileMode.Create), false, true))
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

                    //navMesh.ImportMesh(@"E:\Modding\UE5\SWBF2-LevelEditor\PathfindingBlobs\2017\crait_new_pathfinding - Copy.obj");
                    navMesh.ImportMesh(Path.Combine(inputDirectory, "crait_new_pathfinding - Copy.obj"));

                    //navMesh.NavSet.NavGraphs.ForEach(graph => graph.RemakeAreas());
                    //navMesh.NavSet.NavGraphs.ForEach(graph => graph.UpdateAreaPos());
                    //navMesh.NavSet.NavGraphs.ForEach(graph => graph.Areas.ToList().ForEach(area => area.Edges.ForEach(edge => edge.EdgeType = EdgeType.Normal))); //.ToList().ForEach(edge => edge.EdgeType = ed));; //.ToList().ForEach(area => area.)
                    //navMesh.NavSet.NavGraphs.ForEach(graph => graph.RebuildKDTrees());

                    byte[] navMeshBytes = navMesh.Write();
                    //using (NativeWriter writer = new NativeWriter(new FileStream($@"E:\Modding\UE5\SWBF2-LevelEditor\PathfindingBlobs\2017\{parEntry.DisplayName}_modi.chunk", FileMode.Create), false, true))
                    //using (NativeWriter writer = new NativeWriter(new FileStream($@"{outputDirectory}\{parEntry.DisplayName}_modi.chunk", FileMode.Create), false, true))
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
                    //NavMeshExporter.Export(parEntry, $@"{outputDirectory}\{parEntry.DisplayName}.obj", true);
#endif
                }
            });

        }
        public class ExportEveryPathfindingMenuExtension : MenuExtension
        {
            public override string TopLevelMenuName => "Tools";

            public override string SubLevelMenuName => "UE5 Level Editor";

            public override string MenuItemName => "Export Every Pathfinding";


            public override RelayCommand MenuItemClicked => new RelayCommand((o) =>
            {
#if SWBF2017
                string outputDirectory = GetPathfindingDirectory("2017");
#else
                string outputDirectory = GetPathfindingDirectory("2015");
#endif
                FrostyTaskWindow.Show("Exporting Pathfinding", "", (task) =>
                {
                    List<EbxAssetEntry> entries = App.AssetManager.EnumerateEbx(type: "PathfindingBlobAsset").ToList();

                    int totalAssets = entries.Count;
                    int currentAsset = 0;
                    int succeeded = 0;
                    int failed = 0;

                    //foreach (EbxAssetEntry parEntry in App.AssetManager.EnumerateEbx(type: "PathfindingBlobAsset"))
                    foreach (EbxAssetEntry parEntry in entries)
                    {
                        task.Update($"Exporting {currentAsset + 1}/{totalAssets}: {parEntry.DisplayName}", (float)currentAsset / totalAssets * 100);

                        try
                        {
#if SWBF2017
                            //if (!parEntry.Name.ToLower().Contains("cloudcity_01".ToLower()))
                            //continue;
#endif

                            EbxAsset parAsset = App.AssetManager.GetEbx(parEntry);
                            PathfindingBlobAsset parRoot = (PathfindingBlobAsset)parAsset.RootObject;

#if SWBF2017
                            Guid parGuid = parRoot.Blob.BlobId;
                            //using (NativeWriter writer = new NativeWriter(new FileStream($@"E:\Modding\UE5\SWBF2-LevelEditor\PathfindingBlobs\2017\{parEntry.DisplayName.Replace("*", "")}_orig.chunk", FileMode.Create), false, true))
                            using (NativeWriter writer = new NativeWriter(new FileStream($@"{outputDirectory}\{parEntry.DisplayName.Replace("*", "")}_orig.chunk", FileMode.Create), false, true))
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
                            //using (NativeWriter writer = new NativeWriter(new FileStream($@"E:\Modding\UE5\SWBF2-LevelEditor\PathfindingBlobs\2017\{parEntry.DisplayName.Replace("*", "")}_modi.chunk", FileMode.Create), false, true))
                            using (NativeWriter writer = new NativeWriter(new FileStream($@"{outputDirectory}\{parEntry.DisplayName.Replace("*", "")}_modi.chunk", FileMode.Create), false, true))
                            {
                                writer.Write(navMesh.Write());
                            }
                            App.Logger.Log(navMesh.m_version.ToString());
                            App.Logger.Log(navMesh.NavSet.m_version.ToString());
                            navMesh.NavSet.NavGraphs.ForEach(graph => App.Logger.Log(graph.m_version.ToString()));
                            
                            
                            //NavMeshExporter.Export(parEntry, $@"E:\Modding\UE5\SWBF2-LevelEditor\PathfindingBlobs\2017\{parEntry.DisplayName.Replace("*", "")}.obj");
                            //NavMeshExporter.Export(parEntry, $@"{outputDirectory}\{parEntry.DisplayName.Replace("*", "")}.obj");
                            NavMeshExporter.Export(parEntry, $@"{outputDirectory}\{parEntry.DisplayName.Replace("*", "")}.obj", false);
#else
                            //if (!parEntry.Name.ToLower().Contains("xp_offline/levels/forest/forest_06_offline".ToLower()))
                                //continue;
                            int blobIdx = 0;
                            foreach (PathfindingBlob blob in parRoot.Blobs)
                            {
                                Guid parGuid = blob.BlobId;
                                
                                //using (NativeWriter writer = new NativeWriter(new FileStream($@"E:\Modding\UE5\SWBF2-LevelEditor\PathfindingBlobs\2015\{parEntry.DisplayName}_blob{blobIdx}_orig.chunk", FileMode.Create), false, true))
                                using (NativeWriter writer = new NativeWriter(new FileStream($@"{outputDirectory}\{parEntry.DisplayName}_blob{blobIdx}_orig.chunk", FileMode.Create), false, true))
                                {
                                    using (NativeReader reader = new NativeReader(App.AssetManager.GetChunk(App.AssetManager.GetChunkEntry(parGuid))))
                                        writer.Write(reader.ReadToEnd());
                                }
                                int chkIdx = 0;
                                uint chkCurrentSize = 0;
                                //NavMeshExporter.Export(parEntry, $@"E:\Modding\UE5\SWBF2-LevelEditor\PathfindingBlobs\2015\{parEntry.DisplayName}.obj");
                                //NavMeshExporter.Export(parEntry, $@"{outputDirectory}\{parEntry.DisplayName}.obj");
                                NavMeshExporter.Export(parEntry, $@"{outputDirectory}\{parEntry.DisplayName}.obj", false);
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
                                    //using (NativeWriter writer = new NativeWriter(new FileStream($@"E:\Modding\UE5\SWBF2-LevelEditor\PathfindingBlobs\2015\{parEntry.DisplayName}_blob{blobIdx}_chunk{chkIdx.ToString().PadLeft(2, '0')}_2015.chunk", FileMode.Create), false, true))
                                    using (NativeWriter writer = new NativeWriter(new FileStream($@"{outputDirectory}\{parEntry.DisplayName}_blob{blobIdx}_chunk{chkIdx.ToString().PadLeft(2, '0')}_2015.chunk", FileMode.Create), false, true))
                                        writer.Write(navMesh.Write());
                                    navMesh.m_pointerSize = 1;
                                    navMesh.NavSet.m_version = 43;
                                    navMesh.NavSet.NavGraphs.ForEach(graph => graph.m_sizeofSerializedLinkDat = 56);
                                    navMesh.NavSet.NavGraphs.ForEach(graph => graph.m_version = 43);
                                    //navMesh.m_version = 43;
                                    //using (NativeWriter writer = new NativeWriter(new FileStream($@"E:\Modding\UE5\SWBF2-LevelEditor\PathfindingBlobs\2015\{parEntry.DisplayName}_blob{blobIdx}_chunk{chkIdx.ToString().PadLeft(2, '0')}_2017.chunk", FileMode.Create), false, true))
                                    using (NativeWriter writer = new NativeWriter(new FileStream($@"{outputDirectory}\{parEntry.DisplayName}_blob{blobIdx}_chunk{chkIdx.ToString().PadLeft(2, '0')}_2017.chunk", FileMode.Create), false, true))
                                        writer.Write(navMesh.Write());
                                    
                                    
                                    chkIdx++;
                                    chkCurrentSize = chkCurrentSize + chunkSize;
                                }
                                
                                blobIdx++;
                            }
#endif
                            succeeded++;
                        }
                        catch
                        {
                            failed++;
                        }
                        currentAsset++;
                    }
                    App.Logger.Log($"Pathfinding export completed. Succeeded: {succeeded}, Failed: {failed}");
                });
            });
#endif
        }
    }
}
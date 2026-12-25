# PathfindingPlugin
Plugin designed for exporting and importing pathfinding meshes in SWBF2 using the .obj format.

## Features
- Export pathfinding meshes to .obj
- Import modified .obj pathfinding meshes

## Usage
### Exporting
In [UE4LevelMenuExtensions.cs](./UE4LevelMenuExtensions.cs) find `if (!parEntry.Name.ToLower().Contains("cloudcity_01".ToLower()))` around line 34 and change `"cloudcity_01"` to the map you want to export. Compile the plugin then in Frosty Editor go to `Tools` -> `UE5 Level Editor` -> `Export All Pathfinding`

### Importing
In [UE4LevelMenuExtensions.cs](./UE4LevelMenuExtensions.cs) find `if (!parEntry.Name.ToLower().Contains("cloudcity".ToLower()))` around line 128 and change `"cloudcity"` to the map you want to import to, then find `navMesh.ImportMesh(@"E:\Modding\UE5\SWBF2-LevelEditor\PathfindingBlobs\2017\crait_new_pathfinding - Copy.obj");` around line 150 and change `E:\Modding\UE5\SWBF2-LevelEditor\PathfindingBlobs\2017\crait_new_pathfinding` to the path that your new .obj is in including its name, then find `parGuid = new Guid("858e4e73-e8ee-1e00-6a18-fd88fc8fd3e2");` around line 163 and replace this guid `"858e4e73-e8ee-1e00-6a18-fd88fc8fd3e2"` with the guid of the `PathfindingBlobAsset` you are replacing and lastly find `EbxAssetEntry nabEntry = App.AssetManager.GetEbxEntry("s1/levels/crait_01/crait_01_pathfindingblobs_1f09159c-63b1-49c7-a155-9f9b8487563e");` around line 164 and replace `s1/levels/crait_01/crait_01_pathfindingblobs_1f09159c-63b1-49c7-a155-9f9b8487563e` with the `PathfindingBlobAsset` you are replacing. Compile the plugin then in Frosty Editor go to `Tools` -> `UE5 Level Editor` -> `Update All Pathfinding`
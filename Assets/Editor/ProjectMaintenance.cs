using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Batch maintenance tasks. Run with:
///   Unity.exe -batchmode -quit -projectPath . -executeMethod ProjectMaintenance.ResaveAssets
/// </summary>
public static class ProjectMaintenance
{
    static readonly string[] Extensions = { ".unity", ".prefab", ".mat", ".asset", ".controller", ".anim", ".physicMaterial" };

    /// <summary>
    /// Re-saves scenes, prefabs, materials and other serialized assets in the current
    /// Unity version's format (for example converting Unity 2018 prefab instances).
    /// .meta files are left alone.
    /// </summary>
    [MenuItem("Tools/Our Finest Tower/Re-save assets in current format")]
    public static void ResaveAssets()
    {
        var paths = Directory.GetFiles("Assets", "*.*", SearchOption.AllDirectories)
            .Where(p => Extensions.Contains(Path.GetExtension(p)))
            .Select(p => p.Replace('\\', '/'))
            .ToArray();

        Debug.Log($"[ProjectMaintenance] Re-saving {paths.Length} assets");
        AssetDatabase.ForceReserializeAssets(paths, ForceReserializeAssetsOptions.ReserializeAssets);
        AssetDatabase.SaveAssets();
        Debug.Log("[ProjectMaintenance] Done");
    }
}

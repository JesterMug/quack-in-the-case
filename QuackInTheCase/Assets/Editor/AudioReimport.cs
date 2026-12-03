using UnityEditor;

// Re-applies AudioImportSettings to every clip (handy after changing the rules).
public static class AudioReimport
{
    [MenuItem("Quack/Reimport Audio")]
    public static void Run()
    {
        foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Audio" }))
        {
            AssetDatabase.ImportAsset(AssetDatabase.GUIDToAssetPath(guid), ImportAssetOptions.ForceUpdate);
        }
    }
}

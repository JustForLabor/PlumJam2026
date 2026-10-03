using System.IO;
using UnityEditor;
public static class ImportTmp
{
    public static string Main()
    {
        var files = Directory.GetFiles("Library/PackageCache", "TMP Essential Resources.unitypackage", SearchOption.AllDirectories);
        AssetDatabase.ImportPackage(files[0], false);
        return "TMP essentials imported";
    }
}

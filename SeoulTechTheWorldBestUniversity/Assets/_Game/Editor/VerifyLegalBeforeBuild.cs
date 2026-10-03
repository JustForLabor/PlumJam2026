using System;
using System.IO;
using System.Security.Cryptography;
using TMPro;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Game.Editor
{
    public sealed class VerifyLegalBeforeBuild : IPreprocessBuildWithReport
    {
        [Serializable] private sealed class Entry { public string SourcePath, LicensePath, Sha256; }
        [Serializable] private sealed class Manifest { public Entry[] LicenseFiles; public string NoticeSha256; }
        public int callbackOrder => -1000;
        public void OnPreprocessBuild(BuildReport report) => Validate();
        [MenuItem("Tools/PlumJam/Validate asset licenses")]
        public static void Validate()
        {
            const string manifestPath="Legal/LicenseManifest.json";
            if(!File.Exists(manifestPath)) Fail("Missing license manifest.");
            var manifest=JsonUtility.FromJson<Manifest>(File.ReadAllText(manifestPath));
            if(manifest.LicenseFiles==null||manifest.LicenseFiles.Length<6) Fail("Incomplete license manifest.");
            foreach(var entry in manifest.LicenseFiles)
            {
                CheckHash(entry.LicensePath,entry.Sha256);
                // A clean checkout may use a different PackageCache folder name. Compare originals when present.
                if(File.Exists(entry.SourcePath)) CheckHash(entry.SourcePath,entry.Sha256);
                if(!File.Exists(entry.SourcePath)&&!entry.SourcePath.StartsWith("Library/")) Fail("Missing source license: "+entry.SourcePath);
            }
            foreach(string path in new[]{"ThirdPartyNotices.txt","Assets/StreamingAssets/Legal/ThirdPartyNotices.txt"}) CheckHash(path,manifest.NoticeSha256);
            if(Directory.GetFiles("Assets/TextMesh Pro", "EmojiOne*", SearchOption.AllDirectories).Length>0) Fail("Unverified EmojiOne assets have returned.");
            if(TMP_Settings.defaultSpriteAsset!=null&&TMP_Settings.defaultSpriteAsset.name=="EmojiOne") Fail("Unverified EmojiOne fallback enabled.");
            var font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/_Game/Art/T05/Fonts/PJ Korean UI SDF.asset");
            if(font==null||font.faceInfo.familyName!="PJ Korean UI") Fail("Converted Korean font must retain its project family name.");
            var display=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/_Game/Art/T05/Fonts/PJ Display SDF.asset");
            if(display==null||display.faceInfo.familyName!="PJ Display") Fail("Converted display font must retain its project family name.");
            CheckHash("Assets/_Game/Art/T05/Fonts/Pretendard-Bold.ttf","C16B88C670D23E83FA1170C954CBC4822D3B8DAD3C3CDE15D798A94B43D97985");
            CheckHash("Assets/_Game/Art/T05/Fonts/BlackOpsOne-Regular.ttf","282A825B5F294377387E3969F765408157DBEA8DA0F5D0AAE68C6BC704B145B3");
            Debug.Log("Asset license validation passed: exact source notices, build payload, removed EmojiOne and renamed SDF.");
        }
        private static void CheckHash(string path,string expected)
        {
            if(!File.Exists(path)) Fail("Missing license payload: "+path);
            using(var sha=SHA256.Create()) using(var stream=File.OpenRead(path))
                if(BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","")!=expected) Fail("Changed/stale license payload: "+path);
        }
        private static void Fail(string message) => throw new BuildFailedException(message+" Run AgentScripts/PrepareLegalNotices.ps1 and reimport before building.");
    }
}

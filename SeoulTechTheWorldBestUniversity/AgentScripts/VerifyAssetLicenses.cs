using System;
using System.IO;
using Game.Editor;
using UnityEditor.Build;

public static class VerifyAssetLicenses
{
    public static string Main()
    {
        VerifyLegalBeforeBuild.Validate();
        const string path = "Assets/StreamingAssets/Legal/Pretendard-OFL.txt";
        byte[] original = File.ReadAllBytes(path);
        bool rejected = false;
        try
        {
            File.WriteAllText(path, "Invalid license payload used only for validation.");
            try { VerifyLegalBeforeBuild.Validate(); }
            catch (BuildFailedException exception)
            {
                if (!exception.Message.Contains("Changed/stale license payload")) throw;
                rejected = true;
            }
        }
        finally { File.WriteAllBytes(path, original); }
        if (!rejected) throw new Exception("Build guard accepted an altered license.");
        VerifyLegalBeforeBuild.Validate();
        return "PASS: original license hashes and font sources, distribution payloads, SDF names and EmojiOne removal; altered license rejected and original bytes restored.";
    }
}

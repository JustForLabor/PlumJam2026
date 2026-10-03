using UnityEditor;
using UnityEngine;
public static class VerificationSession
{
    public static string Begin()
    {
        SessionState.SetBool("PlumJam.Verification.Background",Application.runInBackground);
        Application.runInBackground=true;
        return "Temporary runInBackground enabled.";
    }
    public static string Frame() => $"Frame={Time.frameCount}, playing={Application.isPlaying}, background={Application.runInBackground}";
    public static string End()
    {
        Application.runInBackground=SessionState.GetBool("PlumJam.Verification.Background",false);
        return "Original background setting restored.";
    }
}

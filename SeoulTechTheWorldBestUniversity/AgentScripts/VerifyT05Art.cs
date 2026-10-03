using System;
using System.IO;
using Game.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

public static class VerifyT05Art
{
    private static void Check(bool value,string message) { if(!value) throw new Exception(message); }
    public static string Main()
    {
        const string root="Assets/_Game/Art/T05";
        var theme=AssetDatabase.LoadAssetAtPath<PlumJamArtTheme>("Assets/_Game/Data/UI/T05ArtTheme.asset");
        Check(theme!=null&&theme.Sprites.Length==21,"Sprite catalog missing");
        foreach(var entry in theme.Sprites)
        {
            Check(entry.Sprite!=null,"Missing "+entry.Key);
            var path=AssetDatabase.GetAssetPath(entry.Sprite);Check(File.Exists(path+".meta"),"Missing meta "+path);
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            Check(!importer.mipmapEnabled&&importer.filterMode==FilterMode.Bilinear&&importer.spritePixelsPerUnit==256,"Sprite import settings "+entry.Key);
            if(entry.Key.StartsWith("Tile")) Check(entry.Sprite.border.x==28,"Tile slicing");
        }
        var ko=theme.KoreanFont;var display=theme.DisplayFont;
        Check(ko!=null&&display!=null&&ko.sourceFontFile!=null,"Font source missing");
        Check(ko.atlasPopulationMode==AtlasPopulationMode.Dynamic&&ko.isMultiAtlasTexturesEnabled,"Korean dynamic atlas");
        Check(display.atlasPopulationMode==AtlasPopulationMode.Static&&display.fallbackFontAssetTable.Contains(ko),"Display fallback");
        Check(ko.material!=null&&ko.atlasTextures[0]!=null&&AssetDatabase.Contains(ko.atlasTextures[0]),"Atlas not serialized");
        string sample="즉시 발사 장전 위력 웨이브 일시정지 재개 다시 시작 결과 처치 획득 재화 상점 업그레이드 구매 취소 해금 조작 안내 설정 효과음 최고 기록 방어선 스킬 미사일 대기 수";
        // This TMP version returns false from TryAddCharacters when every glyph already exists.
        Check(ko.HasCharacters(sample,out uint[] missing,false,true),"Missing UI glyphs: "+string.Join(",",missing??Array.Empty<uint>()));
        Check(display.HasCharacters("0123456789 WAVE POWER + - /",out uint[] absent,true,false),"Display glyphs");
        Check(FontEngine.LoadFontFace(ko.sourceFontFile,64)==FontEngineError.Success,"Load Korean face");
        int count=0;for(uint cp=0xAC00;cp<=0xD7A3;cp++) if(FontEngine.TryGetGlyphWithUnicodeValue(cp,GlyphLoadFlags.LOAD_NO_SCALE,out var glyph)) count++;
        Check(count==11172,"Incomplete Hangul coverage: "+count);
        EditorUtility.SetDirty(ko);AssetDatabase.SaveAssets();
        int clips=0;
        // Verify the shipped catalog; personal comparison WAVs are not release assets.
        string[] soundNames={"UiClick","Merge","Fire","Hit","EnemyKill","Misfire","BossWarning","LineHit",
            "BossKill","GameOver","GameStart","MergeBig","UiBack","WaveStart"};
        foreach(var name in soundNames)
        {
            string path=root+"/Audio/"+name+".wav";
            var clip=AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            Check(clip!=null&&clip.channels==1&&clip.length>0&&clip.length<1,"Invalid SFX "+path);
            var data=new float[clip.samples];Check(clip.GetData(data,0),"SFX unreadable");
            // Allow one PCM16 quantization unit around the nominal 0.95 peak ceiling.
            float peak=0;foreach(var value in data) peak=Mathf.Max(peak,Mathf.Abs(value));Check(peak>.05f&&peak<=.95f+1f/32768f,"Silent or clipped SFX");clips++;
        }
        Check(clips==14,"SFX count");
        Check(File.Exists(root+"/Fonts/Pretendard-OFL.txt")&&File.Exists(root+"/Fonts/BlackOpsOne-OFL.txt"),"License missing");
        foreach(string name in new[]{"T05NormalDiamond","T05BossHex"})
            Check(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Enemies/"+name+".prefab")!=null,"Prefab missing");
        return "PASS T05: 21 sprites/import settings/meta, serialized SDF atlases, Korean UI strings + 11172 Hangul syllables, numeric font fallback, 14 mono non-clipping SFX, licenses and 2 enemy art prefabs.";
    }
}

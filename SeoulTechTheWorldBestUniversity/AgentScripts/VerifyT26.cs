using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Game.Core;
using Game.Feedback;
using Game.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static class VerifyT26
{
    public static object Assets()
    {
        var results=new List<object>();
        foreach(string name in new[]{"MenuBgm","BattleBgm"})
        {
            string path="Assets/_Game/Art/T26/Audio/"+name+".wav";
            var clip=AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            Require(clip!=null&&clip.channels==2&&clip.frequency==44100,"imported stereo 44100Hz");
            var importer=(AudioImporter)AssetImporter.GetAtPath(path);
            Require(importer.defaultSampleSettings.loadType==AudioClipLoadType.Streaming&&importer.defaultSampleSettings.compressionFormat==AudioCompressionFormat.Vorbis,"streaming Vorbis");
            double sum=0;int count=0,peak=0,first=0,last=0;
            using(var reader=new BinaryReader(File.OpenRead(path)))
            {
                Require(new string(reader.ReadChars(4))=="RIFF","WAV RIFF");reader.BaseStream.Position=20;
                Require(reader.ReadInt16()==1&&reader.ReadInt16()==2&&reader.ReadInt32()==44100,"PCM stereo");
                reader.BaseStream.Position=34;Require(reader.ReadInt16()==16,"PCM16");reader.BaseStream.Position=44;
                while(reader.BaseStream.Position<reader.BaseStream.Length)
                {
                    int v=reader.ReadInt16();if(count==0)first=v;last=v;peak=Math.Max(peak,Math.Abs(v));sum+=(double)v*v;count++;
                }
            }
            Require(first==0&&last==0&&peak>1000&&peak<30000,"non-silent headroom and zero loop seam");
            Require(File.Exists(path+".meta"),"meta present");
            results.Add(new{name,seconds=clip.length,peak=peak/32768d,rms=Math.Sqrt(sum/count)/32768d});
        }
        return new{success=true,clips=results};
    }
    public static async Task<object> Flow()
    {
        Require(Application.isPlaying,"Play required");
        var audio=AudioManager.Instance;
        Require(audio!=null&&GameManager.Instance.State==GameState.Menu,"actual Menu/AudioManager");
        await Task.Delay(700);
        Require(audio.CurrentBgm==BgmId.Menu,"Menu BGM initial");var menu=ActiveBgm(audio);Require(menu!=null&&await MeasureOutput(menu)>0.001f,"Menu output audible");
        menu.time=menu.clip.length-.08f;await Task.Delay(250);
        Require(menu.isPlaying&&menu.time<1f&&await MeasureOutput(menu)>0.001f,"Menu loop crosses seam");
        // Guide is only the existing menu button; no tutorial is introduced in the reduced scope.
        var ui=UnityEngine.Object.FindFirstObjectByType<MenuScreenView>();
        var guide=ui.GetComponentsInChildren<Button>(true).First(b=>b.name=="GuideButton");
        audio.StopAllSfx();guide.onClick.Invoke();
        Require(audio.GetComponentsInChildren<AudioSource>().Any(s=>!s.loop&&s.isPlaying),"UI click invokes actual AudioManager");
        var click=guide.GetComponent<UiClickSound>();click.enabled=false;audio.StopAllSfx();guide.onClick.Invoke();
        Require(!audio.GetComponentsInChildren<AudioSource>().Any(s=>!s.loop&&s.isPlaying),"disabled click listener unsubscribed");
        click.enabled=true;guide.onClick.Invoke();
        Require(audio.GetComponentsInChildren<AudioSource>().Count(s=>!s.loop&&s.isPlaying)==1,"reenabled click has one listener");
        var start=ui.GetComponentsInChildren<Button>(true).First(b=>b.name=="StartButton");start.onClick.Invoke();
        Require(GameManager.Instance.State==GameState.Playing&&audio.CurrentBgm==BgmId.Battle,"real start switches Battle");
        await Task.Delay(700);var battle=ActiveBgm(audio);Require(battle!=null&&battle.clip.name=="BattleBgm"&&await MeasureOutput(battle)>0.001f,"Battle output after crossfade");
        EventManager.RaisePauseRequested();Require(GameManager.Instance.State==GameState.Paused,"real pause");
        int before=battle.timeSamples;await Task.Delay(200);
        Require(audio.CurrentBgm==BgmId.Battle&&battle.isPlaying&&battle.timeSamples>before,"Battle continues while timeScale zero");
        battle.time=battle.clip.length-.08f;await Task.Delay(250);
        Require(battle.isPlaying&&battle.time<1f&&await MeasureOutput(battle)>0.001f,"Battle loop crosses seam");
        EventManager.RaiseMenuRequested();await Task.Delay(700);
        Require(audio.CurrentBgm==BgmId.Menu&&ActiveBgm(audio).clip.name=="MenuBgm","menu return crossfade");
        var relay=UnityEngine.Object.FindFirstObjectByType<BgmStateRelay>();relay.enabled=false;
        EventManager.RaiseStartRequested();Require(audio.CurrentBgm==BgmId.Menu,"disabled relay unsubscribed");
        relay.enabled=true;Require(audio.CurrentBgm==BgmId.Battle,"reenabled relay reads live state");
        EventManager.RaisePlayerDefeated();Require(audio.CurrentBgm==BgmId.Battle,"GameOver preserves Battle");
        EventManager.RaiseRestartRequested();Require(audio.CurrentBgm==BgmId.Battle,"restart remains Battle");
        EventManager.RaisePauseRequested();EventManager.RaiseMenuRequested();
        return new{success=true,menuSeconds=20,battleSeconds=15,flow="Menu, click, Battle, pause, loop, Menu, unsubscribe, reenable, GameOver, restart"};
    }
    public static bool NoManager()
    {
        Require(AudioManager.Instance==null,"personal scene without manager");
        AudioManager.PlayBgm(BgmId.Menu);Require(!AudioManager.PlaySfx(SfxId.UiClick),"null-safe click");
        var menu=UnityEngine.Object.FindFirstObjectByType<MenuScreenView>();
        if(Application.isPlaying&&menu!=null)
        {
            menu.GetComponentsInChildren<Button>(true).First(b=>b.name=="GuideButton").onClick.Invoke();
            menu.GetComponentsInChildren<Button>(true).First(b=>b.name=="StartButton").onClick.Invoke();
            Require(GameManager.Instance.State==GameState.Playing,"buttons work without AudioManager");
        }
        return true;
    }
    private static AudioSource ActiveBgm(AudioManager manager)=>manager.GetComponentsInChildren<AudioSource>().FirstOrDefault(s=>s.loop&&s.isPlaying&&s.volume>0);
    private static float OutputPeak(AudioSource source){var samples=new float[256];source.GetOutputData(samples,0);return samples.Max(v=>Mathf.Abs(v));}
    private static async Task<float> MeasureOutput(AudioSource source)
    {
        // The first GetOutputData call starts Unity's history capture; poll subsequent DSP buffers.
        float peak=0;for(int i=0;i<20;i++){peak=Mathf.Max(peak,OutputPeak(source));await Task.Delay(10);}return peak;
    }
    private static void Require(bool value,string message){if(!value)throw new InvalidOperationException("T26: "+message);}
}

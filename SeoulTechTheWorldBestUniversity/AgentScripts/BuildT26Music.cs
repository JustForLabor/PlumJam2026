using System;
using System.IO;
using UnityEditor;
using UnityEngine;

// Original procedural music; no recordings, third-party samples, or borrowed melodies.
public static class BuildT26Music
{
    private const int Rate = 44100;
    public static object Run()
    {
        Directory.CreateDirectory("Assets/_Game/Art/T26/Audio");
        Make("MenuBgm",96,false); Make("BattleBgm",128,true);
        AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
        return new {success=true,menuSeconds=20,battleSeconds=15};
    }
    private static void Make(string name,int bpm,bool battle)
    {
        double beat=60d/bpm, duration=beat*32;
        int count=(int)Math.Round(duration*Rate);
        var samples=new double[count*2]; var random=new System.Random(battle?2602:2601);
        int[] roots=battle?new[]{45,45,41,43}:new[]{57,53,60,55};
        int[] intervals={0,7,12,3,7,15,12,7};
        double peak=0;
        for(int i=0;i<count;i++)
        {
            double time=(double)i/Rate, beats=time/beat;
            int chord=(int)(beats/8)%4, step=(int)(beats*2)%8;
            double noteTime=(beats*2-Math.Floor(beats*2))*beat/2;
            double beatTime=(beats-Math.Floor(beats))*beat;
            double noteEnv=Math.Min(1,noteTime/.012)*Math.Exp(-noteTime*(battle?12:8));
            double freq=Frequency(roots[chord]+intervals[step]);
            double arp=Math.Sin(2*Math.PI*freq*noteTime)+.18*Math.Sin(4*Math.PI*freq*noteTime);
            double bassFreq=Frequency(roots[chord]-12);
            double bass=Math.Sin(2*Math.PI*bassFreq*beatTime)*Math.Min(1,beatTime/.015)*Math.Exp(-beatTime*5);
            double chordTime=beats%8, padEnv=Math.Sin(Math.PI*chordTime/8);
            double pad=(Math.Sin(2*Math.PI*Frequency(roots[chord])*time)+Math.Sin(2*Math.PI*Frequency(roots[chord]+7)*time))*.04*padEnv;
            double noise=random.NextDouble()*2-1;
            double percussion=0;
            if(battle)
            {
                int b=(int)beats;
                percussion=(b%2==0?Math.Sin(2*Math.PI*(55*beatTime+45*(1-Math.Exp(-beatTime*35))/35))*Math.Exp(-beatTime*16)*.32:noise*Math.Exp(-beatTime*24)*.15);
                percussion+=noise*Math.Exp(-noteTime*100)*.035;
            }
            // Fade only the 5ms loop seam; endpoints are zero in the source PCM.
            double seam=Math.Min(1,Math.Min(time,(double)(count-1-i)/Rate)/.005);
            double center=(arp*noteEnv*(battle?.19:.14)+bass*(battle?.2:.1)+pad+percussion)*Math.Max(0,seam);
            double side=arp*noteEnv*.035*Math.Sin(2*Math.PI*beats/8)*Math.Max(0,seam);
            samples[i*2]=center+side; samples[i*2+1]=center-side;
            peak=Math.Max(peak,Math.Max(Math.Abs(samples[i*2]),Math.Abs(samples[i*2+1])));
        }
        string path="Assets/_Game/Art/T26/Audio/"+name+".wav";
        using(var writer=new BinaryWriter(File.Create(path)))
        {
            writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));writer.Write(36+count*4);writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));
            writer.Write(16);writer.Write((short)1);writer.Write((short)2);writer.Write(Rate);writer.Write(Rate*4);writer.Write((short)4);writer.Write((short)16);
            writer.Write(System.Text.Encoding.ASCII.GetBytes("data"));writer.Write(count*4);
            foreach(double value in samples)writer.Write((short)Math.Round(value/peak*.65*32767));
        }
        AssetDatabase.ImportAsset(path);
        var importer=(AudioImporter)AssetImporter.GetAtPath(path);
        importer.forceToMono=false;importer.loadInBackground=true;
        var settings=importer.defaultSampleSettings;
        settings.loadType=AudioClipLoadType.Streaming;settings.compressionFormat=AudioCompressionFormat.Vorbis;settings.quality=.75f;
        importer.defaultSampleSettings=settings;importer.SaveAndReimport();
    }
    private static double Frequency(int midi)=>440*Math.Pow(2,(midi-69)/12d);
}

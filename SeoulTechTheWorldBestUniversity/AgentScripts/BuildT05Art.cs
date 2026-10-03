using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static class BuildT05Art
{
    private const string Root = "Assets/_Game/Art/T05";
    private const string ScenePath = "Assets/_Game/Scenes/Scene_goes00_T05ArtPreview.unity";
    private static readonly Color Red = new Color32(255, 43, 37, 255);
    private static readonly Color White = new Color32(244, 242, 237, 255);
    private static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
    private static Color Hex(byte r, byte g, byte b) => new Color32(r, g, b, 255);
    private static bool Polygon(float x, float y, params Vector2[] points)
    {
        bool inside = false;
        for (int i = 0, j = points.Length - 1; i < points.Length; j = i++)
            if ((points[i].y > y) != (points[j].y > y) && x < (points[j].x - points[i].x) * (y - points[i].y) / (points[j].y - points[i].y) + points[i].x) inside = !inside;
        return inside;
    }
    private static bool Chamfer(float x, float y, float inset, float cut) =>
        x >= inset && y >= inset && x <= 1-inset && y <= 1-inset &&
        x+y >= 2*inset+cut && x+y <= 2-2*inset-cut &&
        x-y <= 1-2*inset-cut && y-x <= 1-2*inset-cut;
    private static Sprite Texture(string name, int size, Func<float,float,Color> pixel, bool sliced = false, bool repeat = false)
    {
        var texture = new Texture2D(size,size,TextureFormat.RGBA32,false);
        var pixels = new Color32[size*size];
        for (int y=0; y<size; y++) for (int x=0; x<size; x++)
        {
            Color c = Color.clear; float alpha=0;
            for (int sy=0; sy<2; sy++) for (int sx=0; sx<2; sx++)
            { var s = pixel((x+(sx+.5f)/2)/size,(y+(sy+.5f)/2)/size); c.r+=s.r*s.a; c.g+=s.g*s.a; c.b+=s.b*s.a; alpha+=s.a; }
            if (alpha>0) { c.r/=alpha; c.g/=alpha; c.b/=alpha; } c.a=alpha/4; pixels[y*size+x]=c;
        }
        texture.SetPixels32(pixels); texture.Apply();
        string path=Root+"/Sprites/"+name+".png";
        File.WriteAllBytes(path,texture.EncodeToPNG()); Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(path);
        var importer=(TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType=TextureImporterType.Sprite; importer.spritePixelsPerUnit=256;
        importer.spriteImportMode=SpriteImportMode.Single; importer.alphaIsTransparency=true;
        importer.mipmapEnabled=false; importer.filterMode=FilterMode.Bilinear;
        importer.wrapMode=repeat?TextureWrapMode.Repeat:TextureWrapMode.Clamp;
        importer.textureCompression=TextureImporterCompression.Uncompressed;
        if(sliced) importer.spriteBorder=new Vector4(28,28,28,28);
        var settings=new TextureImporterSettings(); importer.ReadTextureSettings(settings);
        settings.spriteMeshType=SpriteMeshType.FullRect; importer.SetTextureSettings(settings);
        importer.SaveAndReimport();
        var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(path); sprites[name]=sprite; return sprite;
    }
    private static TMP_FontAsset Font(string name,string source,string chars, bool dynamic)
    {
        string path=Root+"/Fonts/"+name+".asset";
        var font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
        if(font!=null) return font;
        var original=AssetDatabase.LoadAssetAtPath<UnityEngine.Font>(Root+"/Fonts/"+source);
        if(original==null) throw new Exception("Font source missing: "+source);
        font=TMP_FontAsset.CreateFontAsset(original,64,8,GlyphRenderMode.SDFAA,1024,1024,AtlasPopulationMode.Dynamic,true);
        font.name=name;var face=font.faceInfo;face.familyName=name.Replace(" SDF","");font.faceInfo=face;
        if(!font.TryAddCharacters(chars,out string missing)) throw new Exception("Missing glyphs: "+missing);
        if(!dynamic) font.atlasPopulationMode=AtlasPopulationMode.Static;
        AssetDatabase.CreateAsset(font,path); AssetDatabase.AddObjectToAsset(font.material,font);
        foreach(var atlas in font.atlasTextures) AssetDatabase.AddObjectToAsset(atlas,font);
        EditorUtility.SetDirty(font); return font;
    }
    public static string Main()
    {
        if(EditorApplication.isPlaying) throw new Exception("Stop Play mode before building assets.");
        Directory.CreateDirectory(Root+"/Sprites"); Directory.CreateDirectory("Assets/_Game/Data/UI");
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        foreach(var t in new[]{"Dark","Red","Light","Loaded","Empty","Frame"})
        {
            string type=t;
            Texture("Tile"+t,256,(x,y)=>{
                if(!Chamfer(x,y,.02f,.06f)) return Color.clear;
                bool border=!Chamfer(x,y,.036f,.056f);
                if(type=="Frame") return border?Red:Color.clear;
                var top=type=="Red"?Hex(255,54,44):type=="Light"?Hex(247,244,234):type=="Loaded"?Hex(65,11,14):type=="Empty"?Hex(15,16,16):Hex(79,81,80);
                var bottom=type=="Red"?Hex(218,27,24):type=="Light"?Hex(222,219,211):type=="Loaded"?Hex(30,6,8):type=="Empty"?Hex(10,11,11):Hex(42,44,43);
                return border ? (type=="Loaded"?Red:type=="Empty"?Hex(71,74,73):Color.Lerp(top,White,.35f)) : Color.Lerp(bottom,top,y);
            },true);
        }
        Texture("Heart",128,(x,y)=>{
            bool l=(x-.32f)*(x-.32f)+(y-.67f)*(y-.67f)<.22f*.22f;
            bool r=(x-.68f)*(x-.68f)+(y-.67f)*(y-.67f)<.22f*.22f;
            bool tri=Polygon(x,y,new Vector2(.1f,.64f),new Vector2(.9f,.64f),new Vector2(.5f,.12f));
            return l||r||tri?Color.white:Color.clear;
        });
        Texture("Pause",128,(x,y)=>y>.15f&&y<.85f&&((x>.2f&&x<.4f)||(x>.6f&&x<.8f))?Color.white:Color.clear);
        Texture("Plus",128,(x,y)=> (x>.44f&&x<.56f&&y>.2f&&y<.8f)||(y>.44f&&y<.56f&&x>.2f&&x<.8f)?Color.white:Color.clear);
        Texture("Projectile",128,(x,y)=>{
            float dy=Mathf.Max(0,Mathf.Abs(y-.5f)-.3f); return (x-.5f)*(x-.5f)+dy*dy<.045f*.045f?Color.white:Color.clear;
        });
        Texture("EnemyBullet",128,(x,y)=>(x-.5f)*(x-.5f)+(y-.5f)*(y-.5f)<.3f*.3f?Color.white:Color.clear);
        Texture("EnemyDiamond",256,(x,y)=>{
            float v=Mathf.Abs(x-.5f)/.38f+Mathf.Abs(y-.5f)/.47f; return v<=1&&v>=.23f?Color.white:Color.clear;
        });
        Texture("EnemyHex",256,(x,y)=>{
            float dx=Mathf.Abs(x-.5f),dy=Mathf.Abs(y-.5f);
            bool outer=dx<=.35f&&dy<=.43f&&dy+dx*.57735f<=.43f;
            bool inner=dx<=.30f&&dy<=.37f&&dy+dx*.57735f<=.37f;
            bool dot=dx*dx+dy*dy<.08f*.08f;
            return outer&&!inner||dot?Color.white:Color.clear;
        });
        Texture("Turret",256,(x,y)=>{
            bool outer=Polygon(x,y,new Vector2(.5f,.94f),new Vector2(.07f,.08f),new Vector2(.5f,.24f),new Vector2(.93f,.08f));
            bool inner=Polygon(x,y,new Vector2(.5f,.68f),new Vector2(.35f,.37f),new Vector2(.65f,.37f));
            return outer&&!inner?Color.white:Color.clear;
        });
        Texture("TurretCore",128,(x,y)=>Polygon(x,y,new Vector2(.5f,.85f),new Vector2(.13f,.14f),new Vector2(.87f,.14f))?Color.white:Color.clear);
        Texture("SkillBurst",128,(x,y)=>{
            float dx=x-.5f,dy=y-.5f,r=Mathf.Sqrt(dx*dx+dy*dy); float a=Mathf.Atan2(dy,dx);
            return r<.10f||(r>.21f&&r<.29f)||(r>.33f&&r<.45f&&Mathf.Abs(Mathf.Sin(4*a))<.18f)?Color.white:Color.clear;
        });
        Texture("SkillPierce",128,(x,y)=>{
            bool beam=Mathf.Abs(x-.5f)<.05f&&y>.13f&&y<.70f;
            bool arrow=Polygon(x,y,new Vector2(.5f,.93f),new Vector2(.24f,.62f),new Vector2(.76f,.62f));
            return beam||arrow?Color.white:Color.clear;
        });
        Texture("Chevron",128,(x,y)=>{
            float d=Mathf.Abs(y-.5f); return x>.34f+d&&x<.45f+d&&d<.34f?Color.white:Color.clear;
        });
        Texture("GaugeRing",256,(x,y)=>{
            float r=Vector2.Distance(new Vector2(x,y),new Vector2(.5f,.5f)); return r>.43f&&r<.47f?Color.white:Color.clear;
        });
        Texture("HazardStripe",128,(x,y)=>y>.3f&&y<.7f&&((x+y)*5)%1<.52f?Color.white:Color.clear);
        Texture("Starfield",512,(x,y)=>{
            int ix=(int)(x*512),iy=(int)(y*512); int gx=ix/40,gy=iy/40;
            uint h=unchecked((uint)(gx*374761393+gy*668265263)); h=(h^(h>>13))*1274126177u;
            float lum=.038f;
            if(ix%80==0) lum+=.018f;
            if(ix%40==(int)(h%30)+5&&iy%40==(int)((h>>8)%30)+5) lum+=.10f;
            return new Color(lum,lum+.002f,lum+.002f,1);
        },false,true);
        string ascii=new string(Enumerable.Range(32,95).Select(i=>(char)i).ToArray());
        var korean=Font("PJ Korean UI SDF","Pretendard-Bold.ttf",ascii+"머지디펜스슈팅시작즉발사장전위력웨이브일정재개다메뉴결과처치획득화상점강구매취소해금안내설음효볼륨기록대수체최고신한글테스트가나다라마바사아자차카타파하",true);
        var display=Font("PJ Display SDF","BlackOpsOne-Regular.ttf",ascii,false);
        display.fallbackFontAssetTable=new List<TMP_FontAsset>{korean}; EditorUtility.SetDirty(display);
        var theme=AssetDatabase.LoadAssetAtPath<PlumJamArtTheme>("Assets/_Game/Data/UI/T05ArtTheme.asset");
        if(theme==null){theme=ScriptableObject.CreateInstance<PlumJamArtTheme>(); AssetDatabase.CreateAsset(theme,"Assets/_Game/Data/UI/T05ArtTheme.asset");}
        theme.DisplayFont=display; theme.KoreanFont=korean;
        theme.Sprites=sprites.Select(k=>new PlumJamArtTheme.SpriteEntry{Key=k.Key,Sprite=k.Value}).ToArray();
        EditorUtility.SetDirty(theme); AssetDatabase.SaveAssets();
        BuildEnemyArt("T05NormalDiamond", sprites["EnemyDiamond"], Red, display);
        BuildEnemyArt("T05BossHex", sprites["EnemyHex"], White, display);
        BuildAudio();
        BuildPreview(korean,display);
        return "T05: "+sprites.Count+" sprites, Korean dynamic SDF + display static SDF with fallback, theme, "+ScenePath;
    }
    private static void BuildEnemyArt(string name,Sprite sprite,Color color,TMP_FontAsset font)
    {
        var go=new GameObject(name);
        try
        {
            var visualGo=new GameObject("Visual");visualGo.transform.SetParent(go.transform,false);
            var visual=visualGo.AddComponent<SpriteRenderer>();visual.sprite=sprite;visual.color=color;
            visualGo.transform.localScale=Vector3.one*.8f;
            var labelGo=new GameObject("HpLabel");labelGo.transform.SetParent(go.transform,false);
            labelGo.transform.localPosition=new Vector3(0,.6f,0);
            var label=labelGo.AddComponent<TextMeshPro>();label.font=font;label.color=White;
            label.fontSize=5;label.text="4";label.alignment=TextAlignmentOptions.Center;
            label.rectTransform.sizeDelta=new Vector2(3,1);
            label.GetComponent<MeshRenderer>().sortingOrder=10;
            PrefabUtility.SaveAsPrefabAsset(go,"Assets/_Game/Prefabs/Enemies/"+name+".prefab");
        }
        finally { Object.DestroyImmediate(go); }
    }
    private static void BuildAudio()
    {
        Directory.CreateDirectory(Root+"/Audio");
        string[] names={"UiClick","Merge","Fire","Hit","EnemyKill","Misfire","BossWarning","LineHit"};
        float[] durations={.06f,.16f,.19f,.09f,.28f,.18f,.55f,.26f};
        float[] starts={1100,440,190,360,420,130,220,100};
        for(int n=0;n<names.Length;n++)
        {
            int samples=(int)(44100*durations[n]); var random=new System.Random(500+n);double phase=0;
            string path=Root+"/Audio/"+names[n]+".wav";
            using(var writer=new BinaryWriter(File.Create(path)))
            {
                writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));writer.Write(36+samples*2);writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));
                writer.Write(16);writer.Write((short)1);writer.Write((short)1);writer.Write(44100);writer.Write(88200);writer.Write((short)2);writer.Write((short)16);
                writer.Write(System.Text.Encoding.ASCII.GetBytes("data"));writer.Write(samples*2);
                for(int i=0;i<samples;i++)
                {
                    double t=(double)i/samples;
                    double freq=starts[n]*(n==1?1+t:n==6?1+.18*Math.Sin(t*20):1-.72*t);
                    phase+=2*Math.PI*freq/44100;
                    double noise=n>=2&&n!=6?(random.NextDouble()*2-1)*.2:0;
                    double tone=Math.Sin(phase)*.65+Math.Sin(phase*2)*.15+noise;
                    double env=Math.Min(1,i/180.0)*Math.Pow(1-t,2);
                    writer.Write((short)(tone*env*14000));
                }
            }
            AssetDatabase.ImportAsset(path);var importer=(AudioImporter)AssetImporter.GetAtPath(path);
            importer.forceToMono=true;var settings=importer.defaultSampleSettings;
            settings.loadType=AudioClipLoadType.DecompressOnLoad;settings.compressionFormat=AudioCompressionFormat.PCM;
            importer.defaultSampleSettings=settings;importer.SaveAndReimport();
        }
    }
    private static void BuildPreview(TMP_FontAsset korean,TMP_FontAsset display)
    {
        var previous=SceneManager.GetActiveScene();
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
        var cameraGo=new GameObject("Art Preview Camera"); var camera=cameraGo.AddComponent<Camera>();
        cameraGo.transform.position=new Vector3(0,0,-10); camera.orthographic=true; camera.orthographicSize=11.7f;
        camera.clearFlags=CameraClearFlags.SolidColor; camera.backgroundColor=Hex(9,10,10);
        var canvasGo=new GameObject("T05 Art Board",typeof(RectTransform),typeof(Canvas));
        var canvas=canvasGo.GetComponent<Canvas>(); canvas.renderMode=RenderMode.WorldSpace; canvas.worldCamera=camera;
        var board=canvasGo.GetComponent<RectTransform>(); board.sizeDelta=new Vector2(1080,2340); board.localScale=Vector3.one*.01f;
        RectTransform Rect(string name,Transform parent,float x,float y,float w,float h)
        {
            var go=new GameObject(name,typeof(RectTransform)); go.transform.SetParent(parent,false);
            var rt=go.GetComponent<RectTransform>(); rt.anchorMin=rt.anchorMax=new Vector2(.5f,.5f);
            rt.anchoredPosition=new Vector2(x-540,1170-y); rt.sizeDelta=new Vector2(w,h); return rt;
        }
        Image Img(string key,float x,float y,float w,float h,Color color,bool slice=false)
        { var rt=Rect(key,board,x,y,w,h); var img=rt.gameObject.AddComponent<Image>(); img.sprite=sprites[key]; img.color=color; img.raycastTarget=false; if(slice) {img.type=Image.Type.Sliced;img.pixelsPerUnitMultiplier=.4f;} return img; }
        void Label(string text,float x,float y,float w,float h,float size,Color color,bool ko=false)
        { var rt=Rect(text,board,x,y,w,h);var label=rt.gameObject.AddComponent<TextMeshProUGUI>();label.font=ko?korean:display;label.text=text;label.fontSize=size;label.color=color;label.alignment=TextAlignmentOptions.Center;label.raycastTarget=false; }
        void Line(float x,float y,float w,Color color)
        { var rt=Rect("Divider",board,x,y,w,1.5f);rt.gameObject.AddComponent<Image>().color=color; }
        Img("Starfield",540,1170,1080,2340,Color.white);
        for(int i=0;i<3;i++) Img("Heart",72+i*60,64,52,52,Red);
        Label("WAVE <color=#FF2B25>03</color>",540,65,430,72,38,White);
        Line(363,65,90,Color.gray);Line(717,65,90,Color.gray);Img("Pause",1000,65,55,55,White);
        float[] ex={120,278,412,540,670,802,960};float[] ey={216,300,206,342,206,300,216};
        for(int i=0;i<ex.Length;i++) Img(i==2||i==3||i==4?"EnemyHex":"EnemyDiamond",ex[i],ey[i],88,105,i==2||i==3||i==4?Hex(173,176,174):Red);
        float[] bx={149,278,392,540,688,802,931,312,768,209,871};float[] by={339,426,545,440,545,426,339,686,686,866,866};
        for(int i=0;i<bx.Length;i++) Img("EnemyBullet",bx[i],by[i],40,40,Red);
        for(int i=0;i<3;i++) Img("Projectile",540,590+i*138,80,72,White);
        Img("Turret",540,985,119,119,White);Img("TurretCore",540,980,25,25,Red);
        Line(210,1090,390,White);Line(870,1090,390,White);
        Label("POWER <color=#FF2B25>16</color>",540,1090,270,65,28,Hex(170,171,169));
        Img("HazardStripe",90,1110,130,28,Hex(90,93,91));Img("HazardStripe",990,1110,130,28,Hex(90,93,91));
        int[] values={2,4,2,0,1,2,0,0,4,8,0,1,0,16,2,0};
        for(int i=0;i<16;i++)
        {
            int v=values[i];float x=170+(i%4)*248,y=1256+(i/4)*234;
            string tile=v==0?"TileEmpty":v==4?"TileRed":v==8?"TileLight":v==16?"TileLoaded":"TileDark";
            Img(tile,x,y,224,214,Color.white,true);
            if(v==0) Img("Plus",x,y,68,68,Hex(52,56,54)); else Label(v.ToString(),x,y+4,205,175,v>=16?126:151,v==8?Hex(10,11,11):White);
            if(v==16) Img("TileFrame",x,y,228,218,Color.white,true);
        }
        // Static visual sample only: game input and automatic firing belong to Combat/UI tasks.
        Img("TileDark",115,2190,150,150,Color.white,true);Img("SkillBurst",115,2173,68,68,White);Label("스킬 1",115,2224,136,35,20,White,true);
        Img("TileRed",540,2190,610,150,Color.white,true);Label("즉시 발사",540,2178,500,90,54,Hex(10,11,11),true);Label("장전 위력 16",540,2228,440,35,22,Hex(35,10,10),true);
        Img("TileDark",965,2190,150,150,Color.white,true);Img("SkillPierce",965,2173,68,68,White);Label("스킬 2",965,2224,136,35,20,White,true);
        Label("ART PREVIEW / T05",540,2300,550,35,16,Hex(94,97,95));
        Canvas.ForceUpdateCanvases();
        Directory.CreateDirectory("Assets/_Game/Scenes");EditorSceneManager.SaveScene(scene,ScenePath);
        // Render a standalone portrait proof without changing the user's Game view size.
        Directory.CreateDirectory("Docs/T05");var rtCapture=new RenderTexture(540,1170,24);camera.targetTexture=rtCapture;camera.Render();
        var last=RenderTexture.active;RenderTexture.active=rtCapture;var image=new Texture2D(540,1170,TextureFormat.RGB24,false);
        image.ReadPixels(new Rect(0,0,540,1170),0,0);image.Apply();File.WriteAllBytes("Docs/T05/art-preview.png",image.EncodeToPNG());
        RenderTexture.active=last;camera.targetTexture=null;rtCapture.Release();Object.DestroyImmediate(rtCapture);Object.DestroyImmediate(image);
        EditorSceneManager.CloseScene(scene,true); if(previous.IsValid()) SceneManager.SetActiveScene(previous);
        AssetDatabase.Refresh();
    }
}

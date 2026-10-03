using System.IO;
using Game.Enemies;
using Game.Enemies.Demo;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BuildEnemyDemo
{
    public static string Main()
    {
        const string root = "Assets/_Game";
        Directory.CreateDirectory(root + "/Data/Enemies");
        Directory.CreateDirectory(root + "/Prefabs/Enemies");
        Directory.CreateDirectory(root + "/Art/Enemies");
        Directory.CreateDirectory(root + "/Scenes");
        // Procedural placeholder created for this project; no external art dependency.
        var texture = new Texture2D(32, 32);
        for (int y = 0; y < 32; y++) for (int x = 0; x < 32; x++)
            texture.SetPixel(x, y, x >= 2 && x < 30 && y >= 2 && y < 30 ? Color.white : Color.clear);
        texture.Apply();
        string imagePath = root + "/Art/Enemies/EnemyPlaceholder.png";
        File.WriteAllBytes(imagePath, texture.EncodeToPNG()); Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(imagePath);
        var importer = (TextureImporter)AssetImporter.GetAtPath(imagePath);
        importer.textureType = TextureImporterType.Sprite; importer.spritePixelsPerUnit = 40;
        importer.filterMode = FilterMode.Point; importer.SaveAndReimport();
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(imagePath);
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(root + "/Art/Enemies/EnemyNumbers.asset");
        if (font == null)
        {
            string fontSource = "Library/PackageCache/com.unity.2d.pixel-perfect@e3ae982b672d/Samples~/Scenes and Extras/Scenes/Fonts/RobotoCondensed-Bold.ttf";
            string sourceDirectory = Path.GetDirectoryName(fontSource);
            if (!File.Exists(fontSource))
            {
                fontSource = Directory.GetFiles("Library/PackageCache", "RobotoCondensed-Bold.ttf", SearchOption.AllDirectories)[0];
                sourceDirectory = Path.GetDirectoryName(fontSource);
            }
            string fontPath = root + "/Art/Enemies/RobotoCondensed-Bold.ttf";
            File.Copy(fontSource, fontPath, true);
            File.Copy(Path.Combine(sourceDirectory, "LICENSE.txt"), root + "/Art/Enemies/Roboto-LICENSE.txt", true);
            AssetDatabase.ImportAsset(fontPath);
            font = TMP_FontAsset.CreateFontAsset(AssetDatabase.LoadAssetAtPath<Font>(fontPath));
            font.name = "EnemyNumbers";
            font.TryAddCharacters("0123456789");
            AssetDatabase.CreateAsset(font, root + "/Art/Enemies/EnemyNumbers.asset");
            AssetDatabase.AddObjectToAsset(font.material, font);
            foreach (var atlas in font.atlasTextures) AssetDatabase.AddObjectToAsset(atlas, font);
        }
        Enemy MakePrefab(string name, Color color, float scale)
        {
            var go = new GameObject(name); var enemy = go.AddComponent<Enemy>();
            var visual = new GameObject("Visual"); visual.transform.SetParent(go.transform, false);
            var renderer = visual.AddComponent<SpriteRenderer>(); renderer.sprite = sprite; renderer.color = color;
            visual.transform.localScale = Vector3.one * scale;
            var labelGo = new GameObject("HpLabel"); labelGo.transform.SetParent(go.transform, false);
            labelGo.transform.localPosition = new Vector3(0, .6f * scale, 0);
            var label = labelGo.AddComponent<TextMeshPro>(); label.font = font; label.fontSize = 5;
            label.alignment = TextAlignmentOptions.Center; label.color = Color.white; label.text = "4";
            label.GetComponent<MeshRenderer>().sortingOrder = 10;
            label.rectTransform.sizeDelta = new Vector2(3, 1);
            var serialized = new SerializedObject(enemy);
            serialized.FindProperty("visual").objectReferenceValue = renderer;
            serialized.FindProperty("hpLabel").objectReferenceValue = label;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, root + "/Prefabs/Enemies/" + name + ".prefab");
            Object.DestroyImmediate(go); return prefab.GetComponent<Enemy>();
        }
        T Asset<T>(string filename) where T : ScriptableObject
        {
            string path = root + "/Data/Enemies/" + filename + ".asset";
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null) { asset = ScriptableObject.CreateInstance<T>(); AssetDatabase.CreateAsset(asset, path); }
            return asset;
        }
        var normal = Asset<EnemyData>("Normal"); normal.Prefab = MakePrefab("NormalEnemy", new Color(.4f, .9f, .8f), 1);
        normal.Hp = 4; normal.IsBoss = false;
        var boss = Asset<EnemyData>("Boss"); boss.Prefab = MakePrefab("BossEnemy", new Color(1, .4f, .4f), 1.6f);
        boss.Hp = 32; boss.IsBoss = true; boss.SpeedRatioPerSec = .04f; boss.LineDamage = 3; boss.Reward = 10;
        var waves = Asset<WaveData>("DefaultWaves");
        waves.Normals = new[] { new WaveData.NormalEntry { Enemy = normal, FromWave = 1, Weight = 1 } };
        waves.Bosses = new[] { boss };
        var hp = Asset<PlayerHealthData>("DefaultHealth");
        var contact = Asset<PointContactRuleAsset>("PivotContact");
        foreach (var asset in new ScriptableObject[] { normal, boss, waves, hp, contact, font }) EditorUtility.SetDirty(asset);
        AssetDatabase.SaveAssets();
        // Additive creation preserves the user's currently open scene.
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        var cameraGo = new GameObject("Main Camera"); var camera = cameraGo.AddComponent<Camera>();
        cameraGo.tag = "MainCamera"; cameraGo.transform.position = new Vector3(0, .5f, -10);
        camera.orthographic = true; camera.orthographicSize = 5; camera.backgroundColor = new Color(.06f, .09f, .15f);
        camera.clearFlags = CameraClearFlags.SolidColor;
        var enemies = new GameObject("Enemies");
        var registry = enemies.AddComponent<EnemyRegistry>(); var spawner = enemies.AddComponent<EnemySpawner>();
        var controller = enemies.AddComponent<HealthController>(); var demo = enemies.AddComponent<EnemyModuleDemo>();
        void Assign(Object target, string property, Object value)
        { var so = new SerializedObject(target); so.FindProperty(property).objectReferenceValue = value; so.ApplyModifiedPropertiesWithoutUndo(); }
        Assign(spawner, "playfield.target", demo); Assign(spawner, "registry", registry);
        Assign(spawner, "waveData", waves); Assign(spawner, "poolRoot", enemies.transform); Assign(spawner, "contactRule", contact);
        Assign(controller, "data", hp);
        Assign(demo, "registry", registry); Assign(demo, "spawner", spawner); Assign(demo, "health", controller);
        var lineGo = new GameObject("Defense Line"); var line = lineGo.AddComponent<LineRenderer>();
        line.positionCount = 2; line.SetPositions(new[] { new Vector3(-4, -3), new Vector3(4, -3) });
        line.startWidth = line.endWidth = .04f;
        line.sharedMaterial = AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");
        line.startColor = line.endColor = new Color(1, .4f, .4f);
        string scenePath = root + "/Scenes/EnemyModuleDemo.unity";
        EditorSceneManager.SaveScene(scene, scenePath); EditorSceneManager.CloseScene(scene, true);
        AssetDatabase.Refresh();
        return scenePath;
    }
}

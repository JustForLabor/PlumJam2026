using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Combat;
using Game.Core;
using Game.Craft;
using Game.Enemies;
using Game.Meta;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// 밸런스 편집 창(10/5 T46, 에디터 전용). 메뉴 PlumJam/밸런스.
    /// 탭: 난이도(WaveData·일반/보스 EnemyData·PlayerHealthData) / 전투(CombatConfig·약한 탄 피해 비율) / 상점(MetaConfig 행 + 같은 줄에 효과 크기) / 그리드(SpawnRules·BoardRules).
    /// 편집은 기존 에셋의 SerializedObject로 해서 Undo가 되고, 저장 버튼(또는 File > Save Project)으로 에셋 파일에 쓴다.
    /// 미리보기 표는 런타임 Logic(WaveSchedule·WaveRules·UpgradeRule·DamageCalculator·CritRule·WaitingSlots·CraftUpgradeRules·PlayerHealthData)을 그대로 불러 계산한다(공식 복제 없음).
    /// 에셋은 타입으로 찾고 MainScene·프리팹이 참조하는 것을 기본으로 고른다(검증용 *Verification* 에셋은 기본에서 제외).
    /// </summary>
    public sealed class BalanceWindow : EditorWindow
    {
        private static readonly string[] Tabs = { "난이도", "전투", "상점", "그리드" };
        private const int PreviewWaves = 30, PreviewShopLevels = 15, PreviewBlockLevels = 12;

        private int tab;
        private Vector2 scroll;
        private readonly Dictionary<Type, int> picked = new Dictionary<Type, int>();
        private readonly Dictionary<UnityEngine.Object, SerializedObject> serialized = new Dictionary<UnityEngine.Object, SerializedObject>();
        private string referenceText; // MainScene·프리팹 YAML(기본 선택용 GUID 검색)

        [MenuItem("PlumJam/밸런스")]
        public static void Open() => GetWindow<BalanceWindow>("밸런스").Show();

        private void OnEnable() { referenceText = null; Undo.undoRedoPerformed += Repaint; }
        private void OnDisable() => Undo.undoRedoPerformed -= Repaint;
        private void OnProjectChange() { serialized.Clear(); referenceText = null; Repaint(); }

        private void OnGUI()
        {
            tab = GUILayout.Toolbar(tab, Tabs);
            EditorGUILayout.Space(4);
            scroll = EditorGUILayout.BeginScrollView(scroll);
            switch (tab)
            {
                case 0: DrawDifficulty(); break;
                case 1: DrawCombat(); break;
                case 2: DrawShop(); break;
                case 3: DrawGrid(); break;
            }
            EditorGUILayout.EndScrollView();
        }

        // ───────── 탭 ─────────

        private void DrawDifficulty()
        {
            var wave = Pick<WaveData>("웨이브(WaveData)");
            var health = Pick<PlayerHealthData>("플레이어 체력(PlayerHealthData)");
            if (wave == null) return;
            EditAsset(wave, "웨이브");
            if (wave.Normals != null)
                foreach (var normal in wave.Normals.Where(n => n != null)) EditAsset(normal, "일반 적: " + normal.name);
            if (wave.Boss != null) EditAsset(wave.Boss, "보스: " + wave.Boss.name);
            if (health != null) EditAsset(health, "플레이어 체력");
            Preview("웨이브 미리보기(1~30)", () => WavePreview(wave));
        }

        private void DrawCombat()
        {
            var combat = Pick<CombatConfig>("전투(CombatConfig)");
            var wave = Pick<WaveData>("웨이브(WaveData)", false);
            if (combat == null) return;
            EditAsset(combat, "전투");
            if (wave != null)
            {
                foreach (var data in EnemyDatas(wave)) EditFields(data, "약한 탄 피해 비율: " + data.name, "WeakHitRatio");
            }
            Preview($"블록 위력 미리보기(레벨 1~{PreviewBlockLevels})", () => BlockPreview(combat));
        }

        private void DrawShop()
        {
            var meta = Pick<MetaConfig>("상점(MetaConfig)");
            var combat = Pick<CombatConfig>("전투(CombatConfig)", false);
            var health = Pick<PlayerHealthData>("플레이어 체력(PlayerHealthData)", false);
            var spawn = Pick<SpawnRulesAsset>("블록 생성(SpawnRules)", false);
            var board = Pick<BoardRulesAsset>("판(BoardRules)", false);
            if (meta == null) return;

            SerializedObject so = Serialized(meta);
            so.Update();
            EditorGUILayout.PropertyField(so.FindProperty("overflowCostGrowth"), new GUIContent("목록 뒤 가격 증가율", "무제한 행은 목록을 다 쓴 뒤 마지막 가격 × 이 값^(초과 레벨)"));
            SerializedProperty rows = so.FindProperty("upgrades");
            for (int i = 0; i < rows.arraySize; i++)
            {
                SerializedProperty row = rows.GetArrayElementAtIndex(i);
                var id = (UpgradeId)row.FindPropertyRelative("id").intValue;
                if (row.FindPropertyRelative("maxLevel").intValue == 0 && !row.FindPropertyRelative("unlimited").boolValue) continue; // 팔지 않는 행
                EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                string name = row.FindPropertyRelative("displayName").stringValue;
                EditorGUILayout.LabelField($"{(string.IsNullOrEmpty(name) ? id.ToString() : name)} ({id})", EditorStyles.boldLabel);
                EditorGUILayout.PropertyField(row.FindPropertyRelative("unlimited"), new GUIContent("레벨 상한 없음"));
                EditorGUILayout.PropertyField(row.FindPropertyRelative("costs"), new GUIContent("가격 목록(레벨 1부터)"), true);
                so.ApplyModifiedProperties();
                DrawEffectField(id, combat, health, spawn);
                so.Update();
                PreviewInline(() => ShopPreview(meta, id, combat, health, spawn, board));
                EditorGUILayout.EndVertical();
            }
            if (so.ApplyModifiedProperties()) Repaint();
            SaveButtons(meta, combat, health, spawn);
        }

        private void DrawGrid()
        {
            var spawn = Pick<SpawnRulesAsset>("블록 생성(SpawnRules)");
            var board = Pick<BoardRulesAsset>("판(BoardRules)");
            if (spawn != null) EditAsset(spawn, "블록 생성");
            if (board != null) EditAsset(board, "판");
        }

        // 상점 행과 같은 줄에 그 업그레이드의 효과 크기(다른 에셋 필드)를 보여 준다.
        private void DrawEffectField(UpgradeId id, CombatConfig combat, PlayerHealthData health, SpawnRulesAsset spawn)
        {
            switch (id)
            {
                case UpgradeId.BaseDamage:
                    EffectField(combat, "damageBonusPercentPerUpgradeLevel", "효과: 레벨당 모든 블록 위력 +%");
                    EffectField(combat, "baseDamagePerUpgradeLevel", "효과: 레벨당 기본 데미지 +");
                    break;
                case UpgradeId.CritChance: EffectField(combat, "critChancePerLevel", "효과: 레벨당 치명타 확률(0~1)"); break;
                case UpgradeId.WaitingSlots: EffectField(combat, "waitingSlotsPerLevel", "효과: 레벨당 대기 미사일 칸 +"); break;
                case UpgradeId.MaxHp: EffectField(health, "MaxPerUpgradeLevel", "효과: 레벨당 하트 +"); break;
                case UpgradeId.RefillCount: EffectField(spawn, "refillPerLevel", "효과: 레벨당 리필 블록 +"); break;
            }
        }

        private void EffectField(UnityEngine.Object asset, string property, string label)
        {
            if (asset == null) { EditorGUILayout.HelpBox(label + " — 에셋을 찾지 못했습니다.", MessageType.Warning); return; }
            SerializedObject so = Serialized(asset);
            so.Update();
            SerializedProperty p = so.FindProperty(property);
            if (p == null) { EditorGUILayout.HelpBox($"{asset.name}에 {property} 필드가 없습니다.", MessageType.Error); return; }
            EditorGUILayout.PropertyField(p, new GUIContent($"{label}  [{asset.name}]", p.tooltip));
            so.ApplyModifiedProperties();
        }

        // ───────── 미리보기(런타임 Logic 호출) ─────────

        private static IEnumerable<string[]> WavePreview(WaveData wave)
        {
            WaveRules rules = wave.CreateRules();
            var normals = EnemyDatas(wave).Where(d => !d.IsBoss).ToList();
            yield return new[] { "웨이브", "일반 수", "일반 HP", "보스 HP", "속도 배율", "일반 도달(초)", "보스 도달(초)" };
            var events = new List<WaveEvent>();
            for (int w = 1; w <= PreviewWaves; w++)
            {
                // 보스 HP는 게임과 같은 일정표(WaveSchedule.Start)가 낸 스폰 값을 그대로 읽는다.
                WaveSchedule schedule = wave.CreateSchedule(new System.Random(0));
                events.Clear(); schedule.Start(events, w);
                int bossHp = events.Where(e => e.Kind == WaveEventKind.Spawn && e.IsBoss).Select(e => e.Hp).FirstOrDefault();
                float scale = rules.SpeedScaleAt(w);
                string normalHp = string.Join("/", normals.Select(n => rules.HpAt(n.Hp, w)));
                string normalSec = string.Join("/", normals.Select(n => Seconds(n.SpeedRatioPerSec * scale)));
                string bossSec = rules.IsBossWave(w) && wave.Boss != null ? Seconds(wave.Boss.SpeedRatioPerSec * scale) : "";
                yield return new[] { w.ToString(), rules.NormalCountAt(w) + (rules.IsBossWave(w) ? " + 보스" : ""), normalHp, bossHp > 0 ? bossHp.ToString() : "", scale.ToString("0.00"), normalSec, bossSec };
            }
        }

        private static IEnumerable<string[]> BlockPreview(CombatConfig combat)
        {
            DamageCalculator calc = combat.CreateCalculator();
            yield return new[] { "블록 레벨", "위력(강화 0)", "위력(기본 데미지 5단계)" };
            for (int level = 1; level <= PreviewBlockLevels; level++)
                yield return new[] { level.ToString(), combat.PowerAt(calc, level, 0).ToString(), combat.PowerAt(calc, level, 5).ToString() };
        }

        private static IEnumerable<string[]> ShopPreview(MetaConfig meta, UpgradeId id, CombatConfig combat, PlayerHealthData health, SpawnRulesAsset spawn, BoardRulesAsset board)
        {
            MetaRules rules = meta.ToRules();
            if (!rules.TryGetRule(id, out UpgradeRule rule)) yield break;
            yield return new[] { "레벨", "가격", "누적 가격", "효과" };
            long total = 0;
            int max = Math.Min(PreviewShopLevels, rule.MaxLevel);
            for (int level = 1; level <= max; level++)
            {
                int cost = rule.CostFor(level - 1);
                total = Math.Min(total + cost, int.MaxValue);
                yield return new[] { level.ToString(), cost.ToString("N0"), total.ToString("N0"), Effect(id, level, combat, health, spawn, board) };
            }
        }

        private static string Effect(UpgradeId id, int level, CombatConfig combat, PlayerHealthData health, SpawnRulesAsset spawn, BoardRulesAsset board)
        {
            switch (id)
            {
                case UpgradeId.BaseDamage: return combat != null ? $"기본 데미지 {combat.BaseDamageAt(level)}, 위력 +{(long)level * combat.DamageBonusPercentPerUpgradeLevel}%" : "";
                case UpgradeId.CritChance: return combat != null ? $"치명타 {CritRule.ChanceAt(level, combat.CritChancePerLevel):P0}" : "";
                case UpgradeId.WaitingSlots: return combat != null ? $"대기 칸 {WaitingSlots.CapacityAt(combat.MaxWaiting, level, combat.WaitingSlotsPerLevel)}" : "";
                case UpgradeId.MaxHp: return health != null ? $"하트 {health.MaxAt(level)}" : "";
                case UpgradeId.RefillCount:
                    if (spawn == null || board == null) return "";
                    return $"리필 {CraftUpgradeRules.RefillOnBoard(spawn.ToRules().EmptyRefillCount, level, board.ToRules(), spawn.RefillPerLevel)}";
                default: return "";
            }
        }

        private static string Seconds(float ratioPerSec) => ratioPerSec > 0f ? (1f / ratioPerSec).ToString("0.0") : "∞";

        // ───────── 공통 ─────────

        private void Preview(string title, Func<IEnumerable<string[]>> rows)
        {
            EditorGUILayout.Space(6);
            EditorGUILayout.LabelField(title, EditorStyles.boldLabel);
            PreviewInline(rows);
        }

        // 값이 잘못되면(검증 예외) 표 대신 이유를 보여 준다. 게임에서도 같은 예외가 난다.
        private static void PreviewInline(Func<IEnumerable<string[]>> rows)
        {
            List<string[]> table;
            try { table = rows().ToList(); }
            catch (Exception e) when (e is ArgumentException || e is InvalidOperationException)
            {
                EditorGUILayout.HelpBox("미리보기를 계산할 수 없습니다: " + e.Message, MessageType.Error);
                return;
            }
            if (table.Count == 0) return;
            int columns = table[0].Length;
            foreach (string[] row in table)
            {
                EditorGUILayout.BeginHorizontal();
                for (int c = 0; c < columns; c++)
                    EditorGUILayout.LabelField(c < row.Length ? row[c] : "", row == table[0] ? EditorStyles.miniBoldLabel : EditorStyles.miniLabel, GUILayout.MinWidth(40));
                EditorGUILayout.EndHorizontal();
            }
        }

        private void EditAsset(UnityEngine.Object asset, string title)
        {
            EditorGUILayout.Space(4);
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            AssetHeader(asset, title);
            SerializedObject so = Serialized(asset);
            so.Update();
            SerializedProperty p = so.GetIterator();
            bool enter = true;
            while (p.NextVisible(enter))
            {
                enter = false;
                if (p.name == "m_Script") continue;
                EditorGUILayout.PropertyField(p, true);
            }
            if (so.ApplyModifiedProperties()) Repaint();
            EditorGUILayout.EndVertical();
        }

        private void EditFields(UnityEngine.Object asset, string title, params string[] properties)
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            AssetHeader(asset, title);
            SerializedObject so = Serialized(asset);
            so.Update();
            foreach (string name in properties)
            {
                SerializedProperty p = so.FindProperty(name);
                if (p != null) EditorGUILayout.PropertyField(p, true);
                else EditorGUILayout.HelpBox($"{asset.name}에 {name} 필드가 없습니다.", MessageType.Error);
            }
            if (so.ApplyModifiedProperties()) Repaint();
            EditorGUILayout.EndVertical();
        }

        private static void AssetHeader(UnityEngine.Object asset, string title)
        {
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField(title, EditorStyles.boldLabel);
            if (GUILayout.Button("위치", GUILayout.Width(44))) EditorGUIUtility.PingObject(asset);
            if (GUILayout.Button("열기", GUILayout.Width(44))) Selection.activeObject = asset;
            GUI.enabled = EditorUtility.IsDirty(asset);
            if (GUILayout.Button("저장", GUILayout.Width(44))) AssetDatabase.SaveAssetIfDirty(asset);
            GUI.enabled = true;
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.LabelField(AssetDatabase.GetAssetPath(asset), EditorStyles.miniLabel);
        }

        private static void SaveButtons(params UnityEngine.Object[] assets)
        {
            var dirty = assets.Where(a => a != null && EditorUtility.IsDirty(a)).ToArray();
            GUI.enabled = dirty.Length > 0;
            if (GUILayout.Button($"이 탭의 에셋 저장({dirty.Length})"))
                foreach (var a in dirty) AssetDatabase.SaveAssetIfDirty(a);
            GUI.enabled = true;
        }

        private SerializedObject Serialized(UnityEngine.Object asset)
        {
            if (!serialized.TryGetValue(asset, out SerializedObject so) || so.targetObject == null)
                serialized[asset] = so = new SerializedObject(asset);
            return so;
        }

        // 타입으로 에셋을 찾는다. 여러 개면 선택 목록, 기본은 MainScene·프리팹이 참조하는 것(검증용 Verification 이름은 기본에서 제외).
        private T Pick<T>(string label, bool showPopup = true) where T : ScriptableObject
        {
            string[] paths = AssetDatabase.FindAssets("t:" + typeof(T).Name, new[] { "Assets" }).Select(AssetDatabase.GUIDToAssetPath).ToArray();
            if (paths.Length == 0) { if (showPopup) EditorGUILayout.HelpBox(label + " 에셋이 없습니다.", MessageType.Warning); return null; }
            if (!picked.TryGetValue(typeof(T), out int index) || index >= paths.Length) index = DefaultIndex(paths);
            if (showPopup && paths.Length > 1)
                index = EditorGUILayout.Popup(label, index, paths.Select(p => p.Replace('/', '∕')).ToArray());
            picked[typeof(T)] = index;
            return AssetDatabase.LoadAssetAtPath<T>(paths[index]);
        }

        private int DefaultIndex(string[] paths)
        {
            referenceText ??= ReadReferences();
            for (int i = 0; i < paths.Length; i++)
                if (referenceText.Contains(AssetDatabase.AssetPathToGUID(paths[i])) && !paths[i].Contains("Verification")) return i;
            for (int i = 0; i < paths.Length; i++)
                if (!paths[i].Contains("Verification")) return i;
            return 0;
        }

        private static string ReadReferences()
        {
            var files = new List<string> { "Assets/Scenes/MainScene.unity" };
            files.AddRange(AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Game/Prefabs" }).Select(AssetDatabase.GUIDToAssetPath));
            return string.Concat(files.Where(File.Exists).Select(File.ReadAllText));
        }

        private static IEnumerable<EnemyData> EnemyDatas(WaveData wave)
        {
            if (wave.Normals != null) foreach (var n in wave.Normals) if (n != null) yield return n;
            if (wave.Boss != null) yield return wave.Boss;
        }
    }
}

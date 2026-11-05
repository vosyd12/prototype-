#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Xml.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace MallowSpellpack.Editor
{
    [InitializeOnLoad]
    public sealed class GameDataImporter : IPreprocessBuildWithReport
    {
        [Serializable]
        private sealed class SourceSettings
        {
            public string Format = "xlsx";
            public string File = "GameData.xlsx";
        }

        private const string SourceDirectory = "GameData";
        private const string SettingsFile = "GameData/source.json";
        private const string OutputDirectory = "Assets/Resources/GameData";
        private const string OutputFile = OutputDirectory + "/Tables.json";
        private const string CatalogFile = OutputDirectory + "/GameDataCatalog.asset";
        private static string Root => Path.GetDirectoryName(Application.dataPath);
        private static string lastStamp;
        private static double nextWatch;
        private static bool importing;
        private static string lastError;
        public int callbackOrder => 0;

        static GameDataImporter()
        {
            EditorApplication.delayCall += () => TryImport(false);
            EditorApplication.update += Watch;
            EditorApplication.playModeStateChanged += state =>
            {
                if (state == PlayModeStateChange.ExitingEditMode && !TryImport(true))
                {
                    EditorApplication.isPlaying = false;
                }
            };
        }

        [MenuItem("Mallow/데이터/수치 가져오기")]
        public static void ImportFromMenu()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning("Play Mode를 종료한 뒤 수치를 가져오세요.");
                return;
            }

            TryImport(true);
        }

        public void OnPreprocessBuild(BuildReport report)
        {
            if (!TryImport(true))
            {
                throw new BuildFailedException("GameData 가져오기에 실패해 빌드를 중단했습니다. Console의 시트·행·열 오류를 확인하세요.");
            }
        }

        private static void Watch()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling
                || EditorApplication.timeSinceStartup < nextWatch)
            {
                return;
            }

            nextWatch = EditorApplication.timeSinceStartup + 1;
            TryImport(false);
        }

        private static bool TryImport(bool force)
        {
            if (importing)
            {
                return false;
            }

            try
            {
                string settingsPath = Path.Combine(Root, SettingsFile);
                if (!File.Exists(settingsPath))
                {
                    throw new InvalidDataException(SettingsFile + "이 없습니다.");
                }

                SourceSettings settings = JsonUtility.FromJson<SourceSettings>(File.ReadAllText(settingsPath));
                if (settings == null || (settings.Format != "xlsx" && settings.Format != "json")
                    || string.IsNullOrWhiteSpace(settings.File) || settings.File != Path.GetFileName(settings.File))
                {
                    throw new InvalidDataException("source.json의 Format은 xlsx/json, File은 GameData 폴더 안 파일명이어야 합니다.");
                }

                string source = Path.Combine(Root, SourceDirectory, settings.File);
                if (!File.Exists(source))
                {
                    throw new InvalidDataException(source + "이 없습니다.");
                }

                string stamp = File.GetLastWriteTimeUtc(settingsPath).Ticks + ":" + File.GetLastWriteTimeUtc(source).Ticks
                    + ":" + new FileInfo(source).Length;
                if (!force && stamp == lastStamp)
                {
                    return true;
                }

                lastStamp = stamp;
                importing = true;
                byte[] bytes = File.ReadAllBytes(source);
                GameTablesDto tables = settings.Format == "xlsx"
                    ? ReadWorkbook(bytes) : JsonUtility.FromJson<GameTablesDto>(Encoding.UTF8.GetString(bytes).TrimStart('\uFEFF'));
                GameData.Validate(tables);
                GameDataCatalog.VisualBinding[] bindings = ReadBindings(tables);
                using (SHA256 sha = SHA256.Create())
                {
                    tables.SourceHash = BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
                }

                string json = JsonUtility.ToJson(tables, true);
                string outputPath = Path.Combine(Root, OutputFile);
                Directory.CreateDirectory(Path.Combine(Root, OutputDirectory));
                if (!File.Exists(outputPath) || File.ReadAllText(outputPath) != json)
                {
                    WriteAtomically(outputPath, json);
                    AssetDatabase.ImportAsset(OutputFile, ImportAssetOptions.ForceUpdate);
                }

                EnsureCatalog(bindings);
                lastError = null;
                return true;
            }

            catch (Exception exception)
            {
                if (force || lastError != exception.Message)
                {
                    Debug.LogError("[GameData] " + exception.Message);
                }

                lastError = exception.Message;

                return false;
            }

            finally
            {
                importing = false;
            }
        }

        private static void WriteAtomically(string path, string text)
        {
            string temporary = path + ".tmp";
            File.WriteAllText(temporary, text, new UTF8Encoding(false));
            if (File.Exists(path))
            {
                File.Replace(temporary, path, null);
            }
            else
            {
                File.Move(temporary, path);
            }
        }

        private static GameDataCatalog.VisualBinding[] ReadBindings(GameTablesDto tables)
        {
            var bindings = new List<GameDataCatalog.VisualBinding>();
            foreach (string id in tables.Equipment.Select(item => item.Id)
                .Concat(tables.Equipment.Where(item => item.Kind == EquipmentKind.Pet)
                    .SelectMany(item => new[] { item.Id + "_waiting", item.Id + "_open_mouth" }))
                .Concat(new[] { "bag" }).Distinct())
            {
                Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/PrototypeItems/" + id + ".png");
                if (texture == null)
                {
                    throw new InvalidDataException("게임 표시용 아이콘이 없습니다: " + id);
                }

                bindings.Add(new GameDataCatalog.VisualBinding { Id = id, Texture = texture });
            }

            return bindings.ToArray();
        }

        private static void EnsureCatalog(GameDataCatalog.VisualBinding[] bindings)
        {
            GameDataCatalog catalog = AssetDatabase.LoadAssetAtPath<GameDataCatalog>(CatalogFile);
            bool created = catalog == null;
            if (created)
            {
                catalog = ScriptableObject.CreateInstance<GameDataCatalog>();
            }

            catalog.Configure(AssetDatabase.LoadAssetAtPath<TextAsset>(OutputFile), bindings);
            if (created)
            {
                AssetDatabase.CreateAsset(catalog, CatalogFile);
            }

            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssetIfDirty(catalog);
        }

        private static GameTablesDto ReadWorkbook(byte[] bytes)
        {
            using (var stream = new MemoryStream(bytes))
            using (var archive = new ZipArchive(stream, ZipArchiveMode.Read))
            {
                XNamespace main = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
                XNamespace relationships = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
                XNamespace package = "http://schemas.openxmlformats.org/package/2006/relationships";
                var strings = new List<string>();
                if (archive.GetEntry("xl/sharedStrings.xml") != null)
                {
                    strings.AddRange(Xml(archive, "xl/sharedStrings.xml").Descendants(main + "si")
                        .Select(element => string.Concat(element.Descendants(main + "t").Select(text => text.Value))));
                }

                var targets = Xml(archive, "xl/_rels/workbook.xml.rels").Descendants(package + "Relationship")
                    .ToDictionary(element => (string)element.Attribute("Id"), element => (string)element.Attribute("Target"));
                var sheets = new Dictionary<string, List<Dictionary<string, string>>>(StringComparer.Ordinal);
                var inputSheets = new HashSet<string>
                {
                    "Settings", "Equipment", "Skills", "SkillLevels", "PermanentUpgrades",
                    "Enemies", "EnemyAttacks", "EnemySpawns", "CandidateStats"
                };
                foreach (XElement sheet in Xml(archive, "xl/workbook.xml").Descendants(main + "sheet"))
                {
                    string name = (string)sheet.Attribute("name");
                    if (!inputSheets.Contains(name))
                    {
                        continue;
                    }

                    string target = targets[(string)sheet.Attribute(relationships + "id")];
                    string path = new Uri(new Uri("https://workbook.invalid/xl/"), target).AbsolutePath.TrimStart('/');
                    sheets.Add(name, ReadSheet(Xml(archive, path), name, strings, main));
                }

                var tables = new GameTablesDto();
                object player = tables.Player;
                var sections = new Dictionary<string, object>
                {
                    { "Game", tables }, { "Player", player }, { "Enemy", tables.Enemy },
                    { "Stage", tables.Stage }, { "LevelUp", tables.LevelUp }
                };
                var settings = Required(sheets, "Settings");
                var seen = new HashSet<string>();
                foreach (Dictionary<string, string> row in settings)
                {
                    string section = Cell(row, "Section", "Settings");
                    string fieldName = Cell(row, "Field", "Settings");
                    if (!sections.TryGetValue(section, out object value) || !seen.Add(section + "." + fieldName))
                    {
                        throw Error("Settings", row, fieldName, "섹션 오류 또는 중복 설정입니다.");
                    }

                    if (section == "Game" && fieldName != "SchemaVersion" && fieldName != "ContentVersion"
                        && fieldName != "DrawPrice" && fieldName != "HealOnHealthUpgrade" && fieldName != "RestoreBossBattle")
                    {
                        throw Error("Settings", row, fieldName, "Game의 허용된 설정 열이 아닙니다.");
                    }

                    Set(value, fieldName, Cell(row, "Value", "Settings"), "Settings", row);
                }

                foreach (string required in new[]
                {
                    "Game.SchemaVersion", "Game.ContentVersion", "Game.DrawPrice", "Game.HealOnHealthUpgrade", "Game.RestoreBossBattle",
                    "Player.Attack", "Player.MaxHealth", "Player.Defense", "Enemy.Health", "Enemy.Speed", "Enemy.SpawnInterval",
                    "Player.PhysicalMinimum", "Player.PhysicalMaximum", "Player.MagicalMinimum", "Player.MagicalMaximum",
                    "Player.PhysicalDefense", "Player.MagicalDefense", "Player.AttackSpeedPercent", "Player.MoveSpeedPercent",
                    "Player.CriticalChance", "Player.CriticalDamage", "Player.FlatDamageReduction", "Player.PetCapacity",
                    "Stage.FirstBossKills", "Stage.KillsPerStage", "Stage.BossIntroDuration", "Stage.EnemyAttack", "Stage.EnemyGold",
                    "Stage.HealthGrowth", "Stage.AttackGrowth", "Stage.RewardGrowth", "Stage.BossHealthMultiplier",
                    "Stage.BossAttackMultiplier", "Stage.BossRewardMultiplier", "LevelUp.FirstExperienceCost",
                    "LevelUp.ExperienceIncrement", "LevelUp.ExperienceCorrection", "LevelUp.FallbackGold",
                    "LevelUp.SelectionTimingConfigured", "LevelUp.CardEntranceDuration", "LevelUp.CardToolsConfigured",
                    "LevelUp.DeletesPerChoice", "LevelUp.ExclusionsPerChoice", "LevelUp.RedistributionConfigured"
                })
                {
                    if (!seen.Contains(required))
                    {
                        throw new InvalidDataException("Settings 시트의 필수 설정이 없습니다: " + required);
                    }
                }

                tables.Player = (CharacterStatsDto)player;
                tables.Equipment = Objects<EquipmentDataDto>(sheets, "Equipment");
                tables.Skills = Objects<SkillDataDto>(sheets, "Skills");
                tables.Upgrades = Objects<UpgradeDefinitionDto>(sheets, "PermanentUpgrades");
                tables.CandidateStats = Objects<CandidateStatDefinitionDto>(sheets, "CandidateStats");
                tables.Enemies = Objects<EnemyDefinitionDto>(sheets, "Enemies");
                tables.EnemyAttacks = Objects<EnemyAttackDto>(sheets, "EnemyAttacks");
                tables.EnemySpawns = Objects<EnemySpawnDto>(sheets, "EnemySpawns");
                var levels = Required(sheets, "SkillLevels");
                if (levels.Count != LevelUpRules.MaxRank)
                {
                    throw new InvalidDataException("SkillLevels 시트에는 1~5단계가 필요합니다.");
                }

                tables.LevelUp.RankPower = new float[LevelUpRules.MaxRank];
                foreach (Dictionary<string, string> row in levels)
                {
                    if (!int.TryParse(Cell(row, "Rank", "SkillLevels"), out int rank) || rank < 1 || rank > LevelUpRules.MaxRank
                        || tables.LevelUp.RankPower[rank - 1] != 0)
                    {
                        throw Error("SkillLevels", row, "Rank", "중복 또는 잘못된 단계입니다.");
                    }

                    tables.LevelUp.RankPower[rank - 1] = (float)Parse(typeof(float), Cell(row, "Multiplier", "SkillLevels"));
                }

                return tables;
            }
        }

        private static T[] Objects<T>(Dictionary<string, List<Dictionary<string, string>>> sheets, string name) where T : new()
        {
            var result = new List<T>();
            foreach (Dictionary<string, string> row in Required(sheets, name))
            {
                var value = new T();
                foreach (FieldInfo field in typeof(T).GetFields(BindingFlags.Public | BindingFlags.Instance))
                {
                    Set(value, field.Name, Cell(row, field.Name, name), name, row);
                }

                result.Add(value);
            }

            return result.ToArray();
        }

        private static void Set(object target, string name, string text, string sheet, Dictionary<string, string> row)
        {
            try
            {
                FieldInfo field = target.GetType().GetField(name, BindingFlags.Public | BindingFlags.Instance);
                if (field == null || field.IsStatic || field.IsLiteral)
                {
                    throw new InvalidDataException("알 수 없는 필드입니다.");
                }

                field.SetValue(target, Parse(field.FieldType, text));
            }
            catch (Exception exception)
            {
                throw Error(sheet, row, name, exception.Message);
            }
        }

        private static object Parse(Type type, string text)
        {
            if (type.IsEnum)
            {
                return Enum.Parse(type, text, false);
            }

            return Convert.ChangeType(text, type, CultureInfo.InvariantCulture);
        }

        private static string Cell(Dictionary<string, string> row, string column, string sheet)
        {
            if (!row.TryGetValue(column, out string value) || string.IsNullOrWhiteSpace(value))
            {
                throw Error(sheet, row, column, "필수 셀이 비었습니다.");
            }

            return value;
        }

        private static InvalidDataException Error(string sheet, Dictionary<string, string> row, string column, string message)
        {
            return new InvalidDataException(sheet + "!" + column + " (행 " + row["__row"] + "): " + message);
        }

        private static List<Dictionary<string, string>> Required(Dictionary<string, List<Dictionary<string, string>>> sheets, string name)
        {
            if (!sheets.TryGetValue(name, out List<Dictionary<string, string>> rows) || rows.Count == 0)
            {
                throw new InvalidDataException(name + " 시트가 없거나 비었습니다.");
            }

            return rows;
        }

        private static XDocument Xml(ZipArchive archive, string path)
        {
            ZipArchiveEntry entry = archive.GetEntry(path);
            if (entry == null)
            {
                throw new InvalidDataException("xlsx 내부 파일이 없습니다: " + path);
            }

            using (Stream stream = entry.Open())
            {
                return XDocument.Load(stream);
            }
        }

        private static List<Dictionary<string, string>> ReadSheet(XDocument xml, string sheet, List<string> strings, XNamespace main)
        {
            var result = new List<Dictionary<string, string>>();
            var headers = new Dictionary<string, string>();
            foreach (XElement row in xml.Descendants(main + "row"))
            {
                var values = new Dictionary<string, string>();
                foreach (XElement cell in row.Elements(main + "c"))
                {
                    string reference = (string)cell.Attribute("r");
                    string column = new string(reference.TakeWhile(char.IsLetter).ToArray());
                    if (cell.Element(main + "f") != null)
                    {
                        throw new InvalidDataException(sheet + "!" + reference + ": 입력 시트에는 계산식 대신 계산된 수치를 입력하세요.");
                    }

                    string value = cell.Element(main + "v")?.Value ?? string.Concat(cell.Descendants(main + "t").Select(text => text.Value));
                    string type = (string)cell.Attribute("t");
                    if (type == "s")
                    {
                        value = strings[int.Parse(value, CultureInfo.InvariantCulture)];
                    }
                    else if (type == "b")
                    {
                        value = value == "1" ? "true" : "false";
                    }

                    if (!string.IsNullOrWhiteSpace(value))
                    {
                        values[column] = value.Trim();
                    }
                }

                if (values.Count == 0)
                {
                    continue;
                }

                if (headers.Count == 0)
                {
                    foreach (var header in values)
                    {
                        if (headers.ContainsValue(header.Value))
                        {
                            throw new InvalidDataException(sheet + ": 중복 열 이름 " + header.Value);
                        }

                        headers.Add(header.Key, header.Value);
                    }

                    continue;
                }

                var record = new Dictionary<string, string> { { "__row", (string)row.Attribute("r") } };
                foreach (var header in headers)
                {
                    record[header.Value] = values.TryGetValue(header.Key, out string value) ? value : "";
                }

                result.Add(record);
            }

            return result;
        }
    }
}
#endif

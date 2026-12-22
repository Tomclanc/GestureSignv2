using System.IO.Compression;
using System.Reflection;
using System.Text.Json.Nodes;
using GestureSign.WinUI;

var root = Path.Combine(Path.GetTempPath(), "GestureSign-archive-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(root);
var factory = typeof(LegacyDataStore).GetConstructor(BindingFlags.Instance | BindingFlags.NonPublic, null,
    [typeof(JsonArray), typeof(JsonArray), typeof(string)], null)!;
var store = (LegacyDataStore)factory.Invoke([new JsonArray(), new JsonArray(), root]);
void Set(string name, string value) => typeof(LegacyDataStore).GetProperty(name)!.SetValue(store, value);
Set("RoamingPath", Path.Combine(root, "config"));
Set("LocalPath", root);
Directory.CreateDirectory(store.RoamingPath);
var actions = Path.Combine(store.RoamingPath, "Actions.gsa");
var gestures = Path.Combine(store.RoamingPath, "Gestures.gest");
var config = Path.Combine(store.RoamingPath, "GestureSign.config");
var expected = new Dictionary<string,string> {
    [actions] = "[{\"Name\":\"快捷键\",\"Actions\":[{\"Name\":\"Copy\",\"GestureName\":\"Right\"}]}]",
    [gestures] = "[{\"Name\":\"Right\",\"PointPatterns\":[{\"Points\":[[{\"X\":10,\"Y\":20},{\"X\":30,\"Y\":20}]]}]}]",
    [config] = "<configuration><appSettings><add key=\"CultureName\" value=\"en-US\" /></appSettings></configuration>"
};
foreach (var pair in expected) File.WriteAllText(pair.Key, pair.Value);
Set("ActionsPath", actions); Set("GesturesPath", gestures); Set("ConfigPath", config);
var exportStore = (LegacyDataStore)factory.Invoke([
    JsonNode.Parse(expected[actions])!.AsArray(), JsonNode.Parse(expected[gestures])!.AsArray(), root]);
var exportFolder = Path.Combine(root, "导出配置");
Directory.CreateDirectory(exportFolder);
foreach (var (name, source, export) in new (string, string, Func<string, string>)[] {
    ("动作配置.gsa", expected[actions], exportStore.ExportActions),
    ("手势配置.gest", expected[gestures], exportStore.ExportGestures) })
{
    var destination = Path.Combine(exportFolder, name);
    File.WriteAllText(destination, "old export");
    if (export(destination) != destination ||
        !JsonNode.DeepEquals(JsonNode.Parse(File.ReadAllText(destination)), JsonNode.Parse(source)))
        throw new Exception("Export changed configuration data: " + name);
}
Console.WriteLine("PASS: action/gesture exports preserve real configuration data at Unicode paths and replace old exports.");
var backup = store.CreateBackup();
foreach (var path in expected.Keys) File.WriteAllText(path, "changed");
store.RestoreArchive(backup);
foreach (var pair in expected) if (File.ReadAllText(pair.Key) != pair.Value) throw new Exception("Roundtrip changed " + pair.Key);
Console.WriteLine("PASS: real V2 backup/restore roundtrip preserves actions, gesture paths and English configuration.");
if (args.Length != 0) {
    // The published user sample has 59 rules and 30 gesture definitions.
    store.RestoreArchive(args[0]);
    var apps = JsonNode.Parse(File.ReadAllText(actions))!.AsArray();
    var count = apps.Sum(app => (app?["Actions"] as JsonArray)?.Count ?? 0);
    var gestureCount = JsonNode.Parse(File.ReadAllText(gestures))!.AsArray().Count;
    if (count != 59 || gestureCount != 30) throw new Exception($"Sample changed: {count} rules, {gestureCount} gestures.");
    if (File.ReadAllText(config) != expected[config]) throw new Exception("Sample import unexpectedly replaced global options.");
    Console.WriteLine("PASS: RestoreArchive imports all 59 sample rules and 30 gesture definitions, retaining global options.");
}
string MakeArchive(string filename, params (string Name, string Text)[] entries)
{
    var path = Path.Combine(root, filename);
    using var zip = ZipFile.Open(path, ZipArchiveMode.Create);
    foreach (var entry in entries) { using var writer = new StreamWriter(zip.CreateEntry(entry.Name).Open()); writer.Write(entry.Text); }
    return path;
}
void RejectWithoutChanges(string archive)
{
    var before = File.ReadAllBytes(actions);
    try { store.RestoreArchive(archive); throw new Exception("Invalid archive accepted"); }
    catch (InvalidDataException) { }
    catch (System.Text.Json.JsonException) { }
    if (!before.SequenceEqual(File.ReadAllBytes(actions))) throw new Exception("Validation modified live config");
}
RejectWithoutChanges(MakeArchive("invalid.ges", ("Actions.gsa", "not JSON")));
RejectWithoutChanges(MakeArchive("duplicate.ges", ("Actions.gsa", "[]"), ("nested/Actions.gsa", "[]")));
RejectWithoutChanges(MakeArchive("empty.ges", ("other.txt", "x")));
var beforeRollback = File.ReadAllBytes(actions);
var originalGestures = File.ReadAllBytes(gestures);
File.Delete(gestures); Directory.CreateDirectory(gestures);
try
{
    try { store.RestoreArchive(MakeArchive("rollback.ges", ("Actions.gsa", "[]"), ("Gestures.gest", "[]"))); throw new Exception("Expected write failure"); }
    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    if (!beforeRollback.SequenceEqual(File.ReadAllBytes(actions))) throw new Exception("Rollback failed");
}
finally { Directory.Delete(gestures); File.WriteAllBytes(gestures, originalGestures); }
var legacy = MakeArchive("legacy.ges", ("Actions.act", "[{\"$type\":\"GestureSign.Applications.GlobalApplication, GestureSign\",\"Actions\":[{\"Name\":\"Back\",\"GestureName\":\"Left\",\"PluginClass\":\"HotKey\",\"ActionSettings\":\"{}\"}]}]"));
var preview = store.PreviewArchive(legacy);
if (preview.Actions != 1) throw new Exception("Legacy preview lost action");
store.RestoreArchive(legacy);
if (JsonNode.Parse(File.ReadAllText(actions))![0]!["Actions"]![0]!["Commands"]![0]!["CommandSettings"]!.GetValue<string>() != "{}") throw new Exception("Legacy conversion lost command");
if (!File.Exists(store.LastImportBackupPath)) throw new Exception("Missing backup");
Console.WriteLine("PASS: invalid, duplicate and empty archives rejected; write failure rolled back; legacy commands converted with preview and backup.");

var desktop = Path.Combine(root, "desktop");
var packaged = Path.Combine(root, "packaged");
var shared = Path.Combine(root, "shared");
var other = Path.Combine(root, "missing");
foreach (var folder in new[] { desktop, packaged })
{
    Directory.CreateDirectory(folder);
    File.WriteAllText(Path.Combine(folder, "Actions.gsa"), folder);
    File.WriteAllText(Path.Combine(folder, "Gestures.gest"), folder);
    File.WriteAllText(Path.Combine(folder, "GestureSign.config"), expected[config]);
}
var oldConfig = Path.Combine(packaged, "GestureSign.config");
File.SetLastWriteTimeUtc(Path.Combine(desktop, "Actions.gsa"), DateTime.UtcNow.AddHours(1));
File.SetLastWriteTimeUtc(oldConfig, DateTime.UtcNow.AddHours(2));
File.SetAttributes(oldConfig, FileAttributes.ReadOnly);
File.WriteAllText(Path.Combine(packaged, "TestAction.json"), "ignored");
void Migrate() => GestureSign.Shared.UserConfiguration.Migrate(shared, packaged, desktop, other, other);
using (File.Open(oldConfig, FileMode.Open, FileAccess.Read, FileShare.None))
{
    try { Migrate(); throw new Exception("Expected migration to defer on a locked file"); }
    catch (IOException) { }
}
if (Directory.Exists(shared)) throw new Exception("Partial migration after failed read.");
Parallel.Invoke(Migrate, Migrate);
var settings = Path.Combine(shared, "GestureSign.config");
if (File.ReadAllText(Path.Combine(shared, "Actions.gsa")) != desktop ||
    File.ReadAllText(Path.Combine(shared, "Gestures.gest")) != desktop ||
    File.Exists(Path.Combine(shared, "TestAction.json")) || new FileInfo(settings).IsReadOnly)
    throw new Exception("Migration mixed pairs, copied transient data or preserved read-only attributes.");
Set("RoamingPath", shared);
File.SetAttributes(settings, FileAttributes.ReadOnly);
store.UpdateOption("Opacity", "0.5");
Parallel.For(0, 8, i => store.UpdateOption("Test" + i, "1"));
Migrate();
var doc = System.Xml.Linq.XDocument.Load(settings);
if (doc.Descendants("add").Count() != 10 || File.ReadAllText(oldConfig) != expected[config] ||
    !new FileInfo(oldConfig).IsReadOnly) throw new Exception("Concurrent updates lost data or changed the original.");
var saved = File.ReadAllBytes(settings);
doc.Root!.SetAttributeValue("changed", "true");
LegacyDataStore.SaveConfigDocument(settings, doc, (_, _) => throw new IOException("Replace failed", unchecked((int)0x80070497)));
if (!File.ReadAllBytes(settings + ".bak").SequenceEqual(saved) ||
    System.Xml.Linq.XDocument.Load(settings).Root!.Attribute("changed")?.Value != "true")
    throw new Exception("Backup or replacement failed.");
var stable = File.ReadAllBytes(settings);
try
{
    LegacyDataStore.SaveConfigDocument(settings, doc, (_, _) => throw new IOException("Other failure"));
    throw new Exception("Unexpected replacement success");
}
catch (IOException ex) when (ex.Message.Contains(settings)) { }
if (!stable.SequenceEqual(File.ReadAllBytes(settings)) || Directory.GetFiles(shared, "*.tmp").Length != 0)
    throw new Exception("Failed replacement disturbed settings or left temporary files.");
File.SetAttributes(oldConfig, FileAttributes.Normal);
Console.WriteLine("PASS: shared migration, read-only config, concurrent writes, 0x80070497 recovery and failure isolation.");

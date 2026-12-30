using System.Diagnostics;
using System.IO.Pipes;
using System.Text.Json;
using GestureSign.Foundation.Intent;
using GestureSign.IntentDlc;
using GestureSign.IntentLearning;

if (args.Contains("--local-index-check"))
{
    // Read-only check. No host, training files, or real user settings are modified.
    var index = new SampleIndex();
    var clock = Stopwatch.StartNew();
    var before = GC.GetAllocatedBytesForCurrentThread();
    var cold = index.Read(IntentFiles.SamplesPath);
    var coldBytes = GC.GetAllocatedBytesForCurrentThread() - before;
    var coldMs = clock.ElapsedMilliseconds;
    int reads = index.Reads;
    clock.Restart();
    before = GC.GetAllocatedBytesForCurrentThread();
    var warm = index.Read(IntentFiles.SamplesPath);
    var warmBytes = GC.GetAllocatedBytesForCurrentThread() - before;
    var warmMs = clock.ElapsedMilliseconds;
    Console.WriteLine($"Cold {reads} reads, {coldMs} ms, {coldBytes} allocated bytes. Warm {index.Reads - reads} reads, {warmMs} ms, {warmBytes} allocated bytes.");
    if (index.Reads != reads || cold.Summaries.Length != warm.Summaries.Length ||
        warm.Summaries.Any(s => s.Frames.Length != 0)) throw new Exception("Unexpected reread or retained trace.");
    if (BackgroundLearningPolicy.HasEnoughLabels(warm.Summaries))
    {
        var raw = warm.Summaries.Where(s => s.Label != IntentLabel.Unknown)
            .Select(s => IntentFiles.Read<IntentSample>(IntentFiles.SamplePath(s.Id))!);
        var original = IntentModel.Train(raw);
        var indexed = IntentModel.TrainFeatures(warm.Rows);
        if (!original.Weights.SequenceEqual(indexed.Weights) || original.Bias != indexed.Bias ||
            !original.Mean.SequenceEqual(indexed.Mean) || !original.Scale.SequenceEqual(indexed.Scale) ||
            !original.SupportedContacts.SequenceEqual(indexed.SupportedContacts) ||
            original.FalseActivations != indexed.FalseActivations || original.MissedGestures != indexed.MissedGestures)
            throw new Exception("Model mismatch.");
        Console.WriteLine($"PASS: matching raw and indexed training for {warm.Rows.Length} labeled samples.");
    }
    return;
}

AppDomain.CurrentDomain.UnhandledException += (_, error) => File.WriteAllText("intent-host-failure.log", error.ExceptionObject.ToString());
HardwareInference.DiagnosticTrace = Console.WriteLine;
var root = Path.Combine(Path.GetTempPath(), "GestureSign-HostTest-" + Guid.NewGuid().ToString("N"));
var pipeName = "GestureSign-HostTest-" + Guid.NewGuid().ToString("N");
bool idle = false; var now = DateTimeOffset.UtcNow;
using var host = new IntentHost(root, pipeName, () => idle, () => now);
var running = host.RunAsync(Process.GetCurrentProcess());
int checks = 0;
void Check(bool value, string message) { if (!value) throw new Exception(message); checks++; Console.WriteLine($"PASS host check {checks}"); }
Check(new uint[] { 0x10de, 0x1002, 0x8086, 0x5143, 0x17cb }.All(id => HardwareInference.IsSupportedGpu(id, "")) && !HardwareInference.IsSupportedGpu(0x1414, "") && !HardwareInference.IsSupportedGpu(0, ""), "Anonymous/software GPU accepted or known vendor rejected.");
async Task<IntentHostResponse> Send(IntentHostRequest request)
{
    using var timeout = new CancellationTokenSource(5000);
    using var pipe = new NamedPipeClientStream(".", pipeName + ".control", PipeDirection.InOut, PipeOptions.Asynchronous);
    await pipe.ConnectAsync(timeout.Token);
    using var writer = new StreamWriter(pipe, leaveOpen: true) { AutoFlush = true }; using var reader = new StreamReader(pipe, leaveOpen: true);
    await writer.WriteLineAsync(JsonSerializer.Serialize(request));
    return JsonSerializer.Deserialize<IntentHostResponse>((await reader.ReadLineAsync(timeout.Token))!)!;
}
Check((await Send(new("status"))).Control.Mode == IntentMode.Off, "Host must start disabled.");
Check((await Send(new("mode", IntentMode.ProtectSmartClose))).Error != null, "Untrained model authorized protection.");
for (int i = 0; i < 600 && (await Send(new("status"))).Busy; i++) await Task.Delay(100);
var recorded = await Send(new("mode", IntentMode.RecordScroll));
Check(recorded.Control.StartsUtc > DateTimeOffset.UtcNow && recorded.Control.Recording, "Recording countdown missing.");
await Send(new("mode", IntentMode.Observe));
var lease = (await Send(new("status"))).Control.ExpiresUtc;
await Task.Delay(2200);
Check((await Send(new("status"))).Control.ExpiresUtc > lease, "Host failed to renew lease without a settings window.");
var sample = new IntentSample { Session = "test", Frames = Enumerable.Range(0, 8).Select(i => new IntentFrame(i * 15, [new(1, i * 10, i * 5), new(2, 60 + i * 10, i * 5)])).ToArray() };
IntentFiles.Write(Path.Combine(root, "samples", sample.Id + ".json"), sample);
Check((await Send(new("status"))).Unknown == 1, "Library count missing.");
var initialReads = host.SampleReads;
Check((await Send(new("status"))).Unknown == 1 && host.SampleReads == initialReads, "Repeated status reread traces.");
Check((await Send(new("trace", SampleId: sample.Id))).Sample?.Frames.Length == sample.Frames.Length, "Trace retrieval failed.");
await Send(new("label", SampleId: sample.Id, Label: IntentLabel.Scroll));
Check((await Send(new("status"))).Scrolls == 1 && host.SampleReads == initialReads + 1, "Relabel did not persist.");
Check((await Send(new("trace", SampleId: "../model"))).Error != null, "Unsafe sample ID accepted.");
await Send(new("train"));
for (int i = 0; i < 30 && (await Send(new("status"))).Busy; i++) await Task.Delay(50);
var failure = await Send(new("status"));
Check(!failure.Busy && !failure.Eligible && failure.Message.Contains("40"), "Insufficient training data not reported.");
await Send(new("delete", SampleId: sample.Id)); Check((await Send(new("status"))).Samples.Length == 0, "Deletion failed.");
await Send(new("mode", IntentMode.BackgroundLearn));
var background = await Send(new("status"));
Check(background.BackgroundLearning && background.Control.Mode == IntentMode.BackgroundLearn && !background.Control.Recording, "Background learning did not start passively.");
Check(IntentFiles.Read<IntentPreferences>(Path.Combine(root, "preferences.json"))?.BackgroundLearning == true, "Background preference was not persisted.");
await Task.Delay(2200);
Check((await Send(new("status"))).Control.ExpiresUtc > background.Control.ExpiresUtc, "Background lease was not renewed.");
for (int session = 0; session < 4; session++) for (int i = 0; i < 10; i++) foreach (var label in new[] { IntentLabel.Scroll, IntentLabel.Gesture })
{
    var confirmed = new IntentSample { Session = "session-" + session, Label = label, Frames = sample.Frames };
    IntentFiles.Write(Path.Combine(root, "samples", confirmed.Id + ".json"), confirmed);
}
now = now.AddMinutes(2); host.TryAutomaticTraining();
Check(!File.Exists(Path.Combine(root, "model.json")), "Training started while user was active.");
idle = true; now = now.AddMinutes(2); host.TryAutomaticTraining();
// Cold hardware initialization can exceed 10 seconds; use the same bounded
    // 60-second budget as the veto restart check below.
    for (int i = 0; i < 600 && (await Send(new("status"))).Busy; i++) await Task.Delay(100);
var trained = await Send(new("status"));
Check(File.Exists(Path.Combine(root, "model.json")) && trained.Control.Mode == IntentMode.BackgroundLearn, "Idle training failed to save and resume passive collection: " + trained.Message);
await Send(new("mode", IntentMode.ExperimentalVeto));
Check(IntentFiles.Read<IntentPreferences>(Path.Combine(root, "preferences.json"))?.AiVeto == true, "Veto preference was not persisted.");
var combined = await Send(new("status"));
Check(combined.BackgroundLearning && combined.Control.Mode == IntentMode.ExperimentalVeto, "Veto disabled background learning.");
await Send(new("background-off"));
var vetoOnly = await Send(new("status"));
Check(!vetoOnly.BackgroundLearning && vetoOnly.Control.Mode == IntentMode.ExperimentalVeto, "Disabling learning disabled veto.");
await Send(new("background-on"));
Check((await Send(new("status"))).Control.Mode == IntentMode.ExperimentalVeto, "Enabling learning disabled veto.");
await Send(new("train"));
for (int i = 0; i < 600 && (await Send(new("status"))).Busy; i++) await Task.Delay(100);
var afterCombinedTraining = await Send(new("status"));
Check(!afterCombinedTraining.Busy && afterCombinedTraining.BackgroundLearning && afterCombinedTraining.Control.Mode == IntentMode.ExperimentalVeto, "Training failed to restore both switches.");
// Hold the busy state deterministically instead of depending on training timing.
var busyField = typeof(IntentHost).GetField("_busy", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
busyField.SetValue(host, true);
try
{
    var stoppedWhileBusy = await Send(new("veto-off"));
    Check(stoppedWhileBusy.Error == null && stoppedWhileBusy.AiVeto == false && stoppedWhileBusy.Busy && stoppedWhileBusy.BackgroundLearning,
        "Busy engine rejected veto-off or changed background learning.");
    Check(IntentFiles.Read<IntentPreferences>(Path.Combine(root, "preferences.json"))?.AiVeto == false,
        "Busy-engine veto-off did not persist the user's choice.");
}
finally { busyField.SetValue(host, false); }
Check(IntentFiles.Read<IntentPreferences>(Path.Combine(root, "preferences.json"))?.AiVeto == false, "Veto off preference was not persisted.");
var learningOnly = await Send(new("status"));
Check(learningOnly.BackgroundLearning && learningOnly.Control.Mode == IntentMode.BackgroundLearn, "Disabling veto disabled learning.");
var readsBeforeIdle = host.SampleReads;
var modelTime = File.GetLastWriteTimeUtc(Path.Combine(root, "model.json"));
now = now.AddMinutes(6); host.TryAutomaticTraining();
Check(!(await Send(new("status"))).Busy && File.GetLastWriteTimeUtc(Path.Combine(root, "model.json")) == modelTime, "Unchanged labels triggered repeated training.");
Check(host.SampleReads == readsBeforeIdle, "Idle check reread unchanged traces.");
Check(!trained.Eligible, "Ambiguous data automatically authorized protection.");
var modelBeforeUnlabeledDelete = File.ReadAllText(Path.Combine(root, "model.json"));
var unlabeled = new IntentSample { Session = "unlabeled", Frames = sample.Frames };
IntentFiles.Write(Path.Combine(root, "samples", unlabeled.Id + ".json"), unlabeled);
now = now.AddMinutes(6); host.TryAutomaticTraining();
var withUnknown = await Send(new("status"));
Check(!withUnknown.Busy && withUnknown.Unknown == 1 && host.SampleReads == readsBeforeIdle + 1,
    "A new unconfirmed trace should only update one entry without retraining.");
await Send(new("delete", SampleId: unlabeled.Id));
Check((await Send(new("status"))).Unknown == 0, "Deleted sample retained in index.");
Check(File.ReadAllText(Path.Combine(root, "model.json")) == modelBeforeUnlabeledDelete, "Deleting an unlabeled trace invalidated confirmed training.");
await Send(new("mode", IntentMode.Off));
Check(IntentFiles.Read<IntentPreferences>(Path.Combine(root, "preferences.json"))?.BackgroundLearning == false, "Stop did not disable automatic resume.");
await Send(new("stop")); await running.WaitAsync(TimeSpan.FromSeconds(3));
Check(IntentFiles.Read<IntentControl>(Path.Combine(root, "control.json"))?.Mode == IntentMode.Off, "Stop left capture active.");
IntentFiles.Write(Path.Combine(root, "preferences.json"), new IntentPreferences { BackgroundLearning = true });
using (var resumedHost = new IntentHost(root, pipeName, () => false))
{
    var resumedRun = resumedHost.RunAsync(Process.GetCurrentProcess());
    // Cold hardware initialization can exceed 10 seconds; use the same bounded
    // 60-second budget as the veto restart check below.
    for (int i = 0; i < 600 && (await Send(new("status"))).Busy; i++) await Task.Delay(100);
    var resumed = await Send(new("status"));
    Check(!resumed.Busy && resumed.BackgroundLearning && resumed.Control.Mode == IntentMode.BackgroundLearn, $"Explicit background preference failed to resume after restart. Busy={resumed.Busy}, mode={resumed.Control.Mode}, message={resumed.Message}");
    await Send(new("stop")); await resumedRun.WaitAsync(TimeSpan.FromSeconds(3));
}
// Simulate engine restart after the user explicitly enabled veto. A valid saved
// model must be loaded before protection resumes; old preferences default off.
Check(!new IntentPreferences().AiVeto, "New users must not opt into veto automatically.");
IntentFiles.Write(Path.Combine(root, "preferences.json"), new IntentPreferences { BackgroundLearning = true, AiVeto = true });
using (var restarted = new IntentHost(root, pipeName, () => false))
{
    var run = restarted.RunAsync(Process.GetCurrentProcess());
    for (int i = 0; i < 600 && (await Send(new("status"))).Busy; i++) await Task.Delay(100);
    var state = await Send(new("status"));
    Check(state.AiVeto == true && state.HasModel && state.BackgroundLearning && state.Control.Mode == IntentMode.ExperimentalVeto, "Restart lost persisted veto choice.");
    await Send(new("stop")); await run.WaitAsync(TimeSpan.FromSeconds(3));
    Check(IntentFiles.Read<IntentPreferences>(Path.Combine(root, "preferences.json"))?.AiVeto == true, "Engine shutdown cleared saved veto.");
}
using (var restartedAgain = new IntentHost(root, pipeName, () => false))
{
    var run = restartedAgain.RunAsync(Process.GetCurrentProcess());
    var starting = await Send(new("status"));
    Check(starting.AiVeto == true, "Startup must report the saved choice even before model readiness.");
    for (int i = 0; i < 600 && (await Send(new("status"))).Busy; i++) await Task.Delay(100);
    Check((await Send(new("status"))).Control.Mode == IntentMode.ExperimentalVeto, "Engine stop/restart failed to resume veto.");
    await Send(new("mode", IntentMode.Off));
    Check(IntentFiles.Read<IntentPreferences>(Path.Combine(root, "preferences.json"))?.AiVeto == false, "Explicit stop must clear persisted veto.");
    await Send(new("stop")); await run.WaitAsync(TimeSpan.FromSeconds(3));
}
var cacheRoot = Path.Combine(root, "cache-test");
foreach (var key in new[] { "0000000000000000", "1111111111111111", "2222222222222222", "samples" })
{
    var directory = Directory.CreateDirectory(Path.Combine(cacheRoot, key));
    File.WriteAllText(Path.Combine(directory.FullName, "sentinel"), key);
    directory.LastWriteTimeUtc = DateTime.UtcNow.AddDays(key[0] == '0' ? -3 : -1);
}
IntentCache.Prune(cacheRoot, "2222222222222222");
Check(!Directory.Exists(Path.Combine(cacheRoot, "0000000000000000")) &&
    Directory.Exists(Path.Combine(cacheRoot, "1111111111111111")) &&
    Directory.Exists(Path.Combine(cacheRoot, "2222222222222222")) &&
    File.Exists(Path.Combine(cacheRoot, "samples", "sentinel")), "Cache cleanup removed active, recent or non-cache data.");
Console.WriteLine($"PASS: {checks} headless host, integrated settings protocol, lease and lifecycle checks.");

using IconExtractor;

// The character editor's item art, from the command line (the editor's "Extract icons" button runs the same).
//
// usage: IconExtractor [client folder] [client.db] [output folder]   (defaults: Client data/client.db data/char-editor/icons)
// Run from the LocalExile checkout's root, with Node and Tools/ooz installed.

string client = args.Length > 0 ? args[0] : "Client";
string database = args.Length > 1 ? args[1] : Path.Combine("data", "client.db");
string output = args.Length > 2 ? args[2] : Path.Combine("data", "char-editor", "icons");

var run = new IconExtraction();
var work = Task.Run(() => run.Run(client, database, output, Path.Combine("Tools", "ooz", "ooz_worker.mjs"),
    Environment.GetEnvironmentVariable("POE_NODE") ?? "node"));
while (!work.Wait(2000))
    Console.WriteLine($"  {run.Written + run.Existing + run.Missing + run.Undecoded}/{run.Total} ({run.Clock.Elapsed.TotalSeconds:0} s)");
if (run.Error is { } error) { Console.Error.WriteLine(error); return 1; }
Console.WriteLine($"done in {run.Clock.Elapsed.TotalSeconds:0} s: {run.Written} written, {run.Existing} already there, {run.Missing} not in the client, " +
    $"{run.Undecoded} in formats not decoded");
foreach (var (format, count) in run.Formats.OrderByDescending(f => f.Value)) Console.WriteLine($"  not decoded: {format} x{count}");
return 0;

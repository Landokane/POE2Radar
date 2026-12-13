using System.Diagnostics;
using POE2Radar.Core;
using POE2Radar.Overlay;

const string refreshWaitPrefix = "--refresh-wait=";
if (args.LastOrDefault() is { } waitArg
    && waitArg.StartsWith(refreshWaitPrefix, StringComparison.Ordinal)
    && int.TryParse(waitArg.AsSpan(refreshWaitPrefix.Length), out int previousPid))
{
    args = args[..^1];
    try
    {
        using var previous = Process.GetProcessById(previousPid);
        if (!previous.WaitForExit(15000))
        {
            Console.Error.WriteLine("Radar refresh stopped because the previous instance did not close.");
            return 3;
        }
    }
    catch (ArgumentException) { /* The previous instance already closed. */ }
}

int exitCode = RunRadar(args, out bool refreshRequested);
if (!refreshRequested)
    return exitCode;

try
{
    var executable = Environment.ProcessPath
        ?? throw new InvalidOperationException("The radar executable path is unavailable.");
    var start = new ProcessStartInfo(executable) { UseShellExecute = false };
    if (string.Equals(Path.GetFileNameWithoutExtension(executable), "dotnet", StringComparison.OrdinalIgnoreCase))
        start.ArgumentList.Add(Environment.GetCommandLineArgs()[0]);
    foreach (string arg in args)
        start.ArgumentList.Add(arg);
    start.ArgumentList.Add($"{refreshWaitPrefix}{Environment.ProcessId}");
    using var replacement = Process.Start(start);
    Console.WriteLine("Refreshing radar...");
    return 0;
}
catch (Exception ex)
{
    Console.Error.WriteLine($"Radar refresh failed: {ex.Message}");
    return 4;
}

static int RunRadar(string[] args, out bool refreshRequested)
{
    refreshRequested = false;
    Console.WriteLine("POE2Radar — map/radar overlay");
    Console.WriteLine("=============================");

    var pidIndex = Array.IndexOf(args, "--pid");
    if (pidIndex >= 0 && (pidIndex + 1 == args.Length || !int.TryParse(args[pidIndex + 1], out _)))
    {
        Console.Error.WriteLine("--pid requires a numeric game process ID.");
        return 1;
    }

    using var process = pidIndex < 0 ? ProcessHandle.AttachToPoE() : ProcessHandle.AttachToProcess(int.Parse(args[pidIndex + 1]));
    if (process is null)
    {
        Console.Error.WriteLine("PoE2 not running (no matching process found).");
        return 1;
    }
    Console.WriteLine($"Attached to {process.ProcessName} (PID {process.ProcessId})");

    var reader = new MemoryReader(process);

    var slot = Bootstrap.ResolveGameStateSlot(process, reader);
    if (slot == 0)
        return 2;

    Console.WriteLine();
    Console.WriteLine("Radar running. Open the in-game map to see terrain + entities.");
    Console.WriteLine("Atlas: open it in-game; rings are auto-positioned. F10 over a tile = inspect its map/content/biome.");
    Console.WriteLine("Ctrl+C to exit.");

    using var app = new RadarApp(process, reader, slot, inputEnabled: !args.Contains("--no-input"));
    void OnCancel(object? sender, ConsoleCancelEventArgs e)
    {
        e.Cancel = true;
        app.RequestShutdown();
    }
    Console.CancelKeyPress += OnCancel;
    try
    {
        refreshRequested = app.Run();
    }
    finally
    {
        Console.CancelKeyPress -= OnCancel;
    }

    if (!refreshRequested)
        Console.WriteLine("Done.");
    return 0;
}

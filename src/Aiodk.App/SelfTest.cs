using System.Diagnostics;
using System.Text;
using Aiodk.App.Services;
using Aiodk.Core.Abstractions;
using Aiodk.Core.Models;

namespace Aiodk.App;

/// <summary>
/// <c>aiodk.exe --self-test &lt;report-file&gt;</c>: runs every probe of the real backend without showing UI,
/// writes one line per probe to the report file, and exits 1 if any probe errored or threw.
/// CI runs this against the published (trimmed, single-file) exe, where packaging bugs show up.
/// Unavailable / NeedsElevation are fine (e.g. no battery on a CI runner).
/// </summary>
internal static class SelfTest
{
    public const string Flag = "--self-test";

    public static int Run(string reportPath)
    {
        var backend = AppServices.CreatePlatformBackend();
        var sb = new StringBuilder();
        sb.AppendLine($"aiodk self-test {ReportVersion()} on {backend.OsName} {backend.OsVersion}");
        var failed = 0;

        void Check<T>(string name, IProbe<T> probe) where T : class
        {
            var sw = Stopwatch.StartNew();
            string line;
            try
            {
                var result = probe.GetAsync().GetAwaiter().GetResult();
                var bad = result.Status == ProbeStatus.Error;
                if (bad)
                {
                    failed++;
                }

                line = $"{(bad ? "FAIL" : "ok  ")} {name,-10} {result.Status}{(result.Message is null ? "" : ": " + result.Message)}";
            }
            catch (Exception ex)
            {
                failed++;
                line = $"FAIL {name,-10} threw {ex.GetType().Name}: {ex.Message}";
            }

            sb.AppendLine($"{line} ({sw.ElapsedMilliseconds} ms)");
        }

        Check("battery", backend.Battery);
        Check("cpu", backend.Cpu);
        Check("gpu", backend.Gpu);
        Check("memory", backend.Memory);
        Check("disks", backend.Disks);
        Check("smart", backend.Smart);
        Check("usb", backend.Usb);
        Check("netports", backend.NetPorts);

        try
        {
            var live = backend.Live.SampleAsync().GetAwaiter().GetResult();
            sb.AppendLine($"ok   live       cpu={live.CpuLoadPercent?.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) ?? "n/a"}% mem={live.MemoryUsedBytes?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "n/a"}");
        }
        catch (Exception ex)
        {
            failed++;
            sb.AppendLine($"FAIL live       threw {ex.GetType().Name}: {ex.Message}");
        }

        sb.AppendLine(failed == 0 ? "PASS" : $"FAILED: {failed} probe(s)");
        File.WriteAllText(reportPath, sb.ToString());
        return failed == 0 ? 0 : 1;
    }

    private static string ReportVersion() => Aiodk.Core.Reports.ReportExporter.AppVersion;
}

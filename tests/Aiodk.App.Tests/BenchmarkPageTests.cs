using Aiodk.App.ViewModels;
using Aiodk.App.ViewModels.Storage;
using Aiodk.App.Views;
using Aiodk.Core.Benchmark;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Xunit;

namespace Aiodk.App.Tests;

public sealed class BenchmarkPageTests
{
    /// <summary>In-memory benchmark I/O that stores nothing; every operation takes a little real time.</summary>
    private sealed class InMemoryBenchmarkIo : IBenchmarkIo
    {
        public bool IsSupported => true;
        public List<FakeFile> Files { get; } = [];

        public BenchmarkVolumeSpace QueryVolume(string root) => new(500L * 1024 * 1024 * 1024, 512);

        public IBenchmarkFile CreateTestFile(string root, long length)
        {
            var f = new FakeFile(Path.Combine(root, "aiodk-bench", "aiodk-bench-test.tmp"));
            lock (Files)
            {
                Files.Add(f);
            }

            return f;
        }

        internal sealed class FakeFile(string path) : IBenchmarkFile
        {
            public string Path => path;
            public int Alignment => 4096;
            public volatile bool Disposed;

            public async ValueTask<int> ReadAsync(Memory<byte> buffer, long offset, CancellationToken cancellationToken)
            {
                await Task.Delay(1, cancellationToken);
                return buffer.Length;
            }

            public async ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, long offset, CancellationToken cancellationToken) =>
                await Task.Yield();

            public void Dispose() => Disposed = true;
        }
    }

    private sealed class CapturingSaver : Aiodk.App.Services.IFileSaver
    {
        public string? Name { get; private set; }
        public string? Content { get; private set; }

        public Task<string?> SaveAsync(string suggestedFileName, Aiodk.App.Services.ExportFormat format, string content)
        {
            Name = suggestedFileName;
            Content = content;
            return Task.FromResult<string?>(Path.Combine(Path.GetTempPath(), suggestedFileName));
        }
    }

    private static (MainWindow Window, MainViewModel Vm) Open()
    {
        var vm = new MainViewModel(TestAppBuilder.Services);
        var window = new MainWindow { DataContext = vm, Width = 1200, Height = 780 };
        window.Show();
        Pump();
        return (window, vm);
    }

    private static void Pump()
    {
        for (var i = 0; i < 3; i++)
        {
            Dispatcher.UIThread.RunJobs();
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        }
    }

    private static void PumpUntil(Func<bool> condition, int timeoutMs = 30_000)
    {
        var deadline = Environment.TickCount64 + timeoutMs;
        while (!condition())
        {
            Assert.True(Environment.TickCount64 < deadline, "Timed out waiting for the benchmark page.");
            Dispatcher.UIThread.RunJobs();
            Thread.Sleep(5);
        }

        Pump();
    }

    private static List<string> AllText(Visual root) =>
        [.. root.GetVisualDescendants().OfType<TextBlock>().Where(t => t.IsEffectivelyVisible).Select(t => t.Text ?? string.Empty)];

    [Fact]
    public void Page_renders_a_not_supported_notice_without_benchmark_io()
    {
        Ui.Run(() =>
        {
            TestAppBuilder.Services.SetLanguage("en");
            var (window, vm) = Open();
            try
            {
                vm.Navigate(PageKind.Benchmark);
                Pump();
                var page = Assert.IsType<BenchmarkViewModel>(vm.CurrentPage);
                Assert.False(page.IsSupported);
                Assert.False(page.StartCommand.CanExecute(null));
                var texts = AllText(window);
                Assert.Contains(page.Title, texts);
                Assert.Contains(texts, t => t.Contains("isn't available", StringComparison.Ordinal));
                Assert.DoesNotContain(texts, t => t.StartsWith('[') && t.EndsWith(']')); // no missing resource keys
            }
            finally
            {
                window.Close();
                vm.Dispose();
            }
        });
    }

    [Fact]
    public void Benchmark_lists_volumes_fills_the_grid_and_cleans_up()
    {
        Ui.Run(() =>
        {
            TestAppBuilder.Services.SetLanguage("en");
            var io = new InMemoryBenchmarkIo();
            TestAppBuilder.Backend.BenchmarkIo = io;
            var (window, vm) = Open();
            try
            {
                vm.Navigate(PageKind.Benchmark);
                Pump();
                var page = Assert.IsType<BenchmarkViewModel>(vm.CurrentPage);
                PumpUntil(() => !page.IsBusy);
                Assert.True(page.IsSupported);
                Assert.Equal(["C", "E"], page.Volumes.Select(v => v.Letter));
                Assert.Equal(@"C:\", page.SelectedVolume?.Root);
                Assert.Contains("NTFS", page.Volumes[0].Display, StringComparison.Ordinal);
                Assert.Equal(256L * 1024 * 1024, page.SelectedSize?.Bytes);
                Assert.Equal(3, page.SelectedPasses);
                Assert.Equal(4, page.Rows.Count);
                Assert.Contains(AllText(window), t => t.Contains("Results depend on the drive", StringComparison.Ordinal));
                Assert.False(page.HasExport); // nothing to export before a run

                page.SelectedVolume = page.Volumes[1];
                page.SelectedSize = page.Sizes[0];
                page.SelectedPasses = 1;
                page.PassDuration = TimeSpan.FromMilliseconds(30);
                var run = page.StartCommand.ExecuteAsync(null);
                Pump();
                Assert.True(page.IsRunning);
                PumpUntil(() => run.IsCompleted);

                Assert.False(page.HasError, page.Error);
                Assert.Equal(100, page.Progress);
                Assert.All(page.Rows, r =>
                {
                    Assert.NotNull(r.Read);
                    Assert.NotNull(r.Write);
                    Assert.EndsWith("MB/s", r.ReadText, StringComparison.Ordinal);
                });
                Assert.True(page.Rows[2].HasReadIops);
                Assert.False(page.Rows[0].HasReadIops);
                Assert.StartsWith(@"E:\", Assert.Single(io.Files).Path, StringComparison.Ordinal);
                Assert.True(io.Files[0].Disposed);
                var texts = AllText(window);
                Assert.Contains("SEQ1M Q8T1", texts);
                Assert.Contains(texts, t => t.Contains("best of 1 pass.", StringComparison.Ordinal));

                // Export after a finished run: JSON and HTML through the page's Export menu.
                Assert.True(page.HasExport);
                Assert.Equal(["Export as JSON", "Export as HTML"], page.ExportOptions.Select(o => o.Label));
                var report = Assert.IsType<Aiodk.Core.Models.BenchmarkReport>(page.LastReport);
                Assert.Equal("E", report.Volume.DriveLetter);
                Assert.Equal(4, report.Tests.Count);
                Assert.All(report.Tests, t => Assert.NotNull(t.ReadMBps));
                var saver = new CapturingSaver();
                var previousSaver = TestAppBuilder.Services.FileSaver;
                TestAppBuilder.Services.FileSaver = saver;
                try
                {
                    var export = page.ExportOptions[0].Execute();
                    PumpUntil(() => export.IsCompleted);
                    Assert.StartsWith("aiodk-benchmark-", saver.Name, StringComparison.Ordinal);
                    Assert.Contains("\"schema\": \"benchmark\"", saver.Content, StringComparison.Ordinal);
                    export = page.ExportOptions[1].Execute();
                    PumpUntil(() => export.IsCompleted);
                    Assert.Contains("SEQ1M Q8T1", saver.Content, StringComparison.Ordinal);
                    Assert.EndsWith(".html", saver.Name, StringComparison.Ordinal);
                }
                finally
                {
                    TestAppBuilder.Services.FileSaver = previousSaver;
                }

                // Leaving the page during a run cancels it and deletes the test file.
                page.PassDuration = TimeSpan.FromSeconds(30);
                _ = page.StartCommand.ExecuteAsync(null);
                PumpUntil(() => io.Files.Count == 2);
                Assert.False(page.HasExport); // the previous result is dropped when a new run starts
                vm.Navigate(PageKind.Home);
                PumpUntil(() => io.Files[1].Disposed);
                Assert.Null(vm.CurrentPage as BenchmarkViewModel);
            }
            finally
            {
                TestAppBuilder.Backend.BenchmarkIo = UnsupportedBenchmarkIo.Instance;
                window.Close();
                vm.Dispose();
            }
        });
    }

    [Fact]
    public void Benchmark_errors_are_localized()
    {
        Ui.Run(() =>
        {
            TestAppBuilder.Services.SetLanguage("en");
            var text = BenchmarkViewModel.Describe(new BenchmarkException(BenchmarkError.InsufficientSpace, "x")
            {
                RequiredBytes = 1024L * 1024 * 1024,
                FreeBytes = 512L * 1024 * 1024,
            });
            Assert.Contains("1\u00A0GB", text, StringComparison.Ordinal); // Fmt.Bytes uses a no-break space
            Assert.Contains("512\u00A0MB", text, StringComparison.Ordinal);

            TestAppBuilder.Services.SetLanguage("ru");
            try
            {
                Assert.Contains("Недостаточно", BenchmarkViewModel.Describe(new BenchmarkException(BenchmarkError.InsufficientSpace, "x")), StringComparison.Ordinal);
                Assert.DoesNotContain("[", BenchmarkViewModel.Describe(new BenchmarkException(BenchmarkError.CannotCreateFile, "denied")), StringComparison.Ordinal);
            }
            finally
            {
                TestAppBuilder.Services.SetLanguage("en");
            }
        });
    }
}

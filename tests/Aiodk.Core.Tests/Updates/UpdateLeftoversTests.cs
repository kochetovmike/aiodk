using Aiodk.Core.Updates;

namespace Aiodk.Core.Tests.Updates;

public sealed class UpdateLeftoversTests
{
    [Fact]
    public void Removes_only_old_update_folders_with_the_exact_name()
    {
        var root = Directory.CreateTempSubdirectory("aiodk-sweep-").FullName;
        try
        {
            string Make(string name, TimeSpan age, bool withSubdir = false)
            {
                var d = Directory.CreateDirectory(Path.Combine(root, name));
                File.WriteAllText(Path.Combine(d.FullName, "setup.exe"), "x");
                if (withSubdir)
                {
                    d.CreateSubdirectory("nested");
                }

                d.CreationTimeUtc = DateTime.UtcNow - age;
                return d.FullName;
            }

            var old = Make("aiodk-update-" + new string('a', 32), TimeSpan.FromDays(2));
            var fresh = Make("aiodk-update-" + new string('b', 32), TimeSpan.FromMinutes(5));
            var wrongName = Make("aiodk-update-mine", TimeSpan.FromDays(2));
            var nested = Make("aiodk-update-" + new string('c', 32), TimeSpan.FromDays(2), withSubdir: true);

            Assert.Equal(1, UpdateLeftovers.Sweep(root, DateTime.UtcNow));
            Assert.False(Directory.Exists(old));
            Assert.True(Directory.Exists(fresh));
            Assert.True(Directory.Exists(wrongName));
            Assert.True(Directory.Exists(nested));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void Missing_root_is_not_an_error() =>
        Assert.Equal(0, UpdateLeftovers.Sweep(Path.Combine(Path.GetTempPath(), "aiodk-no-such-" + Guid.NewGuid().ToString("N")), DateTime.UtcNow));
}

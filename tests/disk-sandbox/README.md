# Disk sandbox

Destructive code (Format, Flash, and anything else that writes to a disk) is tested only against virtual disks, never
real hardware. On Windows that is a VHDX created, attached and deleted by
[`VirtualDisk`](../Aiodk.Platform.Windows.Tests/Sandbox/VirtualDisk.cs) through `diskpart`.

Sandbox tests need two things and skip themselves otherwise:

- an elevated process (attaching a VHDX needs administrator rights), and
- `AIODK_DISK_SANDBOX=1` in the environment, so an elevated developer shell never creates disks by accident.

GitHub's `windows-latest` runners are elevated, and CI sets the variable for the sandbox step. To run them locally,
from an **administrator** terminal:

```sh
set AIODK_DISK_SANDBOX=1
dotnet test --project tests/Aiodk.Platform.Windows.Tests/Aiodk.Platform.Windows.Tests.csproj --filter-namespace "Aiodk.Platform.Windows.Tests.Sandbox"
```

A VHDX shows up as an internal ("File Backed Virtual") disk, so tests pass the Advanced option to the target policy.
Files go to `%TEMP%\aiodk-disk-sandbox\` and are detached and deleted when a test ends; if a run is killed, detach
leftovers in Disk Management and delete the folder.

Each tool also has a `--dry-run` mode (`aiodk.exe --dry-run`): every check runs and every step is logged, nothing is written.

using System.Text.Json.Serialization;
using Aiodk.Core.Models;
using Aiodk.Core.Reports;

namespace Aiodk.Core.Serialization;

/// <summary>
/// Source-generated System.Text.Json metadata for every exported report (trim/AOT safe, no reflection).
/// camelCase property names, indented output, enums written as their exact member names.
/// The output shape is described by <c>schemas/*.schema.json</c>.
/// </summary>
[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    WriteIndented = true,
    UseStringEnumConverter = true,
    DefaultIgnoreCondition = JsonIgnoreCondition.Never)]
[JsonSerializable(typeof(ReportEnvelope<BatteryReport>))]
[JsonSerializable(typeof(ReportEnvelope<CpuReport>))]
[JsonSerializable(typeof(ReportEnvelope<GpuReport>))]
[JsonSerializable(typeof(ReportEnvelope<MemoryReport>))]
[JsonSerializable(typeof(ReportEnvelope<DiskReport>))]
[JsonSerializable(typeof(ReportEnvelope<SmartReport>))]
[JsonSerializable(typeof(ReportEnvelope<UsbReport>))]
[JsonSerializable(typeof(ReportEnvelope<NetPortReport>))]
[JsonSerializable(typeof(ReportEnvelope<BenchmarkReport>))]
[JsonSerializable(typeof(ReportEnvelope<Aiodk.Core.DeviceCheck.DeviceCheckReport>))]
[JsonSerializable(typeof(ProbeResult<BatteryReport>))]
[JsonSerializable(typeof(ProbeResult<CpuReport>))]
[JsonSerializable(typeof(ProbeResult<GpuReport>))]
[JsonSerializable(typeof(ProbeResult<MemoryReport>))]
[JsonSerializable(typeof(ProbeResult<DiskReport>))]
[JsonSerializable(typeof(ProbeResult<SmartReport>))]
[JsonSerializable(typeof(ProbeResult<UsbReport>))]
[JsonSerializable(typeof(ProbeResult<NetPortReport>))]
[JsonSerializable(typeof(FullSystemReport))]
public sealed partial class AiodkJsonContext : JsonSerializerContext;

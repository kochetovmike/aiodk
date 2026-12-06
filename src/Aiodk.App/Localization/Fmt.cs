using System.Globalization;
using Aiodk.Core.Models;

namespace Aiodk.App.Localization;

/// <summary>Culture-aware display formatting for values shown in the UI. Every method returns "—" for missing values.</summary>
public static class Fmt
{
    public const string Missing = "—";

    private static Localizer L => Localizer.Instance;
    private static CultureInfo C => Localizer.Instance.Culture;

    /// <summary>Binary byte size with a localized unit: 1.5 GB / 1,5 GB / 1,5 ГБ.</summary>
    public static string Bytes(long? bytes) => bytes is { } b ? ByteSize(b, C, L) : Missing;

    internal static string ByteSize(long bytes, CultureInfo culture, Localizer l)
    {
        string[] units = ["Unit_B", "Unit_KB", "Unit_MB", "Unit_GB", "Unit_TB", "Unit_PB"];
        double value = Math.Abs(bytes);
        var unit = 0;
        while (value >= 1024 && unit < units.Length - 1)
        {
            value /= 1024;
            unit++;
        }

        var sign = bytes < 0 ? "-" : string.Empty;
        var number = unit == 0 ? value.ToString("0", culture) : value.ToString(value < 10 ? "0.#" : "0", culture);
        return $"{sign}{number} {l[units[unit]]}";
    }

    public static string Number(long? value) => value is { } v ? v.ToString("N0", C) : Missing;

    public static string Number(int? value) => value is { } v ? v.ToString("N0", C) : Missing;

    /// <summary>Percent from a 0–100 value, e.g. "42%" / "42 %".</summary>
    public static string Percent(double? value, int decimals = 0) =>
        value is { } v ? (v / 100.0).ToString("P" + decimals.ToString(CultureInfo.InvariantCulture), C) : Missing;

    public static string MHz(int? mhz) => mhz is { } v ? L.Format("Unit_MHzFormat", v.ToString("N0", C)) : Missing;

    public static string Hz(int? hz) => hz is { } v ? L.Format("Unit_HzFormat", v.ToString("N0", C)) : Missing;

    public static string MTs(int? mts) => mts is { } v ? L.Format("Unit_MTsFormat", v.ToString("N0", C)) : Missing;

    public static string Celsius(int? c) => c is { } v ? $"{v.ToString(C)} °C" : Missing;

    public static string Hours(long? h) => h is { } v ? L.Format("Unit_HoursFormat", v, v.ToString("N0", C)) : Missing;

    public static string MWh(long? mwh) => mwh is { } v ? L.Format("Unit_MWhFormat", v.ToString("N0", C)) : Missing;

    public static string Text(string? s) => string.IsNullOrWhiteSpace(s) ? Missing : s.Trim();

    public static string YesNo(bool? b) => b is { } v ? L[v ? "Common_Yes" : "Common_No"] : Missing;

    public static string Date(DateTimeOffset? d) => d is { } v ? v.LocalDateTime.ToString("d", C) : Missing;

    public static string Resolution(int? w, int? h, int? hz)
    {
        if (w is null || h is null)
        {
            return Missing;
        }

        var res = $"{w.Value.ToString(C)} × {h.Value.ToString(C)}";
        return hz is { } r ? $"{res} @ {Hz(r)}" : res;
    }

    /// <summary>Uptime like "3 d 4 h 12 min" (localized, plural-aware).</summary>
    public static string Duration(TimeSpan t)
    {
        if (t.TotalMinutes < 1)
        {
            return L.Format("Duration_LessThanMinute");
        }

        return t.TotalDays >= 1
            ? L.Format("Duration_DaysHoursMinutes", (int)t.TotalDays, t.Hours, t.Minutes)
            : L.Format("Duration_HoursMinutes", t.Hours, t.Minutes);
    }

    /// <summary>USB negotiated link speed: "480 Mb/s", "5 Gb/s", ...</summary>
    public static string UsbSpeed(UsbSpeed? speed) => speed switch
    {
        Core.Models.UsbSpeed.Low => L.Format("Unit_MbpsFormat", 1.5.ToString("0.#", C)),
        Core.Models.UsbSpeed.Full => L.Format("Unit_MbpsFormat", "12"),
        Core.Models.UsbSpeed.High => L.Format("Unit_MbpsFormat", "480"),
        Core.Models.UsbSpeed.Super => L.Format("Unit_GbpsFormat", "5"),
        Core.Models.UsbSpeed.SuperPlus => L.Format("Unit_GbpsFormat", "10"),
        Core.Models.UsbSpeed.SuperPlus2x2 => L.Format("Unit_GbpsFormat", "20"),
        _ => L["Common_Unknown"],
    };

    public static string Bus(DiskBusType bus) => bus switch
    {
        DiskBusType.Sata => "SATA",
        DiskBusType.Sas => "SAS",
        DiskBusType.Nvme => "NVMe",
        DiskBusType.Usb => "USB",
        DiskBusType.Sd => "SD",
        DiskBusType.Mmc => "MMC",
        DiskBusType.Scsi => "SCSI",
        DiskBusType.Raid => "RAID",
        DiskBusType.Virtual => L["Disk_BusVirtual"],
        DiskBusType.Other => L["Common_Other"],
        _ => L["Common_Unknown"],
    };

    public static string Media(DiskMediaType media) => media switch
    {
        DiskMediaType.Hdd => "HDD",
        DiskMediaType.Ssd => "SSD",
        DiskMediaType.Scm => "SCM",
        _ => L["Common_Unknown"],
    };
}

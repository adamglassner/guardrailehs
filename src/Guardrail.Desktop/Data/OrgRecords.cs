using System.Text.Json.Serialization;

namespace Guardrail.Data;

/// <summary>A site in the corporate → region → district → location hierarchy.</summary>
public sealed class Location : RecordBase
{
    public static readonly string[] Types = ["Plant", "Warehouse", "Office", "Terminal / yard", "Shop", "Job site", "Store", "Other"];
    public const string Active = "Active";
    public const string Inactive = "Inactive";
    public static readonly string[] Statuses = [Active, Inactive];

    public string Name { get; set; } = "";
    /// <summary>Short code used on reports, e.g. "DAL-01".</summary>
    public string Code { get; set; } = "";
    public string Type { get; set; } = "Plant";
    public string Region { get; set; } = "";
    public string District { get; set; } = "";
    public string Address { get; set; } = "";
    public string CityState { get; set; } = "";
    public string Manager { get; set; } = "";
    public string Phone { get; set; } = "";
    public decimal? Employees { get; set; }
    public string Status { get; set; } = Active;
    public string Notes { get; set; } = "";

    [JsonIgnore] public override string Prefix => "LOC";
    [JsonIgnore] public bool IsActive => Status == Active;
    [JsonIgnore] public string DisplayStatus => Status;
    /// <summary>"South › Dallas" (whatever parts are filled in).</summary>
    [JsonIgnore] public string Hierarchy => string.Join(" › ", new[] { Region, District }.Where(s => s.Length > 0));
    [JsonIgnore] public string EmployeesText => Employees is { } e ? e.ToString("N0") : "—";

    /// <summary>
    /// How many records across Guardrail use this location's name (so renaming can carry them along).
    /// </summary>
    [JsonIgnore] public int UsageCount => LocationNames.Usage(Name);
}

/// <summary>Helpers for location names used across every module.</summary>
public static class LocationNames
{
    /// <summary>Active location names, for suggestions in every Location field.</summary>
    public static string[] ActiveNames() =>
        DataStore.Locations.Items.Where(l => l.IsActive).Select(l => l.Name).Where(n => n.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(n => n, StringComparer.OrdinalIgnoreCase).ToArray();

    /// <summary>Every record type with a Location, as (store items, getter, setter).</summary>
    private static IEnumerable<(IEnumerable<RecordBase> Items, Func<RecordBase, string> Get, Action<RecordBase, string> Set, Action<RecordBase> Save)> Fields()
    {
        yield return (DataStore.Actions.Items, r => ((ActionItem)r).Location, (r, v) => ((ActionItem)r).Location = v, r => DataStore.Actions.Update((ActionItem)r));
        yield return (DataStore.Observations.Items, r => ((Observation)r).Location, (r, v) => ((Observation)r).Location = v, r => DataStore.Observations.Update((Observation)r));
        yield return (DataStore.Compliance.Items, r => ((ComplianceItem)r).Location, (r, v) => ((ComplianceItem)r).Location = v, r => DataStore.Compliance.Update((ComplianceItem)r));
        yield return (DataStore.Claims.Items, r => ((Claim)r).Location, (r, v) => ((Claim)r).Location = v, r => DataStore.Claims.Update((Claim)r));
        yield return (DataStore.Monthly.Items, r => ((MonthlyEntry)r).Location, (r, v) => ((MonthlyEntry)r).Location = v, r => DataStore.Monthly.Update((MonthlyEntry)r));
        yield return (DataStore.Permits.Items, r => ((WorkPermit)r).Location, (r, v) => ((WorkPermit)r).Location = v, r => DataStore.Permits.Update((WorkPermit)r));
        yield return (DataStore.Loto.Items, r => ((LotoProcedure)r).Location, (r, v) => ((LotoProcedure)r).Location = v, r => DataStore.Loto.Update((LotoProcedure)r));
        yield return (DataStore.Sds.Items, r => ((SdsEntry)r).Location, (r, v) => ((SdsEntry)r).Location = v, r => DataStore.Sds.Update((SdsEntry)r));
        yield return (DataStore.Incidents.Items, r => ((Incident)r).Location, (r, v) => ((Incident)r).Location = v, r => DataStore.Incidents.Update((Incident)r));
        yield return (DataStore.Inspections.Items, r => ((Inspection)r).Location, (r, v) => ((Inspection)r).Location = v, r => DataStore.Inspections.Update((Inspection)r));
        yield return (DataStore.Risks.Items, r => ((RiskAssessment)r).Location, (r, v) => ((RiskAssessment)r).Location = v, r => DataStore.Risks.Update((RiskAssessment)r));
        yield return (DataStore.Changes.Items, r => ((ChangeRequest)r).Location, (r, v) => ((ChangeRequest)r).Location = v, r => DataStore.Changes.Update((ChangeRequest)r));
        yield return (DataStore.Drivers.Items, r => ((Driver)r).Location, (r, v) => ((Driver)r).Location = v, r => DataStore.Drivers.Update((Driver)r));
        yield return (DataStore.Vehicles.Items, r => ((Vehicle)r).Location, (r, v) => ((Vehicle)r).Location = v, r => DataStore.Vehicles.Update((Vehicle)r));
        yield return (DataStore.FleetAccidents.Items, r => ((FleetAccident)r).Location, (r, v) => ((FleetAccident)r).Location = v, r => DataStore.FleetAccidents.Update((FleetAccident)r));
    }

    public static int Usage(string name) =>
        name.Length == 0 ? 0 : Fields().Sum(f => f.Items.Count(r => string.Equals(f.Get(r), name, StringComparison.OrdinalIgnoreCase)));

    /// <summary>Renames a location everywhere it's used. Returns how many records changed.</summary>
    public static int Rename(string from, string to)
    {
        if (from.Length == 0 || string.Equals(from, to, StringComparison.Ordinal)) return 0;
        int changed = 0;
        foreach (var f in Fields())
            foreach (var r in f.Items.Where(r => string.Equals(f.Get(r), from, StringComparison.OrdinalIgnoreCase)).ToList())
            {
                f.Set(r, to);
                f.Save(r);
                changed++;
            }
        return changed;
    }

    /// <summary>Location names already typed into records that aren't set up yet (offered as one-click imports).</summary>
    public static string[] UnlistedNamesInUse()
    {
        var known = new HashSet<string>(DataStore.Locations.Items.Select(l => l.Name), StringComparer.OrdinalIgnoreCase);
        return Fields().SelectMany(f => f.Items.Select(f.Get)).Select(n => n.Trim())
            .Where(n => n.Length > 0 && !known.Contains(n))
            .Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(n => n, StringComparer.OrdinalIgnoreCase).ToArray();
    }
}

/// <summary>
/// An extra field the organization adds to a kind of record (Settings → Custom fields), e.g. "Shift" on incidents
/// or "Fuel card #" on vehicles. Values are kept on each record in <see cref="RecordBase.Custom"/> by this field's id,
/// so renaming a field keeps what was entered.
/// </summary>
public sealed class CustomField : RecordBase
{
    public const string Text = "Text";
    public const string LongText = "Long text";
    public const string NumberKind = "Number";
    public const string DateKind = "Date";
    public const string YesNo = "Yes / No";
    public const string Choice = "Choice";
    public static readonly string[] Kinds = [Text, LongText, NumberKind, DateKind, YesNo, Choice];
    public const string Active = "Active";
    public const string Hidden = "Hidden";
    public static readonly string[] Statuses = [Active, Hidden];

    public string Name { get; set; } = "";
    /// <summary>The record it belongs to: the record class name, e.g. "Incident" (see <see cref="CustomFields.RecordTypes"/>).</summary>
    public string RecordType { get; set; } = "Incident";
    public string Kind { get; set; } = Text;
    /// <summary>Choice fields: the options, one per line.</summary>
    public string Options { get; set; } = "";
    public bool Required { get; set; }
    public string Hint { get; set; } = "";
    public string Status { get; set; } = Active;
    public int Order { get; set; }

    [JsonIgnore] public override string Prefix => "CF";
    [JsonIgnore] public bool IsActive => Status == Active;
    [JsonIgnore] public string Key => Id.ToString("N");
    [JsonIgnore] public string[] OptionList =>
        Options.Split(['\n', '\r', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
    [JsonIgnore] public string RecordTypeName => CustomFields.DisplayName(RecordType);
    [JsonIgnore] public int UsageCount => CustomFields.Usage(this);
}

/// <summary>Custom field definitions and the values stored on records.</summary>
public static class CustomFields
{
    /// <summary>Every kind of record that can have custom fields: (class name, name shown in Settings).</summary>
    public static readonly (string Type, string Name)[] RecordTypes =
    [
        (nameof(Incident), "Incidents"), (nameof(ActionItem), "Actions"), (nameof(Observation), "Observations"),
        (nameof(RiskAssessment), "Risk assessments"), (nameof(MonthlyEntry), "Monthly data"), (nameof(LibraryDocument), "Library documents"),
        (nameof(Claim), "Claims"), (nameof(BbsObservation), "Behavioral observations"), (nameof(ChangeRequest), "Management of change"),
        (nameof(WorkPermit), "Work permits"), (nameof(LotoProcedure), "Lockout / tagout procedures"), (nameof(SdsEntry), "Safety data sheets"),
        (nameof(ComplianceItem), "Regulatory compliance"), (nameof(TrainingRecord), "Training records"),
        (nameof(Driver), "Drivers"), (nameof(Vehicle), "Vehicles"), (nameof(Dvir), "DVIR inspections"), (nameof(MaintenanceOrder), "Maintenance orders"),
        (nameof(HosLog), "Hours of service logs"), (nameof(FleetAccident), "Fleet accidents"), (nameof(Location), "Locations"),
    ];

    public static string DisplayName(string type) => RecordTypes.FirstOrDefault(t => t.Type == type).Name ?? type;

    /// <summary>The active fields for a kind of record, in order.</summary>
    public static List<CustomField> For(string recordType) =>
        DataStore.CustomFields.Items.Where(f => f.IsActive && f.RecordType == recordType && f.Name.Length > 0)
            .OrderBy(f => f.Order).ThenBy(f => f.CreatedAt).ToList();

    public static string Get(RecordBase record, CustomField field) =>
        record.Custom is { } c && c.TryGetValue(field.Key, out var v) ? v : "";

    public static void Set(RecordBase record, CustomField field, string value)
    {
        value = value.Trim();
        if (value.Length == 0)
        {
            record.Custom?.Remove(field.Key);
            if (record.Custom is { Count: 0 }) record.Custom = null;
            return;
        }
        (record.Custom ??= [])[field.Key] = value;
    }

    /// <summary>Stored values are culture-neutral: dates as yyyy-MM-dd, numbers with a dot.</summary>
    public static DateTime? ParseDate(string s) =>
        DateTime.TryParseExact(s, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var d) ? d : null;
    public static decimal? ParseNumber(string s) =>
        decimal.TryParse(s, System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out var n) ? n : null;
    public static string FormatDate(DateTime? d) => d?.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture) ?? "";
    public static string FormatNumber(decimal? n) => n?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "";

    /// <summary>A stored value as people read it ("Mar 4, 2026", "2,500").</summary>
    public static string Display(CustomField field, string value) => field.Kind switch
    {
        CustomField.DateKind => ParseDate(value)?.ToString("MMM d, yyyy") ?? value,
        CustomField.NumberKind => ParseNumber(value)?.ToString("#,0.##") ?? value,
        _ => value,
    };

    /// <summary>How many records have something filled in for this field.</summary>
    public static int Usage(CustomField field)
    {
        int n = 0;
        foreach (var r in AllRecords(field.RecordType))
            if (r.Custom?.ContainsKey(field.Key) == true) n++;
        return n;
    }

    private static IEnumerable<RecordBase> AllRecords(string type) => type switch
    {
        nameof(Incident) => DataStore.Incidents.Items, nameof(ActionItem) => DataStore.Actions.Items, nameof(Observation) => DataStore.Observations.Items,
        nameof(RiskAssessment) => DataStore.Risks.Items, nameof(MonthlyEntry) => DataStore.Monthly.Items, nameof(LibraryDocument) => DataStore.Library.Items,
        nameof(Claim) => DataStore.Claims.Items, nameof(BbsObservation) => DataStore.Bbs.Items, nameof(ChangeRequest) => DataStore.Changes.Items,
        nameof(WorkPermit) => DataStore.Permits.Items, nameof(LotoProcedure) => DataStore.Loto.Items, nameof(SdsEntry) => DataStore.Sds.Items,
        nameof(ComplianceItem) => DataStore.Compliance.Items, nameof(TrainingRecord) => DataStore.Training.Items,
        nameof(Driver) => DataStore.Drivers.Items, nameof(Vehicle) => DataStore.Vehicles.Items, nameof(Dvir) => DataStore.Dvirs.Items,
        nameof(MaintenanceOrder) => DataStore.Maintenance.Items, nameof(HosLog) => DataStore.Hos.Items, nameof(FleetAccident) => DataStore.FleetAccidents.Items,
        nameof(Location) => DataStore.Locations.Items,
        _ => [],
    };
}

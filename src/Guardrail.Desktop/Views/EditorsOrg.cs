using Guardrail.Data;
using Guardrail.Services;

namespace Guardrail.Views;

/// <summary>Editors for the organization: locations and custom fields.</summary>
public static partial class Editors
{
    public static Location? EditLocation(Location? existing, string? name = null)
    {
        var l = existing ?? new Location { Name = name ?? "" };
        bool isNew = existing is null;
        string oldName = l.Name;
        int used = isNew ? 0 : l.UsageCount;

        string[] Suggest(Func<Location, string> pick) => DataStore.Locations.Items.Select(pick).Where(s => s.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(s => s).ToArray();

        var dialog = new FormDialog(
            isNew ? "Add location" : $"Edit {l.Name}",
            isNew ? "A plant, office, terminal or job site. Its name is offered in every Location field across GuardHawk."
                  : $"{l.Number}" + (used > 0 ? $" · used on {used} record{(used == 1 ? "" : "s")}" : ""),
            [
                new FormField { Key = "name", Label = "Location name", Required = true, Value = l.Name, Hint = isNew ? "e.g. Dallas Plant, North Terminal" : used > 0 ? "Renaming updates every record that uses it." : null },
                new FormField { Key = "code", Label = "Code", Value = l.Code, Hint = "Optional short code for reports, e.g. DAL-01." },
                new FormField { Key = "type", Label = "Type", Kind = FieldKind.Choice, Options = Location.Types, Value = l.Type },
                new FormField { Key = "region", Label = "Region", Value = l.Region, Suggestions = Suggest(x => x.Region), Hint = "Corporate → region → district → location. Leave blank if you don't use regions." },
                new FormField { Key = "district", Label = "District", Value = l.District, Suggestions = Suggest(x => x.District) },
                new FormField { Key = "address", Label = "Street address", Value = l.Address },
                new FormField { Key = "city", Label = "City and state", Value = l.CityState },
                new FormField { Key = "manager", Label = "Site manager", Value = l.Manager },
                new FormField { Key = "phone", Label = "Phone", Value = l.Phone },
                new FormField { Key = "employees", Label = "Employees", Kind = FieldKind.Number, Value = l.Employees },
                new FormField { Key = "status", Label = "Status", Kind = FieldKind.Choice, Options = Location.Statuses, Value = l.Status, Hint = "Inactive locations stay on old records but aren't suggested for new ones." },
                new FormField { Key = "notes", Label = "Notes", Kind = FieldKind.MultiLine, Value = l.Notes },
            ],
            allowDelete: !isNew,
            saveText: isNew ? "Add location" : "Save changes");

        dialog.AddCustomFields(l);

        if (dialog.ShowDialog() != true) return null;

        if (dialog.DeleteRequested)
        {
            DataStore.Locations.Delete(l);
            Toaster.Show(used > 0 ? $"{l.Name} removed from the list. The {used} record{(used == 1 ? "" : "s")} using it keep the name." : $"{l.Name} removed.");
            return null;
        }

        string newName = dialog.Text("name");
        if (DataStore.Locations.Items.Any(x => x != l && string.Equals(x.Name, newName, StringComparison.OrdinalIgnoreCase)))
        {
            MessageDialog.Inform("Already set up", $"There's already a location called \"{newName}\".");
            return null;
        }

        l.Name = newName;
        l.Code = dialog.Text("code");
        l.Type = dialog.Text("type");
        l.Region = dialog.Text("region");
        l.District = dialog.Text("district");
        l.Address = dialog.Text("address");
        l.CityState = dialog.Text("city");
        l.Manager = dialog.Text("manager");
        l.Phone = dialog.Text("phone");
        l.Employees = dialog.Number("employees");
        l.Status = dialog.Text("status");
        l.Notes = dialog.Text("notes");

        if (isNew) DataStore.Locations.Add(l); else DataStore.Locations.Update(l);
        int renamed = isNew ? 0 : LocationNames.Rename(oldName, newName);
        Toaster.Show(isNew ? $"{l.Name} added." : renamed > 0 ? $"{l.Name} saved and updated on {renamed} record{(renamed == 1 ? "" : "s")}." : $"{l.Name} saved.");
        return l;
    }

    /// <summary>Adds or edits a custom field. <paramref name="recordType"/> pre-selects the kind of record for a new field.</summary>
    public static CustomField? EditCustomField(CustomField? existing, string? recordType = null)
    {
        var f = existing ?? new CustomField { RecordType = recordType ?? CustomFields.RecordTypes[0].Type };
        bool isNew = existing is null;
        int used = isNew ? 0 : f.UsageCount;
        var typeNames = CustomFields.RecordTypes.Select(t => t.Name).ToArray();

        var fields = new List<FormField>
        {
            new() { Key = "name", Label = "Field name", Required = true, Value = f.Name, Hint = isNew ? "e.g. Shift, Contractor company, Fuel card #" : null },
        };
        // Moving a field that already has values to another kind of record would strand them, so it's only offered while unused.
        if (used == 0)
            fields.Add(new() { Key = "type", Label = "Add it to", Kind = FieldKind.Choice, Options = typeNames, Value = f.RecordTypeName });
        fields.Add(new() { Key = "kind", Label = "Type of answer", Kind = FieldKind.Choice, Options = CustomField.Kinds, Value = f.Kind,
            Hint = "Choice: pick one from a list. Yes / No: a simple switch. Long text: a few lines of notes." });
        fields.Add(new() { Key = "options", Label = "Choices", Kind = FieldKind.MultiLine, Value = f.Options, Hint = "Only for Choice fields: one option per line, e.g. Day, Evening, Night." });
        fields.Add(new() { Key = "required", Label = "Required", Kind = FieldKind.Choice, Options = ["No", "Yes"], Value = f.Required ? "Yes" : "No",
            Hint = "Required fields must be filled in before a record can be saved." });
        fields.Add(new() { Key = "hint", Label = "Help text", Value = f.Hint, Hint = "Optional. Shown under the field, like this sentence." });
        if (!isNew)
            fields.Add(new() { Key = "status", Label = "Status", Kind = FieldKind.Choice, Options = CustomField.Statuses, Value = f.Status,
                Hint = "Hidden fields leave forms but keep what was already entered, so you can bring them back later." });

        var dialog = new FormDialog(
            isNew ? "Add custom field" : $"Edit {f.Name}",
            isNew ? "An extra field on one kind of record. It appears under \"More details\" on that record's form."
                  : $"{f.RecordTypeName}" + (used > 0 ? $" · filled in on {used} record{(used == 1 ? "" : "s")}" : " · not filled in on any record yet"),
            fields,
            allowDelete: !isNew,
            saveText: isNew ? "Add field" : "Save changes");

        while (true)
        {
            if (dialog.ShowDialog() != true) return null;

            if (dialog.DeleteRequested)
            {
                DataStore.CustomFields.Delete(f);
                Toaster.Show(used > 0 ? $"{f.Name} removed. Hide it instead if you might want its {used} saved value{(used == 1 ? "" : "s")} back." : $"{f.Name} removed.");
                return null;
            }

            string name = dialog.Text("name");
            string type = used == 0 ? CustomFields.RecordTypes.First(t => t.Name == dialog.Text("type")).Type : f.RecordType;
            string kind = dialog.Text("kind");
            string options = string.Join("\n", dialog.Text("options").Split(['\n', '\r', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Distinct(StringComparer.OrdinalIgnoreCase));

            string? problem =
                kind == CustomField.Choice && options.Length == 0 ? "Add at least one choice (one per line) for a Choice field." :
                DataStore.CustomFields.Items.Any(x => x != f && x.RecordType == type && string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase))
                    ? $"{CustomFields.DisplayName(type)} already have a field called \"{name}\"." : null;
            if (problem != null)
            {
                MessageDialog.Inform("Check the field", problem);
                // Show the dialog again with what was typed.
                dialog = new FormDialog(isNew ? "Add custom field" : $"Edit {f.Name}", "Fix the highlighted problem and save again.",
                    fields.Select(x => new FormField
                    {
                        Key = x.Key, Label = x.Label, Kind = x.Kind, Options = x.Options, Hint = x.Hint, Required = x.Required,
                        Value = x.Kind == FieldKind.MultiLine || x.Kind == FieldKind.Choice || x.Kind == FieldKind.Text ? dialog.Text(x.Key) : x.Value,
                    }), allowDelete: !isNew, saveText: isNew ? "Add field" : "Save changes");
                continue;
            }

            f.Name = name;
            f.RecordType = type;
            f.Kind = kind;
            f.Options = options;
            f.Required = dialog.Text("required") == "Yes";
            f.Hint = dialog.Text("hint");
            if (!isNew) f.Status = dialog.Text("status");
            if (isNew)
            {
                f.Order = DataStore.CustomFields.Items.Where(x => x.RecordType == type).Select(x => x.Order + 1).DefaultIfEmpty(0).Max();
                DataStore.CustomFields.Add(f);
            }
            else DataStore.CustomFields.Update(f);
            Toaster.Show(isNew ? $"{f.Name} added to {f.RecordTypeName.ToLowerInvariant()}." : $"{f.Name} saved.");
            return f;
        }
    }
}

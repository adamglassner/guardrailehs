using System.Windows;
using System.Windows.Controls;
using Guardrail.Data;
using Guardrail.Services;

namespace Guardrail.Views;

/// <summary>Settings → Custom fields: extra fields the organization adds to any kind of record.</summary>
public sealed class CustomFieldsView : UserControl
{
    private static readonly double[] Columns = [0, 120, 90, 90, 90]; // 0 = star
    private readonly StackPanel _groups = new();
    private readonly TextBlock _count = new() { FontSize = 11.5, Margin = new Thickness(2, 8, 0, 0) };
    private readonly StackPanel _empty = new() { HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 40, 0, 44) };
    private readonly Border _emptyCard;

    public CustomFieldsView()
    {
        var page = new StackPanel();

        // ----- Header -----
        var header = new DockPanel { Margin = new Thickness(0, 0, 0, 18) };
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        var back = IconButton("", "Settings", "GhostButton");
        back.Margin = new Thickness(0, 0, 8, 0);
        back.Click += (_, _) => MainWindow.Instance?.ShowSettings();
        var add = IconButton("", "Add field", "PrimaryButton");
        add.Click += (_, _) => Editors.EditCustomField(null);
        buttons.Children.Add(back);
        buttons.Children.Add(add);
        DockPanel.SetDock(buttons, Dock.Right);
        header.Children.Add(buttons);

        var badge = new Border { Width = 56, Height = 56, CornerRadius = new CornerRadius(16), Margin = new Thickness(0, 0, 14, 0) };
        badge.SetResourceReference(Border.BackgroundProperty, "Brush.AccentSoft");
        var glyph = new TextBlock { Text = "", Style = Res<Style>("Icon"), FontSize = 24, HorizontalAlignment = HorizontalAlignment.Center };
        glyph.SetResourceReference(TextBlock.ForegroundProperty, "Brush.Accent");
        badge.Child = glyph;
        DockPanel.SetDock(badge, Dock.Left);
        header.Children.Add(badge);
        var titles = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        titles.Children.Add(new TextBlock { Text = "Custom fields", Style = Res<Style>("PageTitle") });
        titles.Children.Add(new TextBlock
        {
            Style = Res<Style>("Muted"), Margin = new Thickness(0, 4, 0, 0), TextWrapping = TextWrapping.Wrap,
            Text = "Track anything GuardHawk doesn't ask for out of the box, like Shift on incidents, Contractor company on permits or Fuel card # on vehicles. " +
                   "Custom fields appear under \"More details\" on that kind of record's form, and sync to GuardHawk Server with everything else.",
        });
        header.Children.Add(titles);
        page.Children.Add(header);

        page.Children.Add(_groups);

        // ----- Empty state -----
        _emptyCard = new Border { Style = Res<Style>("Card") };
        var emptyIcon = new TextBlock { Text = "", Style = Res<Style>("Icon"), FontSize = 28, HorizontalAlignment = HorizontalAlignment.Center };
        emptyIcon.SetResourceReference(TextBlock.ForegroundProperty, "Brush.TextMuted");
        _empty.Children.Add(emptyIcon);
        _empty.Children.Add(new TextBlock { Text = "No custom fields yet", FontSize = 15, FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 10, 0, 4) });
        _empty.Children.Add(new TextBlock { Text = "Add a field and pick which records it belongs to: incidents, vehicles, drivers and more.", Style = Res<Style>("Muted"), HorizontalAlignment = HorizontalAlignment.Center });
        var emptyAdd = IconButton("", "Add your first field", "PrimaryButton");
        emptyAdd.HorizontalAlignment = HorizontalAlignment.Center;
        emptyAdd.Margin = new Thickness(0, 16, 0, 0);
        emptyAdd.Click += (_, _) => Editors.EditCustomField(null);
        _empty.Children.Add(emptyAdd);
        _emptyCard.Child = _empty;
        page.Children.Add(_emptyCard);

        _count.SetResourceReference(TextBlock.ForegroundProperty, "Brush.TextMuted");
        page.Children.Add(_count);
        Content = page;

        DataStore.CustomFields.Changed += OnChanged;
        Unloaded += (_, _) => DataStore.CustomFields.Changed -= OnChanged;
        Refresh();
    }

    private void OnChanged(object? sender, EventArgs e) => Dispatcher.Invoke(Refresh);

    private void Refresh()
    {
        _groups.Children.Clear();
        var all = DataStore.CustomFields.Items.ToList();
        foreach (var (type, name) in CustomFields.RecordTypes)
        {
            var fields = all.Where(f => f.RecordType == type).OrderBy(f => !f.IsActive).ThenBy(f => f.Order).ThenBy(f => f.CreatedAt).ToList();
            if (fields.Count == 0) continue;

            var card = new Border { Style = Res<Style>("Card"), Padding = new Thickness(0), ClipToBounds = true, Margin = new Thickness(0, 0, 0, 14) };
            var table = new StackPanel();
            var title = new DockPanel { Margin = new Thickness(16, 14, 16, 8) };
            var addHere = IconButton("", "Add", "GhostButton");
            addHere.ToolTip = $"Add a field to {name.ToLowerInvariant()}";
            addHere.Click += (_, _) => Editors.EditCustomField(null, type);
            DockPanel.SetDock(addHere, Dock.Right);
            title.Children.Add(addHere);
            title.Children.Add(new TextBlock { Text = name, FontSize = 15, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center });
            table.Children.Add(title);

            var head = new Border { Padding = new Thickness(16, 8, 16, 8) };
            head.SetResourceReference(Border.BackgroundProperty, "Brush.SurfaceAlt");
            head.Child = Row(["FIELD", "TYPE", "REQUIRED", "FILLED IN", "STATUS"], header: true);
            table.Children.Add(head);
            foreach (var f in fields)
            {
                var button = new Button { Style = Res<Style>("TableRow"), ToolTip = "Click to edit", DataContext = f };
                string kind = f.Kind == CustomField.Choice ? $"Choice ({f.OptionList.Length})" : f.Kind;
                button.Content = Row([f.Name, kind, f.Required ? "Yes" : "No", f.UsageCount.ToString("N0"), f.Status]);
                button.Click += (_, _) => Editors.EditCustomField(f);
                table.Children.Add(button);
            }
            card.Child = table;
            _groups.Children.Add(card);
        }
        _emptyCard.Visibility = all.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        int types = all.Select(f => f.RecordType).Distinct().Count();
        _count.Text = all.Count == 0 ? "" : $"{all.Count} custom field{(all.Count == 1 ? "" : "s")} on {types} kind{(types == 1 ? "" : "s")} of record · click a row to edit, hide or remove it";
    }

    private Grid Row(string[] cells, bool header = false)
    {
        var grid = new Grid();
        for (int i = 0; i < Columns.Length; i++)
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = Columns[i] == 0 ? new GridLength(1, GridUnitType.Star) : new GridLength(Columns[i]) });
        for (int i = 0; i < cells.Length && i < Columns.Length; i++)
        {
            FrameworkElement cell;
            if (!header && i == Columns.Length - 1)
            {
                var pill = new Border { Style = Res<Style>("StatusPill"), Tag = cells[i] == CustomField.Active ? "Current" : "Denied" };
                pill.Child = new TextBlock { Text = cells[i] };
                cell = pill;
            }
            else
            {
                var t = new TextBlock { Text = cells[i], TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0) };
                if (header) t.Style = Res<Style>("TableHeader");
                else if (i == 0) { t.FontWeight = FontWeights.SemiBold; t.SetResourceReference(TextBlock.ForegroundProperty, "Brush.Accent"); }
                cell = t;
            }
            Grid.SetColumn(cell, i);
            grid.Children.Add(cell);
        }
        return grid;
    }

    private static Button IconButton(string glyph, string text, string style)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal };
        row.Children.Add(new TextBlock { Text = glyph, Style = Res<Style>("Icon"), Margin = new Thickness(0, 0, 6, 0) });
        row.Children.Add(new TextBlock { Text = text });
        return new Button { Style = Res<Style>(style), Content = row };
    }

    private static T Res<T>(string key) => (T)Application.Current.FindResource(key);
}

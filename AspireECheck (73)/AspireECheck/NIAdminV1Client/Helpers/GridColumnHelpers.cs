using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Markup;
using NIAdminV1Client.Windows;

namespace NIAdminV1Client.Helpers;

/// <summary>
/// Shared "truncate long values + view-full button" cell behavior for RadGridView columns, generalized from
/// the pattern originally built for the Ingoing-query detail template (CheckDBExDetailField/FullValueWindow)
/// so every results grid in the project gets the same treatment for any string field that might run long
/// (base64 blobs, free-text notes, concatenated claims, etc.), not just CheckDBEx's flattened properties.
///
/// A value at or under TruncateThreshold renders exactly as a plain column would - the cell is a borderless,
/// transparent, read-only TextBox that looks identical to a TextBlock at a glance, and still supports the
/// text selection/copy every grid in this project already relies on (see CopyCell_Click's context menu,
/// which keeps working alongside this - it reads the column's bound value directly, not the TextBox). Only
/// a value over the threshold shows the "…" button, which opens the same FullValueWindow used everywhere
/// else (Base64⇄text toggle and PKCS#7 parsing included, since FullValueWindow doesn't care where its value
/// came from).
///
/// The template is built via XamlReader.Parse rather than FrameworkElementFactory: a hand-built
/// FrameworkElementFactory tree forces WPF down its legacy "unoptimized tree" instantiation path
/// (FrameworkElementFactory.InstantiateUnoptimizedTree), which - as the first version of this file
/// discovered the hard way - throws InvalidOperationException ("FrameworkElementFactory 必須位於已密封的樣板
/// 中" / "must be within a sealed template") the moment RadGridView actually tries to realize a cell from
/// it, no matter how carefully the factory calls are ordered. Parsing real XAML instead produces the same
/// kind of compiled/"optimized" template RoleManagementPanel's own inline XAML cell templates already use
/// successfully elsewhere in this project, sidestepping the problem entirely.
/// </summary>
public static class GridColumnHelpers
{
    public const int TruncateThreshold = 40;

    /// <summary>
    /// A XAML-parsed template can't wire Click="SomeMethod" the way compiled XAML does (there's no
    /// code-behind class to resolve the method name against at parse time), so every "view full value"
    /// button's Click is instead caught by ONE application-wide class handler registered here (Button.Click
    /// bubbles, so a class handler sees every Button click anywhere in the app). OnAnyButtonClick filters
    /// down to just the buttons this helper created by checking Uid (repurposed here as a plain string
    /// carrying the column's display name - empty/unset for every other button in the app, including
    /// RoleManagementPanel's own XAML-declared cell templates, which wire Click the normal way and are
    /// untouched by any of this).
    /// </summary>
    static GridColumnHelpers()
    {
        EventManager.RegisterClassHandler(typeof(Button), Button.ClickEvent, new RoutedEventHandler(OnAnyButtonClick));
    }

    /// <summary>
    /// Called from a grid's AutoGeneratingColumn handler for a string-typed auto-generated column: replaces
    /// its default cell rendering with the truncate+view-full template, bound to the same property the
    /// column was already going to display (Telerik sets GridViewColumn.UniqueName to the source property
    /// name for auto-generated columns - already relied on elsewhere in this codebase, e.g. the
    /// "type"/"value"/"listAliasDB"/"RowRevision" cancellation checks next to each call site of this
    /// method).
    /// </summary>
    public static void ApplyTruncatedValueTemplate(Telerik.Windows.Controls.GridViewDataColumn column, string? displayName = null)
    {
        var path = column.UniqueName;
        if (string.IsNullOrEmpty(path)) return;

        column.CellTemplate = BuildTemplate(path, displayName ?? column.Header?.ToString() ?? path);
    }

    /// <summary>Same behavior for an explicitly-declared column (no AutoGeneratingColumn event involved) -
    /// pass the bound property path and the label to show as FullValueWindow's title directly.</summary>
    public static void ApplyTruncatedValueTemplate(Telerik.Windows.Controls.GridViewDataColumn column, string propertyPath, string displayName)
        => column.CellTemplate = BuildTemplate(propertyPath, displayName);

    private static DataTemplate BuildTemplate(string propertyPath, string displayName)
    {
        // Plain string concatenation on purpose, not string interpolation: raw XAML markup extensions
        // ("{Binding ...}", "{StaticResource ...}") are made of literal curly braces, and getting those to
        // coexist with C# interpolation's own brace-escaping rules (doubled braces in a normal interpolated
        // string; a DIFFERENT rule again for a raw interpolated string like $"""...""") is exactly the kind
        // of thing that's easy to get subtly wrong with no compiler here to catch it. Concatenation has no
        // escaping rules to get wrong - every brace below means exactly what it looks like it means.
        var safePath = XmlEscape(propertyPath);
        var safeName = XmlEscape(displayName);

        var xaml =
            "<DataTemplate xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" " +
            "xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\" " +
            "xmlns:helpers=\"clr-namespace:NIAdminV1Client.Helpers;assembly=NIAdminV1Client\">" +
            "<DataTemplate.Resources>" +
            "<helpers:TruncateConverter x:Key=\"_Trunc\"/>" +
            "<helpers:TruncatedVisibilityConverter x:Key=\"_TruncVis\"/>" +
            "</DataTemplate.Resources>" +
            "<StackPanel Orientation=\"Horizontal\">" +
            "<TextBox Text=\"{Binding " + safePath + ", Converter={StaticResource _Trunc}, Mode=OneWay}\" " +
            "IsReadOnly=\"True\" IsReadOnlyCaretVisible=\"True\" BorderThickness=\"0\" " +
            "Background=\"Transparent\" VerticalAlignment=\"Center\" Padding=\"0\"/>" +
            "<Button Content=\"…\" Padding=\"4,0,4,0\" Margin=\"4,0,0,0\" ToolTip=\"查看完整\" Uid=\"" + safeName + "\" " +
            "Visibility=\"{Binding " + safePath + ", Converter={StaticResource _TruncVis}}\" " +
            "Tag=\"{Binding " + safePath + "}\"/>" +
            "</StackPanel>" +
            "</DataTemplate>";

        return (DataTemplate)XamlReader.Parse(xaml);
    }

    private static void OnAnyButtonClick(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: string value } button) return;
        if (string.IsNullOrEmpty(button.Uid)) return;

        var window = new FullValueWindow(button.Uid, value) { Owner = Window.GetWindow(button) };
        window.Show();
    }

    private static string XmlEscape(string s) => s
        .Replace("&", "&amp;")
        .Replace("<", "&lt;")
        .Replace(">", "&gt;")
        .Replace("\"", "&quot;")
        .Replace("'", "&apos;");
}

/// <summary>Truncates a string to GridColumnHelpers.TruncateThreshold chars (plus an ellipsis) for display -
/// same rule as CheckDBExDetailField.DisplayValue, generalized into a reusable converter. Public because
/// GridColumnHelpers.BuildTemplate references it by name from a XAML string (XamlReader.Parse resolves
/// clr-namespace types via normal reflection, same as any other markup-compiled DataTemplate).</summary>
public sealed class TruncateConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var s = value?.ToString() ?? string.Empty;
        return s.Length > GridColumnHelpers.TruncateThreshold ? s[..GridColumnHelpers.TruncateThreshold] + "…" : s;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

/// <summary>Visible only when the bound string is long enough to have been truncated - shows/hides the
/// "view full value" button next to it.</summary>
public sealed class TruncatedVisibilityConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var s = value?.ToString() ?? string.Empty;
        return s.Length > GridColumnHelpers.TruncateThreshold ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
/// <summary>Pretty-prints a JSON string (2-space indent) for readability in a wrap-able read-only TextBox -
/// used by the Ingoing Msg Query panel's row-details section for msgJsonRequest/msgJsonReply, which arrive
/// from the server as compact single-line JSON. Falls back to the original string unchanged when it isn't
/// valid JSON, so a malformed or non-JSON value still displays instead of showing nothing. System.Text.Json
/// types are fully-qualified here rather than adding a "using System.Text.Json;" - this file already avoids
/// blanket usings that could collide (see NIBankECheckPane.xaml.cs's own comments on the same convention).</summary>
public sealed class JsonPrettyConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var s = value?.ToString();
        if (string.IsNullOrWhiteSpace(s)) return string.Empty;
        try
        {
            using var doc = System.Text.Json.JsonDocument.Parse(s);
            // Default JsonSerializer options escape every non-ASCII character (CJK included) as \uXXXX -
            // meant for safely embedding JSON inside HTML/JS, not for display. This is a plain read-only
            // WPF TextBox, not HTML, so there's no injection risk here; UnsafeRelaxedJsonEscaping turns that
            // escaping off (while still escaping what JSON itself requires - quotes, backslashes, control
            // characters) so Chinese text like maskName's "賴○德" renders as actual characters instead of
            // "\u8CF4\u25CB\u5FB7".
            var options = new System.Text.Json.JsonSerializerOptions
            {
                WriteIndented = true,
                Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            };
            return System.Text.Json.JsonSerializer.Serialize(doc.RootElement, options);
        }
        catch (System.Text.Json.JsonException)
        {
            return s;
        }
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}


using System.Reflection;
using AetherCurrentUnlocker;
using AetherCurrentUnlocker.Windows;
using Roxyz0501.Dalamud.CommonUi;

internal static class CommandChecks
{
    public static void Run()
    {
        PluginCommand[] rows = MainWindow.CreateCommandRows();
        Require(rows.Length == 2, "Expected exactly the two public inputs.");
        Require(rows[0].Cells is ["/acnav"] && rows[0].ClipboardText == "/acnav", "Root command mismatch.");
        Require(rows[1].Cells is ["/acnav", "stop"] && rows[1].ClipboardText == "/acnav stop", "Stop command mismatch.");

        var tab = new StandardPluginCommands(rows);
        var empty = new StandardPluginCommands();
        CheckSyntaxColumns(tab, 2);
        CheckSyntaxColumns(new StandardPluginCommands(rows[0]), 1);
        CheckSyntaxColumns(empty, 0);
        Require(empty.GetFontText("ja").Contains("このプラグインにコマンドはありません。"), "Missing empty state.");
        Require(empty.GetFontText("en").Contains("This plugin has no commands."), "Missing English empty state.");

        // Reuse the same tab across switches, as the main window does.
        string initial = tab.GetFontText("ja");
        foreach (string code in L.SupportedCodes)
        {
            string text = tab.GetFontText(code);
            Require(text.Contains(StandardPluginCommands.Title(code)), $"Missing command title for {code}.");
            foreach (PluginCommand row in rows)
            {
                string description = row.Description.Get(code);
                Require(!string.IsNullOrWhiteSpace(description) && text.Contains(row.ClipboardText + description),
                    $"Missing {code} text for {row.ClipboardText}.");
                Require(code == "en" || description != row.Description.En, $"Unexpected English fallback in {code}.");
            }
            Require(rows[0].Description.Get(code) != rows[1].Description.Get(code), $"Duplicate descriptions for {code}.");
        }
        Require(tab.GetFontText("ja") == initial && tab.GetFontText("unknown") == tab.GetFontText("en"),
            "Language switch or English fallback mismatch.");
        Console.WriteLine("Command checks passed: seven languages, two clipboard strings, syntax columns and empty-state text.");
    }

    private static void CheckSyntaxColumns(StandardPluginCommands tab, int expected)
    {
        // The shared renderer exposes no public layout API. Inspect its preallocated
        // columns before drawing so this test needs no game or system clipboard.
        FieldInfo? field = typeof(StandardPluginCommands).GetField("syntaxHeaders", BindingFlags.NonPublic | BindingFlags.Instance);
        Require(field?.GetValue(tab) is string[] headers && headers.Length == expected,
            $"Expected {expected} command and subcommand columns.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}

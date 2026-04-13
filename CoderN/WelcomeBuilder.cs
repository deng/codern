namespace CoderN;

internal static class WelcomeBuilder
{
    private static readonly string[] WelcomeArt =
    [
        "/\\     /\\\\",
        "{  `---'  }",
        "{  O   O  }",
        "~~>  V  <~~",
        "\\\\  \\|/  /",
        "`-----'__",
    ];

    public static string Build(WorkspaceContext workspace, string model, string approval, string sessionId, int? consoleWidth = null)
    {
        var width = Math.Max(68, Math.Min(consoleWidth ?? 80, 84));
        var inner = width - 4;
        const int gap = 3;
        var leftWidth = (inner - gap) / 2;
        var rightWidth = inner - gap - leftWidth;

        string Row(string text)
        {
            var body = TextUtil.Middle(text, width - 4);
            return $"| {body.PadRight(width - 4)} |";
        }

        static string Divider(int boxWidth, char c) => "+" + new string(c, boxWidth - 2) + "+";

        string Center(string text)
        {
            var body = TextUtil.Middle(text, inner);
            return $"| {body.PadLeft((inner + body.Length) / 2).PadRight(inner)} |";
        }

        string Cell(string label, string value, int size)
        {
            var body = TextUtil.Middle($"{label,-9} {value}", size);
            return body.PadRight(size);
        }

        string Pair(string leftLabel, string leftValue, string rightLabel, string rightValue)
        {
            var left = Cell(leftLabel, leftValue, leftWidth);
            var right = Cell(rightLabel, rightValue, rightWidth);
            return $"| {left}{new string(' ', gap)}{right} |";
        }

        var line = Divider(width, '=');
        var rows = WelcomeArt.Select(Center).ToList();
        rows.Add(Center("MINI CODING AGENT"));
        rows.Add(Divider(width, '-'));
        rows.Add(Row(string.Empty));
        rows.Add(Row("WORKSPACE  " + TextUtil.Middle(workspace.Cwd, inner - 11)));
        rows.Add(Pair("MODEL", model, "BRANCH", workspace.Branch));
        rows.Add(Pair("APPROVAL", approval, "SESSION", sessionId));
        rows.Add(Row(string.Empty));

        return string.Join(Environment.NewLine, Enumerable.Repeat(line, 1).Concat(rows).Concat(Enumerable.Repeat(line, 1)));
    }
}

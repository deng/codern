namespace CoderN;

internal enum ReplCommandKind
{
    Empty,
    Exit,
    Help,
    Memory,
    History,
    Session,
    Reset,
    Prompt,
}

internal sealed record ReplCommand(ReplCommandKind Kind, string? Prompt = null);

internal static class ReplCommandParser
{
    public static ReplCommand Parse(string? input)
    {
        var trimmed = input?.Trim() ?? string.Empty;
        if (trimmed.Length == 0)
        {
            return new ReplCommand(ReplCommandKind.Empty);
        }

        return trimmed switch
        {
            "/exit" or "/quit" => new ReplCommand(ReplCommandKind.Exit),
            "/help" => new ReplCommand(ReplCommandKind.Help),
            "/memory" => new ReplCommand(ReplCommandKind.Memory),
            "/history" => new ReplCommand(ReplCommandKind.History),
            "/session" => new ReplCommand(ReplCommandKind.Session),
            "/reset" => new ReplCommand(ReplCommandKind.Reset),
            _ => new ReplCommand(ReplCommandKind.Prompt, trimmed),
        };
    }
}

using System.Text;

namespace CoderN;

internal static class CliText
{
    public static string HelpText()
    {
        var builder = new StringBuilder();
        builder.AppendLine("Commands:");
        builder.AppendLine("/help    Show this help message.");
        builder.AppendLine("/history Show the compacted session transcript.");
        builder.AppendLine("/memory  Show the distilled working memory.");
        builder.AppendLine("/session Show the session JSON path.");
        builder.AppendLine("/reset   Clear history and working memory.");
        builder.AppendLine("/exit    Exit the agent.");
        builder.AppendLine("/quit    Exit the agent.");
        return builder.ToString().TrimEnd();
    }
}

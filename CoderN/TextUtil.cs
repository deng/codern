using System.Text;

namespace CoderN;

internal static class TextUtil
{
    public static string Clip(string? text, int limit)
    {
        text ??= string.Empty;
        if (text.Length <= limit)
        {
            return text;
        }

        return $"{text[..limit]}\n...[truncated {text.Length - limit} chars]";
    }

    public static string Middle(string? text, int limit)
    {
        text = (text ?? string.Empty).Replace("\r", string.Empty).Replace("\n", " ", StringComparison.Ordinal);
        if (text.Length <= limit)
        {
            return text;
        }

        if (limit <= 3)
        {
            return text[..limit];
        }

        var left = (limit - 3) / 2;
        var right = limit - 3 - left;
        return $"{text[..left]}...{text[^right..]}";
    }

    public static string JoinLines(IEnumerable<string> lines)
    {
        var builder = new StringBuilder();
        var first = true;
        foreach (var line in lines)
        {
            if (!first)
            {
                builder.AppendLine();
            }

            builder.Append(line);
            first = false;
        }

        return builder.ToString();
    }
}

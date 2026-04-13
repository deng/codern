using System.Text;

namespace CoderN;

internal static class MemoryFormatter
{
    public static string Format(SessionMemory memory)
    {
        var builder = new StringBuilder();
        builder.AppendLine("Memory:");
        builder.AppendLine($"- task: {(string.IsNullOrWhiteSpace(memory.Task) ? "-" : memory.Task)}");
        builder.AppendLine($"- files: {(memory.Files.Count == 0 ? "-" : string.Join(", ", memory.Files))}");
        builder.AppendLine("- notes:");
        if (memory.Notes.Count == 0)
        {
            builder.AppendLine("- none");
        }
        else
        {
            foreach (var note in memory.Notes)
            {
                builder.AppendLine($"- {note}");
            }
        }

        return builder.ToString().TrimEnd();
    }
}

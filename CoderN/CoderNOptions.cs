using System.Globalization;

namespace CoderN;

public sealed record CoderNOptions
{
    public string Cwd { get; init; } = ".";
    public string Model { get; init; } = "qwen3.5:9b";
    public string Host { get; init; } = "http://127.0.0.1:11434";
    public int OllamaTimeoutSeconds { get; init; } = 300;
    public string? Resume { get; init; }
    public ApprovalPolicy Approval { get; init; } = ApprovalPolicy.Ask;
    public int MaxStepsHint { get; init; } = 6;
    public int MaxOutputTokens { get; init; } = 512;
    public float Temperature { get; init; } = 0.2f;
    public float TopP { get; init; } = 0.9f;
    public string? OneShotPrompt { get; init; }
    internal bool ReadOnly { get; init; }
    internal bool PersistSession { get; init; } = true;
    internal int Depth { get; init; }
    internal int MaxDepth { get; init; } = 1;

    public static string UsageText =>
        "Usage: codern [--cwd PATH] [--model MODEL] [--host URL] [--ollama-timeout N] " +
        "[--resume latest|ID] [--approval ask|auto|never] [--max-steps N] " +
        "[--max-output-tokens N] [--temperature N] [--top-p N] [prompt]";

    public static CoderNOptions Parse(string[] args)
    {
        var options = new CoderNOptions();
        var promptParts = new List<string>();

        for (var index = 0; index < args.Length; index++)
        {
            var arg = args[index];
            if (arg == "--")
            {
                for (index++; index < args.Length; index++)
                {
                    promptParts.Add(args[index]);
                }

                break;
            }

            if (arg is "--help" or "-h")
            {
                throw new HelpRequestedException();
            }

            if (arg.StartsWith("-", StringComparison.Ordinal) && !arg.StartsWith("--", StringComparison.Ordinal))
            {
                throw new ArgumentException($"unknown option: {arg}");
            }

            if (!arg.StartsWith("--", StringComparison.Ordinal))
            {
                promptParts.Add(arg);
                continue;
            }

            string NextValue()
            {
                if (index + 1 >= args.Length)
                {
                    throw new ArgumentException($"missing value for {arg}");
                }

                if (args[index + 1].StartsWith("--", StringComparison.Ordinal))
                {
                    throw new ArgumentException($"missing value for {arg}");
                }

                index++;
                return args[index];
            }

            options = arg switch
            {
                "--cwd" => options with { Cwd = NextValue() },
                "--model" => options with { Model = NextValue() },
                "--host" => options with { Host = NextValue() },
                "--ollama-timeout" => options with { OllamaTimeoutSeconds = ParseIntOption(arg, NextValue(), min: 1) },
                "--resume" => options with { Resume = NextValue() },
                "--approval" => options with { Approval = ParseApproval(NextValue()) },
                "--max-steps" => options with { MaxStepsHint = ParseIntOption(arg, NextValue(), min: 1) },
                "--max-output-tokens" => options with { MaxOutputTokens = ParseIntOption(arg, NextValue(), min: 1) },
                "--temperature" => options with { Temperature = ParseFloatOption(arg, NextValue(), min: 0f) },
                "--top-p" => options with { TopP = ParseFloatOption(arg, NextValue(), min: 0f, max: 1f) },
                _ => throw new ArgumentException($"unknown option: {arg}"),
            };
        }

        if (promptParts.Count > 0)
        {
            options = options with { OneShotPrompt = string.Join(' ', promptParts).Trim() };
        }

        return options;
    }

    private static ApprovalPolicy ParseApproval(string value) =>
        value switch
        {
            "ask" => ApprovalPolicy.Ask,
            "auto" => ApprovalPolicy.Auto,
            "never" => ApprovalPolicy.Never,
            _ => throw new ArgumentException($"invalid approval mode: {value}"),
        };

    private static int ParseIntOption(string optionName, string value, int min)
    {
        if (!int.TryParse(value, CultureInfo.InvariantCulture, out var parsed))
        {
            throw new ArgumentException($"invalid integer for {optionName}: {value}");
        }

        if (parsed < min)
        {
            throw new ArgumentException($"{optionName} must be >= {min}");
        }

        return parsed;
    }

    private static float ParseFloatOption(string optionName, string value, float min, float? max = null)
    {
        if (!float.TryParse(value, CultureInfo.InvariantCulture, out var parsed))
        {
            throw new ArgumentException($"invalid number for {optionName}: {value}");
        }

        if (parsed < min || (max is float upper && parsed > upper))
        {
            if (max is float bounded)
            {
                throw new ArgumentException($"{optionName} must be in [{min.ToString(CultureInfo.InvariantCulture)}, {bounded.ToString(CultureInfo.InvariantCulture)}]");
            }

            throw new ArgumentException($"{optionName} must be >= {min.ToString(CultureInfo.InvariantCulture)}");
        }

        return parsed;
    }
}

internal sealed class HelpRequestedException : Exception;

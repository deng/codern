namespace CoderN;

internal static class App
{
    public static async Task<int> RunAsync(CoderNOptions options)
    {
        await using var agent = await CoderNAgent.CreateAsync(options);

        Console.WriteLine(agent.BuildWelcome());

        if (options.OneShotPrompt is not null)
        {
            Console.WriteLine();
            Console.WriteLine(await agent.AskAsync(options.OneShotPrompt));
            return 0;
        }

        while (true)
        {
            Console.Write("\ncodern> ");
            var input = Console.ReadLine();
            if (input is null)
            {
                Console.WriteLine();
                return 0;
            }

            var command = ReplCommandParser.Parse(input);
            switch (command.Kind)
            {
                case ReplCommandKind.Empty:
                    continue;
                case ReplCommandKind.Exit:
                    return 0;
                case ReplCommandKind.Help:
                    Console.WriteLine(CliText.HelpText());
                    continue;
                case ReplCommandKind.Memory:
                    Console.WriteLine(agent.MemoryText());
                    continue;
                case ReplCommandKind.History:
                    Console.WriteLine(agent.HistoryText());
                    continue;
                case ReplCommandKind.Session:
                    Console.WriteLine(agent.SessionPath);
                    continue;
                case ReplCommandKind.Reset:
                    await agent.ResetAsync();
                    Console.WriteLine("session reset");
                    continue;
                case ReplCommandKind.Prompt:
                    Console.WriteLine();
                    Console.WriteLine(await agent.AskAsync(command.Prompt!));
                    continue;
                default:
                    throw new InvalidOperationException($"unknown repl command kind: {command.Kind}");
            }
        }
    }
}

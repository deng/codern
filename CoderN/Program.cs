using CoderN;

try
{
    var options = CoderNOptions.Parse(args);
    var exitCode = await App.RunAsync(options);
    return exitCode;
}
catch (HelpRequestedException)
{
    Console.WriteLine(CoderNOptions.UsageText);
    return 0;
}
catch (ArgumentException exception)
{
    Console.Error.WriteLine(exception.Message);
    return 1;
}

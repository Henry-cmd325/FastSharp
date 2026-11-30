namespace FastSharp.Modules.Logging;

internal static partial class FastSharpLogger
{
    public const string CategoryName = "FastSharp.Modules";

    [LoggerMessage(EventId = 1000, Level = LogLevel.Information, Message = "[FastSharp] Mapping endpoints from assembly {AssemblyName}.")]
    public static partial void LogMappingAssembly(ILogger logger, string assemblyName);
}

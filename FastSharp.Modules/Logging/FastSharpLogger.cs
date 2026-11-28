namespace FastSharp.Modules.Logging;

internal static partial class FastSharpLogger
{
    public const string CategoryName = "FastSharp.Modules";

    [LoggerMessage(EventId = 1000, Level = LogLevel.Information, Message = "[FastSharp] Starting module scan for {AssemblyCount} assembly/assemblies.")]
    public static partial void LogStartingModuleScan(ILogger logger, int assemblyCount);

    [LoggerMessage(EventId = 1001, Level = LogLevel.Information, Message = "[FastSharp] Scanning assembly {AssemblyName} for modules and endpoints.")]
    public static partial void LogScanningAssembly(ILogger logger, string assemblyName);

    [LoggerMessage(EventId = 1002, Level = LogLevel.Information, Message = "[FastSharp] Completed module scan.")]
    public static partial void LogCompletedModuleScan(ILogger logger);

    [LoggerMessage(EventId = 1003, Level = LogLevel.Information, Message = "[FastSharp] Mapping module {ModuleName} at route prefix {RoutePrefix}.")]
    public static partial void LogMappingModule(ILogger logger, string moduleName, string routePrefix);

    [LoggerMessage(EventId = 1005, Level = LogLevel.Information, Message = "[FastSharp] Mapping custom endpoint {EndpointName} in module route group {RoutePrefix}.")]
    public static partial void LogMappingCustomEndpoint(ILogger logger, string endpointName, string routePrefix);

    [LoggerMessage(EventId = 3001, Level = LogLevel.Warning, Message = "Validation failed for {EntityName}.")]
    public static partial void LogValidationFailed(ILogger logger, string entityName);
}

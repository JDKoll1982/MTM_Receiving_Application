using System;
using System.Collections.Generic;
using System.Globalization;
using MTM_WinUI3_Library.Workflow_Screenshots.Services;
using Serilog.Core;
using Serilog.Events;

namespace MTM_Receiving_Application.Infrastructure.Logging;

/// <summary>
/// Forwards Serilog events to the active workflow screenshot activity log while a capture session
/// is recording. No-op when no session is active or the service is not attached yet.
/// </summary>
public sealed class ScreenshotActivitySink : ILogEventSink
{
    private static volatile IService_WorkflowScreenshotService? s_service;

    public static void Attach(IService_WorkflowScreenshotService? service)
    {
        s_service = service;
    }

    public void Emit(LogEvent logEvent)
    {
        var service = s_service;
        if (service is null)
        {
            return;
        }

        try
        {
            string? context = null;
            var properties = new Dictionary<string, object?>(StringComparer.Ordinal);
            foreach (var property in logEvent.Properties)
            {
                if (string.Equals(property.Key, "Context", StringComparison.Ordinal))
                {
                    context = property.Value is ScalarValue scalarContext
                        ? scalarContext.Value?.ToString()
                        : property.Value.ToString();
                    continue;
                }

                properties[property.Key] = property.Value is ScalarValue scalar
                    ? scalar.Value
                    : property.Value.ToString();
            }

            service.RecordAppLogEvent(
                logEvent.Level.ToString().ToUpperInvariant(),
                logEvent.RenderMessage(CultureInfo.InvariantCulture),
                context,
                properties.Count > 0 ? properties : null,
                logEvent.Exception);
        }
        catch
        {
            // Logging must never break the host application.
        }
    }
}

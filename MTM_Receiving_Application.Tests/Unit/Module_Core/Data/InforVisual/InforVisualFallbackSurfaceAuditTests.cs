using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using FluentAssertions;
using MTM_Receiving_Application.Module_Core.Data.InforVisual.Cache;

namespace MTM_Receiving_Application.Tests.Unit.Module_Core.Data.InforVisual;

public sealed class InforVisualFallbackSurfaceAuditTests
{
    private static readonly string[] s_inforVisualDaoFiles =
    [
        "Module_Core/Data/InforVisual/Dao_InforVisualConnection.cs",
        "Module_Core/Data/InforVisual/Dao_InforVisualReceiver.cs",
        "Module_Core/Data/InforVisual/Dao_InforVisualPO.cs",
        "Module_Core/Data/InforVisual/Dao_InforVisualPart.cs",
        "Module_Reconciliation/Data/Dao_ReconciliationInforVisual.cs",
    ];

    [Fact]
    public void DaoShapeKeys_ShouldEqualTheSharedMirrorCatalog_ForEveryInforVisualRead()
    {
        var repoRoot = FindRepoRoot();
        var source = string.Join(
            Environment.NewLine,
            s_inforVisualDaoFiles.Select(relative =>
                File.ReadAllText(Path.Combine(repoRoot, relative.Replace('/', Path.DirectorySeparatorChar)))
            )
        );

        var referenced = Regex
            .Matches(source, "\"(?<key>(?:receiving|reconciliation)_[a-z0-9_]+)\"")
            .Select(match => match.Groups["key"].Value)
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        referenced.Should().BeEquivalentTo(InforVisualCacheShapeCatalog.ShapeKeys);
    }

    [Fact]
    public void SqlServerConnectionCreations_ShouldExistOnlyInApprovedFiles_WhenScanningApplicationSource()
    {
        var repoRoot = FindRepoRoot();
        var counts = Directory
            .EnumerateFiles(repoRoot, "*.cs", SearchOption.AllDirectories)
            .Where(IsApplicationSource)
            .Select(path => (Path: Path.GetRelativePath(repoRoot, path).Replace('\\', '/'), Count: Regex.Matches(File.ReadAllText(path), @"new\s+SqlConnection\s*\(").Count))
            .Where(entry => entry.Count > 0)
            .ToDictionary(entry => entry.Path, entry => entry.Count, StringComparer.Ordinal);

        counts
            .Should()
            .BeEquivalentTo(
                new Dictionary<string, int>(StringComparer.Ordinal)
                {
                    ["Module_Core/Data/InforVisual/Cache/Service_InforVisualQueryGateway.cs"] = 1,
                    ["Module_Core/Data/InforVisual/Cache/Service_InforVisualConnectivityProbe.cs"] = 1,
                    ["Module_Core/Data/InforVisual/Dao_InforVisualConnection.cs"] = 2,
                }
            );
    }

    private static bool IsApplicationSource(string path)
    {
        var normalized = path.Replace('\\', '/');
        return !normalized.Contains("/bin/", StringComparison.OrdinalIgnoreCase)
            && !normalized.Contains("/obj/", StringComparison.OrdinalIgnoreCase)
            && !normalized.Contains("/MTM_Receiving_Application.Tests/", StringComparison.OrdinalIgnoreCase)
            && !normalized.Contains("/MTM_Database_Deployment/", StringComparison.OrdinalIgnoreCase)
            && !normalized.Contains("/MTM_Receiving_SpecKit_Companion_Prompt_Pack/", StringComparison.OrdinalIgnoreCase)
            && !normalized.Contains("/docs/", StringComparison.OrdinalIgnoreCase)
            && !normalized.Contains("/artifacts/", StringComparison.OrdinalIgnoreCase)
            && !normalized.Contains("/.git/", StringComparison.OrdinalIgnoreCase)
            && !normalized.Contains("/o/", StringComparison.OrdinalIgnoreCase);
    }

    private static string FindRepoRoot([CallerFilePath] string callerPath = "")
    {
        var directory = new DirectoryInfo(Path.GetDirectoryName(callerPath)!);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "MTM_Receiving_Application.csproj")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("Could not locate the repository root from the test source path.");
    }
}

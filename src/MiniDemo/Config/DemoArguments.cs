// Copyright 2026 Peaceful Studio OÜ
// SPDX-License-Identifier: Apache-2.0

namespace MiniDemo;

internal static class DemoArguments
{
    public const string RequirePqsFlag = "--require-pqs";

    private const string Usage =
        "Usage: dotnet run --project src/MiniDemo [-- --require-pqs]\n" +
        "  --require-pqs  exit 69 unless PQS reaches full projection (section 6 and the section 3 pending-holding read)";

    public static bool RequirePqs(IReadOnlyList<string> args) => args.Contains(RequirePqsFlag, StringComparer.Ordinal);

    public static string? FindProblem(IReadOnlyList<string> args)
    {
        var unknown = args.Where(argument => !string.Equals(argument, RequirePqsFlag, StringComparison.Ordinal)).ToList();
        if (unknown.Count == 0)
            return null;

        var label = unknown.Count == 1 ? "Unknown argument" : "Unknown arguments";
        return $"{label}: {string.Join(", ", unknown)}\n{Usage}";
    }
}

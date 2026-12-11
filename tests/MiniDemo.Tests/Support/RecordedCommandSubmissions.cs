// Copyright 2026 Peaceful Studio OÜ
// SPDX-License-Identifier: Apache-2.0

using Canton.Ledger.Testing;
using Daml.Runtime.Commands;

namespace MiniDemo.Tests;

internal static class RecordedCommandSubmissions
{
    public static IReadOnlyList<CommandsSubmission> CommandSubmissions(this FakeLedgerClient client) =>
        client.Submissions.OfType<RecordedSubmission.Commands>().Select(recorded => recorded.Submission).ToList();
}

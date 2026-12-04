// Copyright 2026 Peaceful Studio OÜ
// SPDX-License-Identifier: Apache-2.0

namespace MiniDemo;

internal enum PqsRequirementStage
{
    ProjectionReport,
    PendingHoldingRead,
}

internal sealed class PqsRequirementNotMetException : InvalidOperationException
{
    public PqsRequirementNotMetException(
        string message, PqsRequirementStage stage = PqsRequirementStage.ProjectionReport) : base(message)
    {
        Stage = stage;
    }

    public PqsRequirementNotMetException(
        string message, Exception innerException, PqsRequirementStage stage = PqsRequirementStage.ProjectionReport)
        : base(message, innerException)
    {
        Stage = stage;
    }

    private PqsRequirementNotMetException(
        string message, Exception innerException, PqsRequirementStage stage, PqsUnavailableReason unavailableReason)
        : base(message, innerException)
    {
        Stage = stage;
        UnavailableReason = unavailableReason;
    }

    public bool PqsWasUnavailable => UnavailableReason is not null;

    public PqsUnavailableReason? UnavailableReason { get; }

    public PqsRequirementStage Stage { get; }

    public static PqsRequirementNotMetException Unavailable(
        Exception cause, PqsRequirementStage stage = PqsRequirementStage.ProjectionReport) =>
        new(
            $"PQS was never available ({PqsAvailability.DescribeCause(cause)}).",
            cause,
            stage,
            PqsAvailability.Classify(cause) ?? PqsUnavailableReason.NotRunning);
}

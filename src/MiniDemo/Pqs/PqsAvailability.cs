// Copyright 2026 Peaceful Studio OÜ
// SPDX-License-Identifier: Apache-2.0

using System.Net.Sockets;
using Npgsql;

namespace MiniDemo;

internal enum PqsUnavailableReason
{
    NotRunning,
    Unreachable,
    Rejected,
}

internal static class PqsAvailability
{
    private static readonly string[] NotRunningSqlStates = ["3D000", "42883", "42P01"];
    private const string InvalidAuthorizationSqlStateClass = "28";

    private static readonly HashSet<SocketError> UnreachableSocketErrors =
    [
        SocketError.HostNotFound,
        SocketError.TryAgain,
        SocketError.TimedOut,
        SocketError.HostUnreachable,
        SocketError.NetworkUnreachable,
    ];

    public static bool IsPqsUnavailable(Exception exception) => Classify(exception) is not null;

    public static PqsUnavailableReason? Classify(Exception exception) =>
        ExceptionChain.Flatten(exception).Select(ReasonOf).FirstOrDefault(reason => reason is not null);

    public static bool IsConnectionRefusedAnywhere(Exception exception) =>
        ExceptionChain.Flatten(exception).Any(IsConnectionRefused);

    public static string DescribeCause(Exception cause) =>
        string.Join(' ', cause.Message.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    private static PqsUnavailableReason? ReasonOf(Exception exception) => exception switch
    {
        PostgresException postgres when NotRunningSqlStates.Contains(postgres.SqlState) => PqsUnavailableReason.NotRunning,
        PostgresException postgres when postgres.SqlState.StartsWith(InvalidAuthorizationSqlStateClass, StringComparison.Ordinal) => PqsUnavailableReason.Rejected,
        SocketException socket when socket.SocketErrorCode == SocketError.ConnectionRefused => PqsUnavailableReason.NotRunning,
        SocketException socket when UnreachableSocketErrors.Contains(socket.SocketErrorCode) => PqsUnavailableReason.Unreachable,
        TimeoutException => PqsUnavailableReason.Unreachable,
        _ => null,
    };

    private static bool IsConnectionRefused(Exception exception) =>
        exception is SocketException socket && socket.SocketErrorCode == SocketError.ConnectionRefused;
}

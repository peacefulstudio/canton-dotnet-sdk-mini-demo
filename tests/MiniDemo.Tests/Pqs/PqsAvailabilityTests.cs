// Copyright 2026 Peaceful Studio OÜ
// SPDX-License-Identifier: Apache-2.0

using System.Net.Sockets;
using AwesomeAssertions;
using Npgsql;
using Xunit;

namespace MiniDemo.Tests;

public class PqsAvailabilityTests
{
    [Fact]
    public void IsPqsUnavailable_is_true_for_a_missing_database_error()
    {
        var missingDatabase = new PostgresException("Identifier not found", "FATAL", "FATAL", "3D000");

        PqsAvailability.IsPqsUnavailable(missingDatabase).Should().BeTrue();
    }

    [Fact]
    public void IsPqsUnavailable_is_true_for_a_connection_refused_socket_error()
    {
        PqsAvailability.IsPqsUnavailable(new SocketException((int)SocketError.ConnectionRefused))
            .Should().BeTrue();
    }

    [Theory]
    [InlineData("42883")]
    [InlineData("42P01")]
    public void IsPqsUnavailable_is_true_for_a_database_scribe_never_initialised(string sqlState)
    {
        var uninitialised = new PostgresException("relation or function missing", "ERROR", "ERROR", sqlState);

        PqsAvailability.IsPqsUnavailable(uninitialised).Should().BeTrue();
    }

    [Fact]
    public void IsPqsUnavailable_is_true_for_a_wrapped_undefined_function_error()
    {
        var undefined = new PostgresException("function active(text) does not exist", "ERROR", "ERROR", "42883");

        PqsAvailability.IsPqsUnavailable(new InvalidOperationException("outer", undefined)).Should().BeTrue();
    }

    [Fact]
    public void IsPqsUnavailable_is_false_for_an_unrelated_postgres_error()
    {
        var uniqueViolation = new PostgresException("duplicate key value", "ERROR", "ERROR", "23505");

        PqsAvailability.IsPqsUnavailable(uniqueViolation).Should().BeFalse();
    }

    [Fact]
    public void IsPqsUnavailable_is_false_for_an_unrelated_socket_error()
    {
        PqsAvailability.IsPqsUnavailable(new SocketException((int)SocketError.MessageSize)).Should().BeFalse();
    }

    [Theory]
    [InlineData("3D000")]
    [InlineData("42883")]
    [InlineData("42P01")]
    public void Classify_reports_a_database_scribe_never_set_up_as_not_running(string sqlState)
    {
        var missing = new PostgresException("missing", "ERROR", "ERROR", sqlState);

        PqsAvailability.Classify(missing).Should().Be(PqsUnavailableReason.NotRunning);
    }

    [Fact]
    public void Classify_reports_a_refused_connection_as_not_running()
    {
        var refused = new NpgsqlException(
            "Failed to connect to 127.0.0.1:1", new SocketException((int)SocketError.ConnectionRefused));

        PqsAvailability.Classify(refused).Should().Be(PqsUnavailableReason.NotRunning);
    }

    [Theory]
    [InlineData(SocketError.HostNotFound)]
    [InlineData(SocketError.TryAgain)]
    [InlineData(SocketError.TimedOut)]
    [InlineData(SocketError.HostUnreachable)]
    [InlineData(SocketError.NetworkUnreachable)]
    public void Classify_reports_a_host_that_cannot_be_reached_as_unreachable(SocketError socketError)
    {
        var failure = new NpgsqlException("Name or service not known", new SocketException((int)socketError));

        PqsAvailability.Classify(failure).Should().Be(PqsUnavailableReason.Unreachable);
    }

    [Fact]
    public void Classify_reports_a_connect_timeout_as_unreachable()
    {
        var timedOut = new NpgsqlException(
            "Failed to connect to 10.255.255.1:5432", new TimeoutException("Timeout during connection attempt"));

        PqsAvailability.Classify(timedOut).Should().Be(PqsUnavailableReason.Unreachable);
    }

    [Theory]
    [InlineData("28P01")]
    [InlineData("28000")]
    public void Classify_reports_a_rejected_login_as_rejected(string sqlState)
    {
        var rejected = new PostgresException("password authentication failed for user \"cnadmin\"", "FATAL", "FATAL", sqlState);

        PqsAvailability.Classify(new InvalidOperationException("outer", rejected)).Should().Be(PqsUnavailableReason.Rejected);
    }

    [Fact]
    public void Classify_is_null_for_an_unrelated_exception()
    {
        PqsAvailability.Classify(new InvalidOperationException("boom")).Should().BeNull();
    }

    [Fact]
    public void Unavailable_requirement_failure_carries_rejected_for_a_refused_login()
    {
        var wrongPassword = new PostgresException("password authentication failed", "FATAL", "FATAL", "28P01");

        PqsRequirementNotMetException.Unavailable(wrongPassword).UnavailableReason.Should().Be(PqsUnavailableReason.Rejected);
    }

    [Fact]
    public void Unavailable_requirement_failure_falls_back_to_not_running_for_an_unclassified_cause()
    {
        PqsRequirementNotMetException.Unavailable(new InvalidOperationException("boom"))
            .UnavailableReason.Should().Be(PqsUnavailableReason.NotRunning);
    }

    [Fact]
    public void Unavailable_requirement_failure_message_stays_on_one_line()
    {
        var cause = new InvalidOperationException("function active(text) does not exist\n\nPOSITION: 34");

        PqsRequirementNotMetException.Unavailable(cause).Message
            .Should().Be("PQS was never available (function active(text) does not exist POSITION: 34).");
    }
}

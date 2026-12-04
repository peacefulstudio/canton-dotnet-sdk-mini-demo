// Copyright 2026 Peaceful Studio OÜ
// SPDX-License-Identifier: Apache-2.0

using System.Net.Sockets;
using AwesomeAssertions;
using Daml.Ledger.Abstractions;
using Npgsql;
using Xunit;

namespace MiniDemo.Tests;

public class DemoExitCodeTests
{
    [Fact]
    public async Task ForRunAsync_returns_Ok_and_stays_quiet_when_the_run_completes()
    {
        var error = new StringWriter();

        var exitCode = await DemoExitCode.ForRunAsync(_ => Task.CompletedTask, error, CancellationToken.None);

        exitCode.Should().Be(0);
        error.ToString().Should().BeEmpty();
    }

    [Fact]
    public async Task ForRunAsync_returns_Interrupted_and_writes_the_notice_when_the_user_cancels()
    {
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();
        var error = new StringWriter();

        var exitCode = await DemoExitCode.ForRunAsync(
            ct => Task.FromException(new OperationCanceledException(ct)), error, cts.Token);

        exitCode.Should().Be(130);
        error.ToString().Should().Contain("cancelled");
    }

    [Fact]
    public async Task ForRunAsync_returns_Failed_and_writes_the_help_when_localnet_is_unreachable()
    {
        var error = new StringWriter();

        var exitCode = await DemoExitCode.ForRunAsync(
            _ => Task.FromException(
                new LedgerOperationException("CreateAssetAsync failed", GrpcStatus.Unavailable, category: null)),
            error,
            CancellationToken.None);

        exitCode.Should().Be(1);
        error.ToString().Should().Contain("Canton LocalNet is not reachable");
    }

    [Fact]
    public async Task ForRunAsync_returns_Unresponsive_when_a_grpc_call_exceeds_its_deadline()
    {
        var error = new StringWriter();

        var exitCode = await DemoExitCode.ForRunAsync(
            _ => Task.FromException(
                new Daml.Ledger.Abstractions.LedgerOperationException("deadline exceeded", GrpcStatus.DeadlineExceeded, category: null)),
            error,
            CancellationToken.None);

        exitCode.Should().Be(75);
        error.ToString().Should().Contain("did not respond");
    }

    [Fact]
    public async Task ForRunAsync_reports_a_canton_request_timeout_as_a_ledger_failure_with_an_unknown_command_state()
    {
        var error = new StringWriter();

        var exitCode = await DemoExitCode.ForRunAsync(
            _ => Task.FromException(
                new LedgerOperationException(
                    "propose: Daml error [DeadlineExceededRequestStateUnknown/REQUEST_TIME_OUT]: the request timed out",
                    GrpcStatus.DeadlineExceeded,
                    CommitState.Unknown,
                    Daml.Runtime.Outcomes.DamlErrorCategory.DeadlineExceededRequestStateUnknown,
                    "REQUEST_TIME_OUT",
                    new Dictionary<string, string>(),
                    innerException: null)),
            error,
            CancellationToken.None);

        exitCode.Should().Be(1);
        error.ToString().Should().Contain("code       REQUEST_TIME_OUT (DeadlineExceededRequestStateUnknown)");
        error.ToString().Should().Contain("state      unknown: the command may have committed; look its command id up before resubmitting");
        error.ToString().Should().NotContain("did not respond");
    }

    [Fact]
    public async Task ForRunAsync_returns_Unresponsive_and_writes_the_help_when_localnet_hangs()
    {
        var error = new StringWriter();

        var exitCode = await DemoExitCode.ForRunAsync(
            _ => Task.FromException(
                new TaskCanceledException("the request timed out", new TimeoutException("HttpClient timeout"))),
            error,
            CancellationToken.None);

        exitCode.Should().Be(75);
        error.ToString().Should().Contain("did not respond");
    }

    [Fact]
    public async Task ForRunAsync_returns_Failed_and_writes_the_report_for_an_unclassified_ledger_operation_failure()
    {
        var error = new StringWriter();

        var exitCode = await DemoExitCode.ForRunAsync(
            _ => Task.FromException(
                new LedgerOperationException("ACS snapshot stream failed (status 13): internal error", GrpcStatus.Internal, category: null)),
            error,
            CancellationToken.None);

        exitCode.Should().Be(1);
        error.ToString().Should().Contain("\u2717 Ledger operation failed");
        error.ToString().Should().Contain("status     Internal");
        error.ToString().Should().NotContain("Canton LocalNet is not reachable");
        error.ToString().Should().NotContain("did not respond");
    }

    [Fact]
    public async Task ForRunAsync_returns_Failed_and_names_the_code_without_a_reachability_claim_for_a_daml_rejection()
    {
        var error = new StringWriter();

        var exitCode = await DemoExitCode.ForRunAsync(
            _ => Task.FromException(
                new LedgerOperationException(
                    "propose: Daml error [InvalidGivenCurrentSystemStateOther/DAML_FAILURE]: " +
                    "DAML_FAILURE(9,21d28f9a): Interpretation error: User failure: Foo (error category 9): holdings too small",
                    Daml.Runtime.Outcomes.DamlErrorCategory.InvalidGivenCurrentSystemStateOther,
                    "DAML_FAILURE",
                    new Dictionary<string, string>())),
            error,
            CancellationToken.None);

        exitCode.Should().Be(1);
        error.ToString().Should().Contain("code       DAML_FAILURE (InvalidGivenCurrentSystemStateOther)");
        error.ToString().Should().Contain("message    holdings too small");
        error.ToString().Should().NotContain("reachability");
    }

    [Fact]
    public async Task ForRunAsync_names_the_step_the_run_had_entered_when_a_ledger_operation_fails()
    {
        var error = new StringWriter();
        var progress = new DemoProgress();

        var exitCode = await DemoExitCode.ForRunAsync(
            _ =>
            {
                progress.Enter("accept", "REST");
                return Task.FromException(
                    new LedgerOperationException(
                        "TransferInstruction.TransferInstruction_Accept: Daml error [InvalidGivenCurrentSystemStateOther/CONTRACT_NOT_FOUND]: gone",
                        Daml.Runtime.Outcomes.DamlErrorCategory.InvalidGivenCurrentSystemStateOther,
                        "CONTRACT_NOT_FOUND",
                        new Dictionary<string, string>()));
            },
            error,
            CancellationToken.None,
            progress);

        exitCode.Should().Be(1);
        error.ToString().Should().Contain("\u2717 accept failed over REST: TransferInstruction.TransferInstruction_Accept");
    }

    [Theory]
    [InlineData("None")]
    [InlineData("Many")]
    [InlineData("CommittedUndecodable")]
    public async Task ForRunAsync_returns_VerificationFailed_and_warns_against_resubmitting_when_the_command_committed(string outcome)
    {
        var error = new StringWriter();
        var committed = outcome switch
        {
            "None" => LedgerOperationException.CommittedWithoutDetail("mint: the command committed but returned no Asset"),
            "Many" => LedgerOperationException.CommittedWithoutDetail("mint: the command committed but returned 2 Assets"),
            _ => new LedgerOperationException(
                "mint: the command committed but its result could not be decoded", "update-1220ab",
                new FormatException("unexpected field")),
        };

        var exitCode = await DemoExitCode.ForRunAsync(_ => Task.FromException(committed), error, CancellationToken.None);

        exitCode.Should().Be(65);
        error.ToString().Should().Contain("state      committed: do not resubmit this command");
        error.ToString().Should().NotContain("The ledger answered but did not complete the operation");
    }

    [Fact]
    public async Task ForRunAsync_returns_VerificationFailed_and_writes_the_report_when_the_demo_check_fails()
    {
        var error = new StringWriter();

        var exitCode = await DemoExitCode.ForRunAsync(
            _ => Task.FromException(
                new DemoVerificationException("Cross-transport check failed: the Asset 00ab is not visible over REST.")),
            error,
            CancellationToken.None);

        exitCode.Should().Be(65);
        error.ToString().Should().Contain("Demo verification failed");
    }

    [Fact]
    public async Task ForRunAsync_returns_69_and_writes_the_report_when_require_pqs_is_not_met()
    {
        var error = new StringWriter();

        var exitCode = await DemoExitCode.ForRunAsync(
            _ => Task.FromException(
                new PqsRequirementNotMetException(
                    "PQS projected 1 of 2 Asset contract(s) and 0 of 2 IHolding view(s) within 120s.")),
            error,
            CancellationToken.None);

        exitCode.Should().Be(69);
        error.ToString().Should().Contain("--require-pqs was set");
        error.ToString().Should().Contain("PQS projected 1 of 2 Asset contract(s)");
    }

    [Fact]
    public async Task ForRunAsync_returns_69_when_the_pqs_requirement_wraps_a_connection_refused_socket_exception()
    {
        var error = new StringWriter();
        var connectionRefused = new SocketException((int)SocketError.ConnectionRefused);

        var exitCode = await DemoExitCode.ForRunAsync(
            _ => Task.FromException(
                PqsRequirementNotMetException.Unavailable(connectionRefused)),
            error,
            CancellationToken.None);

        exitCode.Should().Be(69);
        error.ToString().Should().Contain("--require-pqs was set, but PQS is not available");
        error.ToString().Should().NotContain("did not reach full projection");
        error.ToString().Should().NotContain("Canton LocalNet is not reachable");
    }

    [Fact]
    public async Task ForRunAsync_names_an_incomplete_projection_in_the_header_when_pqs_was_reachable()
    {
        var error = new StringWriter();

        await DemoExitCode.ForRunAsync(
            _ => Task.FromException(new PqsRequirementNotMetException("PQS projected 1 of 2 Asset contract(s).")),
            error,
            CancellationToken.None);

        error.ToString().Should().Contain("did not reach full projection within the bounded wait");
        error.ToString().Should().NotContain("is not available");
    }

    [Fact]
    public async Task ForRunAsync_says_the_run_stopped_in_section_3_with_the_proposal_pending_for_a_pending_holding_failure()
    {
        var error = new StringWriter();

        var exitCode = await DemoExitCode.ForRunAsync(
            _ => Task.FromException(
                new PqsRequirementNotMetException(
                    "PQS did not project the locked holding 00ab within 120s.", PqsRequirementStage.PendingHoldingRead)),
            error,
            CancellationToken.None);

        exitCode.Should().Be(69);
        error.ToString().Should().Contain("stopped in section 3");
        error.ToString().Should().Contain("left pending");
        error.ToString().Should().NotContain("Sections 1-5 already passed");
    }

    [Fact]
    public async Task ForRunAsync_names_the_slots_make_up_starts_pqs_for_when_require_pqs_finds_it_unavailable()
    {
        var error = new StringWriter();

        await DemoExitCode.ForRunAsync(
            _ => Task.FromException(PqsRequirementNotMetException.Unavailable(new SocketException((int)SocketError.ConnectionRefused))),
            error,
            CancellationToken.None);

        error.ToString().Should().Contain(
            "`make up PQS=true` in canton-localnet starts it for a-validator-1, b-validator-1 and c-validator-1; " +
            "`make up PQS_SLOTS=sv` starts it for sv-validator-1");
    }

    [Fact]
    public async Task ForRunAsync_points_at_the_pqs_host_and_port_when_require_pqs_could_not_reach_postgres()
    {
        var error = new StringWriter();
        var hostNotFound = new NpgsqlException("Name or service not known", new SocketException((int)SocketError.HostNotFound));

        var exitCode = await DemoExitCode.ForRunAsync(
            _ => Task.FromException(PqsRequirementNotMetException.Unavailable(hostNotFound)),
            error,
            CancellationToken.None);

        exitCode.Should().Be(69);
        error.ToString().Should().Contain("--require-pqs was set, but PQS is not available.");
        error.ToString().Should().Contain("check the Host and Port of CANTON_LOCALNET_<SLOT>_PQS_CONNECTION_STRING");
        error.ToString().Should().NotContain("make up PQS=true");
        error.ToString().Should().NotContain("lagging");
        error.ToString().Should().NotContain("Canton LocalNet is not reachable");
    }

    [Fact]
    public async Task ForRunAsync_points_at_the_pqs_credentials_when_require_pqs_was_refused_the_login()
    {
        var error = new StringWriter();
        var wrongPassword = new PostgresException("password authentication failed for user \"cnadmin\"", "FATAL", "FATAL", "28P01");

        var exitCode = await DemoExitCode.ForRunAsync(
            _ => Task.FromException(PqsRequirementNotMetException.Unavailable(wrongPassword)),
            error,
            CancellationToken.None);

        exitCode.Should().Be(69);
        error.ToString().Should().Contain("--require-pqs was set, but PQS is not available.");
        error.ToString().Should().Contain("check the Username and Password in CANTON_LOCALNET_<SLOT>_PQS_CONNECTION_STRING");
        error.ToString().Should().NotContain("make up PQS=true");
        error.ToString().Should().NotContain("lagging");
    }

    [Fact]
    public async Task ForRunAsync_says_sections_1_to_5_passed_for_a_projection_report_failure()
    {
        var error = new StringWriter();

        await DemoExitCode.ForRunAsync(
            _ => Task.FromException(PqsRequirementNotMetException.Unavailable(new SocketException((int)SocketError.ConnectionRefused))),
            error,
            CancellationToken.None);

        error.ToString().Should().Contain("Sections 1-5 already passed");
        error.ToString().Should().NotContain("section 3");
    }

    [Fact]
    public void ConfigurationInvalid_is_the_sysexits_EX_CONFIG_code()
    {
        DemoExitCode.ConfigurationInvalid.Should().Be(78);
    }

    [Fact]
    public async Task ForRunAsync_returns_69_when_the_pqs_requirement_wraps_an_inner_timeout_exception()
    {
        var error = new StringWriter();
        var timedOut = new TimeoutException("Timeout during reading attempt");
        var connectionFailure = new InvalidOperationException("Exception while reading from stream", timedOut);

        var exitCode = await DemoExitCode.ForRunAsync(
            _ => Task.FromException(
                PqsRequirementNotMetException.Unavailable(connectionFailure)),
            error,
            CancellationToken.None);

        exitCode.Should().Be(69);
        error.ToString().Should().Contain("--require-pqs was set");
        error.ToString().Should().NotContain("did not respond");
    }

    [Fact]
    public async Task ForRunAsync_keeps_the_verification_message_in_the_report()
    {
        var error = new StringWriter();

        await DemoExitCode.ForRunAsync(
            _ => Task.FromException(
                new DemoVerificationException("ACS round-trip check failed: transferred Asset 00cd was not found.")),
            error,
            CancellationToken.None);

        error.ToString().Should().Contain("ACS round-trip check failed: transferred Asset 00cd was not found.");
    }

    [Fact]
    public async Task ForRunAsync_reports_a_verification_failure_that_mentions_a_connection_as_VerificationFailed()
    {
        var error = new StringWriter();

        var exitCode = await DemoExitCode.ForRunAsync(
            _ => Task.FromException(
                new DemoVerificationException(
                    "ACS snapshot stream failed (status 14): the connection to localhost:11901 timed out.")),
            error,
            CancellationToken.None);

        exitCode.Should().Be(65);
        error.ToString().Should().NotContain("Canton LocalNet is not reachable");
        error.ToString().Should().NotContain("did not respond");
    }

    [Fact]
    public async Task ForRunAsync_propagates_a_cancellation_the_user_did_not_ask_for()
    {
        var error = new StringWriter();

        var act = async () => await DemoExitCode.ForRunAsync(
            _ => Task.FromException(new OperationCanceledException("an internal deadline expired")),
            error,
            CancellationToken.None);

        await act.Should().ThrowAsync<OperationCanceledException>();
        error.ToString().Should().BeEmpty();
    }

    [Fact]
    public async Task ForRunAsync_propagates_an_unrecognised_failure()
    {
        var error = new StringWriter();

        var act = async () => await DemoExitCode.ForRunAsync(
            _ => Task.FromException(new InvalidOperationException("something else went wrong")),
            error,
            CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>();
        error.ToString().Should().BeEmpty();
    }
}

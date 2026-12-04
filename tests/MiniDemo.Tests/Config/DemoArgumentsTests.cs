// Copyright 2026 Peaceful Studio OÜ
// SPDX-License-Identifier: Apache-2.0

using AwesomeAssertions;
using Xunit;

namespace MiniDemo.Tests;

public class DemoArgumentsTests
{
    [Fact]
    public void FindProblem_accepts_no_arguments()
    {
        DemoArguments.FindProblem([]).Should().BeNull();
    }

    [Fact]
    public void FindProblem_accepts_require_pqs()
    {
        DemoArguments.FindProblem(["--require-pqs"]).Should().BeNull();
    }

    [Theory]
    [InlineData("--require-pq")]
    [InlineData("--require-pqs=true")]
    [InlineData("--Require-PQS")]
    [InlineData("require-pqs")]
    public void FindProblem_names_an_unknown_argument_and_prints_the_usage(string argument)
    {
        var problem = DemoArguments.FindProblem([argument]);

        problem.Should().Contain($"Unknown argument: {argument}");
        problem.Should().Contain("Usage: dotnet run --project src/MiniDemo [-- --require-pqs]");
    }

    [Fact]
    public void FindProblem_names_every_unknown_argument_even_beside_a_known_one()
    {
        var problem = DemoArguments.FindProblem(["--require-pqs", "--bogus", "-v"]);

        problem.Should().Contain("Unknown arguments: --bogus, -v");
    }

    [Fact]
    public void RequirePqs_is_false_without_the_flag()
    {
        DemoArguments.RequirePqs([]).Should().BeFalse();
    }

    [Fact]
    public void RequirePqs_is_true_with_the_flag()
    {
        DemoArguments.RequirePqs(["--require-pqs"]).Should().BeTrue();
    }
}

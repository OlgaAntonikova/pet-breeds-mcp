using Microsoft.Extensions.Logging;
using PetBreedsMcp.Server;

namespace PetBreedsMcp.Tests.Server;

public sealed class ServerRunnerTests
{
    [Fact]
    public async Task OPS_LOG_4_a_failure_nobody_caught_is_logged_with_its_stack_and_ends_with_code_1()
    {
        var logger = new RecordingLogger();
        var failure = new InvalidOperationException("broken");

        var exitCode = await ServerRunner.RunAsync(() => throw failure, logger);

        exitCode.ShouldBe(1);
        var record = logger.Records.ShouldHaveSingleItem();
        record.Level.ShouldBe(LogLevel.Critical);
        record.Exception.ShouldBeSameAs(failure);
    }

    [Fact]
    public async Task A_run_that_ends_by_itself_ends_with_code_0_and_logs_no_failure()
    {
        var logger = new RecordingLogger();

        var exitCode = await ServerRunner.RunAsync(() => Task.CompletedTask, logger);

        exitCode.ShouldBe(0);
        logger.Records.ShouldBeEmpty();
    }
}

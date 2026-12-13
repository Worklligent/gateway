using Xunit;

public class CiFailureTests
{
    [Fact]
    public void DeliberateFailure_ShouldBlockMerge()
    {
        Assert.Fail("Deliberate failure to verify CI");
    }
}

using LightroomMcp.Controller;
using LightroomMcp.Safety;
using WinGuiMcp.Common;

namespace LightroomMcp.Tests;

public sealed class WriteGuardTests
{
    private static readonly WriteRequest Ok = new(Confirmed: true, ExpectedPhoto: "DSC_8750");

    private static WriteGuard NewGuard() => new(() => []);

    private static void AssertBlocked(WriteGuard guard) =>
        Assert.Equal(LrErrorCodes.ReadbackRequired,
            Assert.Throws<ToolException>(() => guard.Check(Ok, "DSC_8750.dng")).Error.Code);

    [Fact]
    public void ReadOfAnotherSlider_DoesNotLiftTheBlock()
    {
        var guard = NewGuard();
        guard.MarkOutcomeUnknown("setValue Exposure2012=0.3 got Timeout", ["Exposure2012"]);

        guard.MarkReadback(["Shadows2012"]);
        AssertBlocked(guard);
        guard.MarkReadback([]);
        AssertBlocked(guard);

        guard.MarkReadback(["Exposure2012"]);
        Assert.Null(guard.NeedsReadbackReason);
        guard.Check(Ok, "DSC_8750.dng");
    }

    [Fact]
    public void EveryPendingSlider_MustReadBack()
    {
        var guard = NewGuard();
        guard.MarkOutcomeUnknown("first", ["Exposure2012"]);
        guard.MarkOutcomeUnknown("second", ["Contrast2012"]);
        Assert.Equal(["Contrast2012", "Exposure2012"], guard.PendingReadback);

        guard.MarkReadback(["Exposure2012"]);
        AssertBlocked(guard);
        guard.MarkReadback(["Contrast2012"]);
        guard.Check(Ok, "DSC_8750.dng");
    }

    [Fact]
    public void UnnamedWrite_IsClearedByAnyRead_ButNotByAnEmptyOne()
    {
        var guard = NewGuard();
        guard.MarkOutcomeUnknown("resetAllDevelopAdjustments got Timeout");

        guard.MarkReadback([]);
        AssertBlocked(guard);
        guard.MarkReadback(["Shadows2012"]);
        guard.Check(Ok, "DSC_8750.dng");
    }

    [Fact]
    public void BlockedError_NamesThePendingSliders()
    {
        var guard = NewGuard();
        guard.MarkOutcomeUnknown("setValue got Timeout", ["Exposure2012"]);
        var ex = Assert.Throws<ToolException>(() => guard.Check(Ok, "DSC_8750.dng"));
        Assert.Contains("lr_get_values for Exposure2012", ex.Error.Message);
        Assert.Equal(["Exposure2012"], Assert.IsAssignableFrom<IEnumerable<string>>(ex.Error.Details!["pending"]));
    }
}

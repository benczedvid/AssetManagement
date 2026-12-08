using AssetManagement.Domain.Entities.Mdm;

namespace AssetManagement.Tests.Domain.Mdm;

[TestClass]
public sealed class MdmSynchronizationStateTests
{
    private static readonly DateTime Now = new(2026, 12, 8, 10, 0, 0, DateTimeKind.Utc);

    [TestMethod]
    public void RegisterFailure_Should_Keep_The_Last_Successful_Run()
    {
        var state = MdmSynchronizationState.Create(" Intune ");
        state.RegisterSuccess(Now, "Teszt Elek", 10, 8, 1, 2);

        state.RegisterFailure(Now.AddDays(1), null, "A(z) Intune nem érhető el.");

        Assert.AreEqual("Intune", state.Provider);
        Assert.IsFalse(state.LastRunSucceeded);
        Assert.AreEqual(Now.AddDays(1), state.LastRunAtUtc);
        Assert.AreEqual(Now, state.LastSuccessfulRunAtUtc);
        Assert.IsNull(state.LastRunStartedBy);
        Assert.AreEqual(10, state.DeviceCount);
        Assert.AreEqual("A(z) Intune nem érhető el.", state.LastErrorMessage);
    }

    [TestMethod]
    public void RegisterSuccess_Should_Clear_The_Previous_Error()
    {
        var state = MdmSynchronizationState.Create("Intune");
        state.RegisterFailure(Now, "Teszt Elek", "hiba");

        state.RegisterSuccess(Now.AddHours(1), "  ", 1, 1, 0, 0);

        Assert.IsTrue(state.LastRunSucceeded);
        Assert.IsNull(state.LastErrorMessage);
        Assert.IsNull(state.LastRunStartedBy);
        Assert.AreEqual(Now.AddHours(1), state.LastSuccessfulRunAtUtc);
    }

    [TestMethod]
    public void Times_Must_Be_Utc()
    {
        var state = MdmSynchronizationState.Create("Intune");

        Assert.ThrowsExactly<ArgumentException>(() =>
            state.RegisterSuccess(DateTime.SpecifyKind(Now, DateTimeKind.Local), null, 0, 0, 0, 0));
    }

    [TestMethod]
    public void The_Error_Message_Should_Be_Truncated()
    {
        var state = MdmSynchronizationState.Create("Intune");

        state.RegisterFailure(Now, null, new string('x', 2000));

        Assert.HasCount(MdmSynchronizationState.MaximumMessageLength, state.LastErrorMessage!);
    }
}

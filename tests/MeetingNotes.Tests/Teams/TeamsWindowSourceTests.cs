using MeetingNotes.Platform.Teams;

namespace MeetingNotes.Tests.Teams;

[TestClass]
public sealed class TeamsWindowSourceTests
{
    [TestMethod]
    public void ReadingDoesNotNeedTheThreadThatCreatedTheSource()
    {
        TeamsWindowSource? source = null;
        var created = new ManualResetEventSlim();
        var done = new ManualResetEventSlim();

        // An STA thread without message pump, like the UI thread that is busy: any call marshalled back to it would hang.
        var sta = new Thread(() =>
        {
            source = new TeamsWindowSource();
            created.Set();
            done.Wait();
        });
        sta.SetApartmentState(ApartmentState.STA);
        sta.Start();
        created.Wait();

        var read = Task.Run(() => source!.ReadWindows([]));
        var finished = read.Wait(TimeSpan.FromSeconds(10));
        done.Set();
        sta.Join();

        Assert.IsTrue(finished);
        Assert.AreEqual(0, read.Result.Count);
    }
}

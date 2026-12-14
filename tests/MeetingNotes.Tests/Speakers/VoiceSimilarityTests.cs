using MeetingNotes.Core.Speakers;

namespace MeetingNotes.Tests.Speakers;

[TestClass]
public sealed class VoiceSimilarityTests
{
    [TestMethod]
    public void SameDirectionIsOne() => Assert.AreEqual(1, VoiceSimilarity.Cosine([3, 4], [6, 8]), 1e-9);

    [TestMethod]
    public void PerpendicularIsZero() => Assert.AreEqual(0, VoiceSimilarity.Cosine([3, 4], [-4, 3]), 1e-9);

    [TestMethod]
    public void OppositeIsMinusOne() => Assert.AreEqual(-1, VoiceSimilarity.Cosine([3, 4], [-3, -4]), 1e-9);
}

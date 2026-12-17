using NUnit.Framework;

public class LethalCatalogTests
{
    [Test]
    public void Ids_RoundTrip()
    {
        LethalKind[] kinds =
        {
            LethalKind.FragGrenade,
            LethalKind.Semtex,
            LethalKind.ThrowingKnife,
            LethalKind.Claymore
        };
        for (int i = 0; i < kinds.Length; i++)
        {
            Assert.IsTrue(LethalCatalog.TryParseId(LethalCatalog.Id(kinds[i]), out LethalKind parsed));
            Assert.AreEqual(kinds[i], parsed);
        }
    }

    [Test]
    public void Claymore_IsPlacedNotThrown()
    {
        Assert.AreEqual(0f, LethalCatalog.FuseSeconds(LethalKind.Claymore));
        Assert.Greater(LethalCatalog.BlastRadius(LethalKind.Claymore), 0f);
        Assert.IsFalse(LethalCatalog.SticksOnImpact(LethalKind.Claymore));
        Assert.IsTrue(LethalCatalog.SticksOnImpact(LethalKind.Semtex));
    }
}

using System;
using System.Collections.Generic;
using NUnit.Framework;

public class HuntGamertagTests
{
    [Test]
    public void Pick_NeverReturnsAlphaBravoHunterLabels()
    {
        var rng = new System.Random(42);
        var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < 20; i++)
        {
            string name = HuntGamertags.Pick(rng, used);
            Assert.IsFalse(name.StartsWith("Alpha ", StringComparison.OrdinalIgnoreCase));
            Assert.IsFalse(name.StartsWith("Bravo ", StringComparison.OrdinalIgnoreCase));
            Assert.IsFalse(name.StartsWith("Hunter ", StringComparison.OrdinalIgnoreCase));
            Assert.IsNotEmpty(name);
        }

        Assert.AreEqual(20, used.Count);
    }
}

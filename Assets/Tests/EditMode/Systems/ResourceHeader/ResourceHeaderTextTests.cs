using NUnit.Framework;
using KingdomRuler.Systems.ResourceHeader;

namespace KingdomRuler.Tests.EditMode.Systems.ResourceHeader
{
    /// <summary>Every text the header builds in code exists in the real String Table.</summary>
    public sealed class ResourceHeaderTextTests
    {
        [Test]
        public void EveryTextBuiltInCode_ExistsInEveryLocale()
        {
            var text = new LocalizationCheck(ResourceHeaderUIText.StringTable);
            foreach (var key in ResourceHeaderUIText.AllKeys) text.Require(key);
            text.Report();
        }
    }
}

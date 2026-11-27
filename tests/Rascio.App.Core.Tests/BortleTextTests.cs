using Rascio.App.Core.Formatting;

namespace Rascio.App.Core.Tests;

public class BortleTextTests
{
    [Fact]
    public void Offers_all_nine_classes_with_a_description()
    {
        Assert.Equal(9, BortleText.Options.Count);
        Assert.Equal("1 – Perfekt dunkel", BortleText.Options[0].Label);
        Assert.Equal("9 – Innenstadt", BortleText.Options[8].Label);
    }
}

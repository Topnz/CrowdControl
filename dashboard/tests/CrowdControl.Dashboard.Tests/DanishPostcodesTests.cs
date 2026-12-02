using CrowdControl.Dashboard.Core.State;

namespace CrowdControl.Dashboard.Tests;

/// <summary>The town and postcode search on Create Event's map (data from GeoNames).</summary>
public class DanishPostcodesTests
{
    [Theory]
    [InlineData("8000 Aarhus C")]
    [InlineData("  8000 aarhus c ")]
    [InlineData("8000")]
    [InlineData("Aarhus C")]
    public void Find_ByLabelPostcodeOrTown(string text)
    {
        Postcode? found = DanishPostcodes.Find(text);

        Assert.NotNull(found);
        Assert.Equal("8000", found.Code);
        Assert.Equal("Aarhus C", found.Town);
    }

    [Theory]
    [InlineData("")]
    [InlineData("Aar")]
    [InlineData("0800")]
    [InlineData("Atlantis")]
    public void Find_NoExactMatchOrNotAPlace_GivesNull(string text)
    {
        Assert.Null(DanishPostcodes.Find(text));
    }

    // Business and parcel postcodes below 1000 are left out; everything else lies in Denmark
    [Fact]
    public void All_AreFourDigitPostcodesFrom1000_InsideDenmark()
    {
        Assert.True(DanishPostcodes.All.Count > 1000);
        Assert.All(DanishPostcodes.All, postcode =>
        {
            Assert.Matches("^[1-9][0-9]{3}$", postcode.Code);
            Assert.InRange(postcode.Latitude, 54.5, 57.8);
            Assert.InRange(postcode.Longitude, 8.0, 15.2);
        });
        Assert.Equal(DanishPostcodes.All.Count, DanishPostcodes.All.Select(postcode => postcode.Code).Distinct().Count());
    }

    [Fact]
    public void All_HasDanishLetters()
    {
        Assert.Contains(DanishPostcodes.All, postcode => postcode.Label == "3700 Rønne");
    }
}

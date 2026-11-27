using Rascio.Domain.Geo;

namespace Rascio.Domain.Tests.Geo;

public class GridCellTests
{
    [Fact]
    public void Rounds_coordinates_to_a_tenth_of_a_degree()
    {
        var cell = GridCell.From(latitude: 51.3397, longitude: 12.3731);

        Assert.Equal(51.3, cell.Latitude, 6);
        Assert.Equal(12.4, cell.Longitude, 6);
    }

    [Fact]
    public void Rounds_negative_coordinates_correctly()
    {
        var cell = GridCell.From(latitude: -33.868, longitude: -151.209);

        Assert.Equal(-33.9, cell.Latitude, 6);
        Assert.Equal(-151.2, cell.Longitude, 6);
    }

    [Fact]
    public void Nearby_points_share_one_cell()
    {
        Assert.Equal(GridCell.From(51.31, 12.36), GridCell.From(51.34, 12.44));
    }

    [Fact]
    public void Key_is_culture_independent()
    {
        Assert.Equal("51.3_12.4", GridCell.From(51.3397, 12.3731).Key);
    }

    [Theory]
    [InlineData(90.1, 0.0)]
    [InlineData(-90.1, 0.0)]
    [InlineData(0.0, 180.1)]
    [InlineData(0.0, -180.1)]
    public void Rejects_coordinates_outside_the_globe(double latitude, double longitude)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => GridCell.From(latitude, longitude));
    }
}

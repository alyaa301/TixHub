using TixHub.Modules.Catalog.Domain;

namespace TixHub.Modules.Catalog.UnitTests.Domain;

public class SeatLocationTests
{
    [Fact]
    public void Two_locations_with_the_same_values_are_equal()
    {
        var first = new SeatLocation("A", "1", 5);
        var second = new SeatLocation("A", "1", 5);

        Assert.Equal(first, second);
        Assert.True(first == second);
        Assert.False(ReferenceEquals(first, second));
    }

    [Fact]
    public void A_hash_set_keeps_only_one_copy_of_equal_locations()
    {
        var locations = new HashSet<SeatLocation>();

        Assert.True(locations.Add(new SeatLocation("A", "1", 5)));
        Assert.False(locations.Add(new SeatLocation("A", "1", 5)));
    }
}
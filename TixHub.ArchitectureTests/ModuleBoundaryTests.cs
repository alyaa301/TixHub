using System.Reflection;
using TixHub.Modules.Booking;
using TixHub.Modules.Booking.Contracts;
using TixHub.Modules.Catalog;
using TixHub.Modules.Catalog.Contracts;
using TixHub.Modules.Identity;
using TixHub.Modules.Identity.Contracts;

namespace TixHub.ArchitectureTests;

public class ModuleBoundaryTests
{
    private static readonly Assembly Catalog = typeof(CatalogModule).Assembly;
    private static readonly Assembly Identity = typeof(IdentityModule).Assembly;
    private static readonly Assembly Booking = typeof(BookingModule).Assembly;

    private static List<string> ReferencesOf(Assembly assembly) =>
        assembly.GetReferencedAssemblies().Select(reference => reference.Name!).ToList();

    [Fact]
    public void Catalog_talks_to_Identity_only_through_its_contracts()
    {
        var references = ReferencesOf(Catalog);

        Assert.DoesNotContain(Identity.GetName().Name, references);
    }

    [Fact]
    public void Identity_does_not_depend_on_Catalog()
    {
        var references = ReferencesOf(Identity);

        Assert.DoesNotContain(Catalog.GetName().Name, references);
    }

    [Fact]
    public void Booking_talks_to_other_modules_only_through_their_contracts()
    {
        var references = ReferencesOf(Booking);

        Assert.DoesNotContain(Catalog.GetName().Name, references);
        Assert.DoesNotContain(Identity.GetName().Name, references);
    }

    [Fact]
    public void Catalog_and_Identity_do_not_depend_on_Booking()
    {
        Assert.DoesNotContain(Booking.GetName().Name, ReferencesOf(Catalog));
        Assert.DoesNotContain(Booking.GetName().Name, ReferencesOf(Identity));
    }

    [Theory]
    [InlineData(typeof(IUserDirectory))]
    [InlineData(typeof(ISeatCatalog))]
    [InlineData(typeof(ISeatAvailability))]
    public void Contracts_do_not_depend_on_storage_or_module_code(Type contractType)
    {
        var references = ReferencesOf(contractType.Assembly);

        Assert.DoesNotContain(references, name => name.StartsWith("TixHub.Modules."));
        Assert.DoesNotContain(references, name => name.StartsWith("Microsoft.EntityFrameworkCore"));
    }

    [Theory]
    [InlineData(typeof(CatalogModule))]
    [InlineData(typeof(IdentityModule))]
    [InlineData(typeof(BookingModule))]
    public void Only_the_module_entry_point_is_public(Type moduleType)
    {
        var publicTypes = moduleType.Assembly.GetExportedTypes()
            .Where(type => !type.Namespace!.EndsWith(".Migrations"));

        Assert.Equal([moduleType], publicTypes);
    }
}
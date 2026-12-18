namespace TixHub.Api.IntegrationTests;

[CollectionDefinition(Name)]
public sealed class ApiCollection : ICollectionFixture<TixHubApiFactory>
{
    public const string Name = "Api";
}
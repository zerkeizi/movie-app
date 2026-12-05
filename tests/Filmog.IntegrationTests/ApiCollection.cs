namespace Filmog.IntegrationTests;

/// <summary>
/// Todas as classes marcadas com [Collection(ApiCollection.Name)] compartilham UMA FilmogApiFactory
/// (uma API em memória, migrations aplicadas uma vez) e rodam em sequência entre si,
/// evitando que duas factories migrem o mesmo banco ao mesmo tempo.
/// </summary>
[CollectionDefinition(Name)]
public sealed class ApiCollection : ICollectionFixture<FilmogApiFactory>
{
    public const string Name = "Api";
}

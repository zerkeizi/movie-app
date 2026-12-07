using Filmog.Domain.Films;
using Filmog.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Filmog.Api.Films;

/// <summary>
/// Garante a cópia local de um Film (ADR 0002): usa a que já existe ou cria a partir do Catalog.
/// Registrado como scoped, o mesmo tempo de vida do DbContext que recebe: um por requisição.
/// </summary>
public sealed class FilmRegistry(FilmogDbContext dbContext, IFilmCatalog catalog)
{
    /// <returns>O Film, ou null se o Catalog não conhece esse id.</returns>
    /// <exception cref="CatalogUnavailableException">O filme não está no banco e o Catalog está fora do ar.</exception>
    public async Task<Film?> GetOrAddAsync(string catalogId, CancellationToken cancellationToken)
    {
        var existing = await FindAsync(catalogId, cancellationToken);
        if (existing is not null)
        {
            return existing; // caminho comum: nem fala com o Catalog
        }

        var catalogFilm = await catalog.GetAsync(catalogId, cancellationToken);
        if (catalogFilm is null)
        {
            return null;
        }

        var film = Film.FromCatalog(catalogFilm);
        dbContext.Films.Add(film);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return film;
        }
        catch (DbUpdateException exception) when (exception.IsUniqueViolation(DatabaseConstraints.FilmCatalogIdUnique))
        {
            // Outra requisição criou o mesmo Film entre o FindAsync e o SaveChanges.
            // Tiramos o nosso do change tracker (senão o próximo SaveChanges tentaria inseri-lo de novo)
            // e usamos o que venceu a corrida.
            dbContext.Entry(film).State = EntityState.Detached;
            return await FindAsync(catalogFilm.CatalogId, cancellationToken)
                ?? throw new InvalidOperationException("Film sumiu logo depois de uma violação de unicidade.");
        }
    }

    private Task<Film?> FindAsync(string catalogId, CancellationToken cancellationToken) =>
        dbContext.Films.SingleOrDefaultAsync(film => film.CatalogId == catalogId.Trim(), cancellationToken);
}

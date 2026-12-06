using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Filmog.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// ADR 0006: films deixa de citar a TMDB. REVISADA À MÃO: o EF não detecta renomeações e tinha
    /// gerado "drop tmdb_id + add catalog_id default ''", o que apagaria o vínculo de todos os filmes
    /// com o catálogo (e quebraria o índice único com dois filmes ou mais). Aqui os dados são preservados.
    /// </summary>
    public partial class UseNeutralCatalogReferenceInFilms : Migration
    {
        // Prefixo que o TmdbOptions.PosterUrl usa hoje (ImageBaseUrl + tamanho padrão w342).
        private const string TmdbPosterPrefix = "https://image.tmdb.org/t/p/w342";

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // tmdb_id (int) -> catalog_id (varchar): o mesmo valor, agora como texto (348 -> '348').
            migrationBuilder.RenameColumn(name: "tmdb_id", table: "films", newName: "catalog_id");
            migrationBuilder.AlterColumn<string>(
                name: "catalog_id",
                table: "films",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer");
            migrationBuilder.RenameIndex(name: "ix_films_tmdb_id", table: "films", newName: "ix_films_catalog_id");

            // poster_path ('/alien.jpg') -> poster_url ('https://image.tmdb.org/t/p/w342/alien.jpg').
            migrationBuilder.RenameColumn(name: "poster_path", table: "films", newName: "poster_url");
            migrationBuilder.Sql(
                $"UPDATE films SET poster_url = '{TmdbPosterPrefix}' || poster_url WHERE poster_url IS NOT NULL;");

            // Coluna nova, opcional: os filmes já existentes ficam sem imdb_id até serem atualizados.
            migrationBuilder.AddColumn<string>(
                name: "imdb_id",
                table: "films",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);
        }

        /// <inheritdoc />
        /// <remarks>Só funciona enquanto todos os catalog_id forem numéricos (ou seja, ids da TMDB).</remarks>
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "imdb_id", table: "films");

            migrationBuilder.Sql(
                $"UPDATE films SET poster_url = replace(poster_url, '{TmdbPosterPrefix}', '') WHERE poster_url IS NOT NULL;");
            migrationBuilder.RenameColumn(name: "poster_url", table: "films", newName: "poster_path");

            migrationBuilder.RenameIndex(name: "ix_films_catalog_id", table: "films", newName: "ix_films_tmdb_id");
            // varchar -> int não tem conversão automática no PostgreSQL: o USING diz como converter.
            migrationBuilder.Sql("ALTER TABLE films ALTER COLUMN catalog_id TYPE integer USING catalog_id::integer;");
            migrationBuilder.RenameColumn(name: "catalog_id", table: "films", newName: "tmdb_id");
        }
    }
}

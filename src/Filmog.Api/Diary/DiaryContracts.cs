namespace Filmog.Api.Diary;

/// <summary>Ano, mês e dia, cada um opcional: tudo null = "sem data" (WatchDate.Unknown).</summary>
public sealed record WatchDateDto(int? Year = null, int? Month = null, int? Day = null);

// POST: os opcionais têm valor padrão, então podem ser omitidos do JSON.
public sealed record CreateDiaryEntryRequest(
    string CatalogId, WatchDateDto? WatchDate = null, decimal? Rating = null, string? Review = null);

// PUT: SEM valores padrão. Com RespectRequiredConstructorParameters (Program.cs), os três campos
// precisam estar no JSON (podem vir null, para apagar). É a semântica do PUT: manda o recurso inteiro.
public sealed record UpdateDiaryEntryRequest(WatchDateDto? WatchDate, decimal? Rating, string? Review);

public sealed record DiaryFilmResponse(string CatalogId, string Title, int? ReleaseYear, string? PosterUrl);

public sealed record DiaryEntryResponse(
    Guid Id,
    string Username,
    string DisplayName,
    DiaryFilmResponse Film,
    WatchDateDto WatchDate,
    decimal? Rating,
    string? Review,
    bool IsRewatch,
    DateTimeOffset CreatedAt);

/// <summary>Os registros de quem está vendo para um filme (página do filme) e a sua Current Rating.</summary>
public sealed record MyFilmEntriesResponse(decimal? CurrentRating, IReadOnlyList<DiaryEntryResponse> Entries);

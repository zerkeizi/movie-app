using Filmog.Domain.Common;

namespace Filmog.Domain.Social;

/// <summary>
/// Relação unidirecional: o Follower acompanha a atividade do Followee, sem aprovação nem reciprocidade.
/// Identificada pelo próprio par (não tem id). Deixar de seguir = apagar a relação.
/// </summary>
public sealed class Follow
{
    public Guid FollowerId { get; private set; }
    public Guid FolloweeId { get; private set; }

    /// <summary>Quando a relação começou. Sempre em UTC.</summary>
    public DateTimeOffset CreatedAt { get; private set; }

    // Usado pelo EF Core ao carregar do banco.
    private Follow() { }

    public static Follow Create(Guid followerId, Guid followeeId, DateTimeOffset createdAt)
    {
        if (followerId == Guid.Empty)
        {
            throw new ArgumentException("O id de quem segue é obrigatório.", nameof(followerId));
        }

        if (followeeId == Guid.Empty)
        {
            throw new ArgumentException("O id de quem é seguido é obrigatório.", nameof(followeeId));
        }

        if (followerId == followeeId)
        {
            throw new DomainValidationException("followee", "Você não pode seguir a si mesmo.");
        }

        return new Follow
        {
            FollowerId = followerId,
            FolloweeId = followeeId,
            CreatedAt = createdAt.ToUniversalTime(),
        };
    }
}

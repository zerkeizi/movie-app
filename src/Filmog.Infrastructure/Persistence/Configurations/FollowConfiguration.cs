using Filmog.Domain.Social;
using Filmog.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Filmog.Infrastructure.Persistence.Configurations;

internal sealed class FollowConfiguration : IEntityTypeConfiguration<Follow>
{
    public void Configure(EntityTypeBuilder<Follow> builder)
    {
        builder.ToTable("follows", table =>
            table.HasCheckConstraint("ck_follows_not_self", "follower_id <> followee_id"));

        // Chave composta: o par é a identidade (ADR 0004, exceção para tabelas de relação).
        // Também garante a unicidade: não dá para seguir a mesma pessoa duas vezes.
        builder.HasKey(follow => new { follow.FollowerId, follow.FolloweeId });

        // Duas FKs para a mesma tabela. Se a conta de qualquer um dos lados for apagada, a relação vai junto.
        builder.HasOne<User>().WithMany().HasForeignKey(follow => follow.FollowerId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<User>().WithMany().HasForeignKey(follow => follow.FolloweeId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

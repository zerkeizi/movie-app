using Filmog.Domain.Users;
using Filmog.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Filmog.Infrastructure.Persistence.Configurations;

internal sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        // (O nome da tabela, "users", é definido no FilmogDbContext.)

        builder.Property(user => user.DisplayName)
            .HasMaxLength(DisplayName.MaxLength)
            .IsRequired();

        // O Identity dá nomes fixos a estes índices ("UserNameIndex", "EmailIndex").
        builder.HasIndex(user => user.NormalizedUserName).HasDatabaseName("ix_users_normalized_user_name");
        builder.HasIndex(user => user.NormalizedEmail).HasDatabaseName("ix_users_normalized_email");

        // Busca por prefixo (user_name LIKE 'ana%'). Com a collation do banco (en_US.utf8), um btree
        // comum não serve para LIKE; o operator class varchar_pattern_ops compara byte a byte e serve.
        builder.HasIndex(user => user.UserName)
            .HasDatabaseName("ix_users_user_name_prefix")
            .HasOperators("varchar_pattern_ops");
    }
}

/// <summary>
/// Tabelas auxiliares do Identity. Ao renomear as tabelas depois que o Identity as configurou,
/// os nomes de FKs e índices gerados pela convenção snake_case ficam com o nome antigo
/// ("asp_net_users"), então os definimos explicitamente.
/// </summary>
internal sealed class UserClaimConfiguration : IEntityTypeConfiguration<IdentityUserClaim<Guid>>
{
    public void Configure(EntityTypeBuilder<IdentityUserClaim<Guid>> builder)
    {
        builder.ToTable("user_claims");
        builder.HasIndex(claim => claim.UserId).HasDatabaseName("ix_user_claims_user_id");
        builder.HasOne<User>().WithMany().HasForeignKey(claim => claim.UserId)
            .HasConstraintName("fk_user_claims_users_user_id");
    }
}

internal sealed class UserLoginConfiguration : IEntityTypeConfiguration<IdentityUserLogin<Guid>>
{
    public void Configure(EntityTypeBuilder<IdentityUserLogin<Guid>> builder)
    {
        builder.ToTable("user_logins");
        builder.HasIndex(login => login.UserId).HasDatabaseName("ix_user_logins_user_id");
        builder.HasOne<User>().WithMany().HasForeignKey(login => login.UserId)
            .HasConstraintName("fk_user_logins_users_user_id");
    }
}

internal sealed class UserTokenConfiguration : IEntityTypeConfiguration<IdentityUserToken<Guid>>
{
    public void Configure(EntityTypeBuilder<IdentityUserToken<Guid>> builder)
    {
        builder.ToTable("user_tokens");
        builder.HasOne<User>().WithMany().HasForeignKey(token => token.UserId)
            .HasConstraintName("fk_user_tokens_users_user_id");
    }
}

using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Npgsql;

namespace MainMemo.Core.Data;

public partial class MemoDb(DbContextOptions<MemoDb> options) : DbContext(options)
{
    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<Workspace> Workspaces => Set<Workspace>();
    public DbSet<WorkspaceMember> Members => Set<WorkspaceMember>();
    public DbSet<ApiClient> Clients => Set<ApiClient>();
    public DbSet<SecurityEvent> SecurityEvents => Set<SecurityEvent>();
    public DbSet<Area> Areas => Set<Area>();
    public DbSet<Topic> Topics => Set<Topic>();
    public DbSet<Subtopic> Subtopics => Set<Subtopic>();
    public DbSet<Memory> Memories => Set<Memory>();
    public DbSet<MemoryLink> Links => Set<MemoryLink>();
    public DbSet<MemoryVersion> Versions => Set<MemoryVersion>();
    public DbSet<AuditEvent> Events => Set<AuditEvent>();
    public DbSet<Job> Jobs => Set<Job>();

    [DbFunction("f_name_key", "public")]
    public static string NameKey(string name) => throw new NotSupportedException("Só em consultas.");

    /// <summary>OP-03: transação com até 3 tentativas. Corrida em índice único também repete, e aí encontra o existente.</summary>
    public async Task<T> InTransaction<T>(Func<Task<T>> work)
    {
        if (Database.CurrentTransaction is not null) return await work();
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                return await Database.CreateExecutionStrategy().ExecuteAsync(async () =>
                {
                    ChangeTracker.Clear();
                    await using var tx = await Database.BeginTransactionAsync();
                    var result = await work();
                    await SaveChangesAsync();
                    await tx.CommitAsync();
                    return result;
                });
            }
            catch (DbUpdateException e) when (attempt < 3 && e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation }) { }
        }
    }

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<AppUser>().ToTable("app_user");
        model.Entity<Workspace>().ToTable("workspace");
        model.Entity<WorkspaceMember>().ToTable("workspace_member").HasKey(x => new { x.WorkspaceId, x.UserId });
        model.Entity<ApiClient>().ToTable("api_client");
        model.Entity<SecurityEvent>().ToTable("security_event").Property(x => x.Detail).HasColumnType("jsonb");
        model.Entity<Area>().ToTable("area");
        model.Entity<Topic>().ToTable("topic");
        model.Entity<Subtopic>().ToTable("subtopic");
        model.Entity<Memory>().ToTable("memory");
        model.Entity<MemoryLink>().ToTable("memory_link").HasKey(x => new { x.SourceId, x.TargetId });
        model.Entity<MemoryVersion>().ToTable("memory_version").HasKey(x => new { x.MemoryId, x.Version });
        model.Entity<AuditEvent>().ToTable("audit_event");
        model.Entity<Job>().ToTable("job").Property(x => x.AnchorLocal).HasColumnType("timestamp without time zone");
        model.Entity<Job>().Property(x => x.Version).IsConcurrencyToken();
        model.Ignore<Node>();
        foreach (var property in model.Model.GetEntityTypes().SelectMany(e => e.GetProperties()))
            property.SetColumnName(Capitals().Replace(property.Name, "_$1").ToLowerInvariant());
    }

    [GeneratedRegex("(?<!^)([A-Z])")]
    private static partial Regex Capitals();

    /// <summary>Aceita a connection string do Npgsql ou a URL "postgresql://" que o Neon entrega.</summary>
    public static string ConnectionString(string value)
    {
        var builder = new NpgsqlConnectionStringBuilder();
        if (!value.StartsWith("postgres"))
        {
            builder.ConnectionString = value;
        }
        else
        {
            var uri = new Uri(value);
            var user = uri.UserInfo.Split(':', 2);
            (builder.Host, builder.Port, builder.Database) = (uri.Host, uri.Port > 0 ? uri.Port : 5432, uri.AbsolutePath.Trim('/'));
            (builder.Username, builder.Password) = (Uri.UnescapeDataString(user[0]), user.Length > 1 ? Uri.UnescapeDataString(user[1]) : null);
            if (uri.Query.Contains("sslmode=require")) builder.SslMode = SslMode.Require;
        }
        builder.MaxPoolSize = 5; // OP-02
        return builder.ConnectionString;
    }
}

public class DesignTimeFactory : IDesignTimeDbContextFactory<MemoDb>
{
    public MemoDb CreateDbContext(string[] args) => new(new DbContextOptionsBuilder<MemoDb>().UseNpgsql("Host=localhost").Options);
}

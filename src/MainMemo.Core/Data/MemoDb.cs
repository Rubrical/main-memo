using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace MainMemo.Core.Data;

public class MemoDb(DbContextOptions<MemoDb> options)
    : IdentityUserContext<AppUser, long>(options), IDataProtectionKeyContext
{
    /// <summary>Chaves que assinam o cookie e os links enviados por e-mail.</summary>
    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    public DbSet<Workspace> Workspaces => Set<Workspace>();
    public DbSet<WorkspaceMember> Members => Set<WorkspaceMember>();
    public DbSet<WorkspaceInvite> Invites => Set<WorkspaceInvite>();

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

    /// <summary>A função SQL que compara nomes sem maiúsculas nem acentos (RN-02).</summary>
    [DbFunction("f_name_key", "public")]
    public static string NameKey(string name) => throw new NotSupportedException("Só em consultas.");

    protected override void OnModelCreating(ModelBuilder model)
    {
        base.OnModelCreating(model);
        MapTables(model);
        MapKeys(model);
        MapColumnTypes(model);
        model.Ignore<Node>();
        model.UseSnakeCaseColumns();
    }

    private static void MapTables(ModelBuilder model)
    {
        model.Entity<AppUser>().ToTable("app_user");
        model.Entity<IdentityUserClaim<long>>().ToTable("user_claim");
        model.Entity<IdentityUserLogin<long>>().ToTable("user_login");
        model.Entity<IdentityUserToken<long>>().ToTable("user_token");
        model.Entity<DataProtectionKey>().ToTable("data_protection_key");
        model.Entity<WorkspaceInvite>().ToTable("workspace_invite");
        model.Entity<Workspace>().ToTable("workspace");
        model.Entity<WorkspaceMember>().ToTable("workspace_member");
        model.Entity<ApiClient>().ToTable("api_client");
        model.Entity<SecurityEvent>().ToTable("security_event");
        model.Entity<Area>().ToTable("area");
        model.Entity<Topic>().ToTable("topic");
        model.Entity<Subtopic>().ToTable("subtopic");
        model.Entity<Memory>().ToTable("memory");
        model.Entity<MemoryLink>().ToTable("memory_link");
        model.Entity<MemoryVersion>().ToTable("memory_version");
        model.Entity<AuditEvent>().ToTable("audit_event");
        model.Entity<Job>().ToTable("job");
    }

    private static void MapKeys(ModelBuilder model)
    {
        model.Entity<WorkspaceMember>().HasKey(x => new { x.WorkspaceId, x.UserId });
        model.Entity<MemoryLink>().HasKey(x => new { x.SourceId, x.TargetId });
        model.Entity<MemoryVersion>().HasKey(x => new { x.MemoryId, x.Version });
    }

    private static void MapColumnTypes(ModelBuilder model)
    {
        model.Entity<AppUser>().Property(x => x.Email).HasColumnType("text").IsRequired();
        model.Entity<SecurityEvent>().Property(x => x.Detail).HasColumnType("jsonb");
        model.Entity<Job>().Property(x => x.AnchorLocal).HasColumnType("timestamp without time zone");
        model.Entity<Job>().Property(x => x.Version).IsConcurrencyToken();
    }
}

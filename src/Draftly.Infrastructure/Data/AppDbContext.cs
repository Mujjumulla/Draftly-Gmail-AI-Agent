namespace Draftly.Infrastructure.Data;

using Draftly.Core.Entities;
using Microsoft.EntityFrameworkCore;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<EmailDraft> EmailDrafts => Set<EmailDraft>();
    public DbSet<DraftAuditLog> DraftAuditLogs => Set<DraftAuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(e =>
        {
            e.HasKey(u => u.Id);
            e.HasIndex(u => u.Email).IsUnique();
            e.Property(u => u.Email).IsRequired().HasMaxLength(255);
        });

        modelBuilder.Entity<EmailDraft>(e =>
        {
            e.HasKey(d => d.Id);
            e.HasOne(d => d.User).WithMany(u => u.Drafts)
             .HasForeignKey(d => d.UserId).OnDelete(DeleteBehavior.Cascade);
            e.Property(d => d.Status).HasConversion<string>();
        });

        modelBuilder.Entity<DraftAuditLog>(e =>
        {
            e.HasKey(l => l.Id);
            e.HasOne(l => l.Draft).WithMany(d => d.AuditLogs)
             .HasForeignKey(l => l.DraftId).OnDelete(DeleteBehavior.Cascade);
        });
    }
}
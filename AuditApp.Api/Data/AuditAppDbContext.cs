using AuditApp.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace AuditApp.Api.Data;

public class AuditAppDbContext : DbContext
{
    public AuditAppDbContext(DbContextOptions<AuditAppDbContext> options)
        : base(options)
    {
    }

    public DbSet<AuditQuestion> AuditQuestions => Set<AuditQuestion>();
}

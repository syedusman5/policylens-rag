using Microsoft.EntityFrameworkCore;

namespace policylens.Api.Data
{
    public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
    {
        public DbSet<Document> Documents => Set<Document>();
        public DbSet<DocumentChunk> DocumentChunks => Set<DocumentChunk>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.HasPostgresExtension("vector");

            modelBuilder.Entity<DocumentChunk>()
                .HasIndex(dc => dc.Embedding)
                .HasMethod("hnsw")
                .HasOperators("vector_cosine_ops");
        }
    }
}

using System.ComponentModel.DataAnnotations.Schema;
using Pgvector;

namespace policylens.Api.Data
{
    public class Document
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string FileName { get; set; } = "";
        public DateTime UploadedAt { get; set; } = DateTime.UtcNow;
        public List<DocumentChunk> Chunks { get; set; } = [];
    }

    public class DocumentChunk
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid DocumentId { get; set; }
        public Document Document { get; set; } = null!;
        public int PageNumber { get; set; }
        public int ChunkIndex { get; set; }
        public string? Content { get; set; } 

        [Column(TypeName = "vector(768)")]
        public Vector Embedding { get; set; } = null!;
    }
}

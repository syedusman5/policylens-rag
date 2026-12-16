using Microsoft.Extensions.AI;
using policylens.Api.Data;
using Pgvector;

namespace policylens.Api.Service
{
    public class IngestionService(
        AppDbContext dbContext, 
        IEmbeddingGenerator<string, Embedding<float>> embedder, 
        PdfTextExtractor pdfTextExtractor,
        TextChunker chunker,
        ILogger<IngestionService> logger)
    {
        public async Task<Document> IngestAsync(string fileName, Stream pdfStream, CancellationToken ct)
        {
            var pages = pdfTextExtractor.Extract(pdfStream);

            var chunk = chunker.ChunkText(pages);

            logger.LogInformation("{file}: {pages} pages, {chunk} chunks", fileName, pages.Count, chunk.Count);

            var document = new Document { FileName = fileName };

            foreach (var batch in chunk.Chunk(50))
            {
                var embeddings = await embedder.GenerateAsync(batch.Select(x => x.Content), cancellationToken : ct);

                for(int i = 0; i < batch.Length; i++)
                {
                    document.Chunks.Add(new DocumentChunk
                    {
                        PageNumber = batch[i].PageNumber,
                        ChunkIndex = batch[i].ChunkIndex,
                        Embedding = new Vector(embeddings[i].Vector),
                        Content = batch[i].Content
                    });
                }
            }

            dbContext.Documents.Add(document);
            await dbContext.SaveChangesAsync(ct);

            return document;
        }
    }
}

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using OllamaSharp;
using Pgvector;
using Pgvector.EntityFrameworkCore;
using policylens.Api.Data;
using policylens.Api.DTOs;
using System.Runtime.CompilerServices;

namespace policylens.Api.Service
{
    public class AskService(AppDbContext appDbContext, IEmbeddingGenerator<string, Embedding<float>> embedder, IChatClient chatClient)
    {
        private const string SystemPrompt = """
        You are Policy Lens, an assistant that answers questions about uploaded documents.

        Rules:
        - Answer ONLY using the information in the provided sources.
        - If the answer is not in the sources, reply exactly:
          "I couldn't find this information in the uploaded documents."
        - Be concise. Cite the sources you used like [Source 1].
        """;


        public async Task<AskResponse> AskAsync(string question, Guid? documentId, CancellationToken ct)
        {
            // Retrieve the top 5 most relevant document chunks based on the question embedding
            var queryVector = new Vector(await embedder.GenerateVectorAsync(question, cancellationToken : ct));

            var top = await appDbContext.DocumentChunks
                      .Where(x => documentId == null || x.DocumentId == documentId)
                      .OrderBy(x => x.Embedding.CosineDistance(queryVector))
                      .Take(5)
                      .Select(x => new
                      {
                          x.Content,
                          x.PageNumber,
                          x.Document.FileName
                      })
                      .ToListAsync(ct);

            // Construct the context string from the top sources
            var context = string.Join("\n\n", top.Select((x, i) => $"[Source {i + 1}] {x.FileName} (Page {x.PageNumber}):\n{x.Content}"));

            List<ChatMessage> messagses = new List<ChatMessage>
            {
                new ChatMessage(ChatRole.System, SystemPrompt),
                new ChatMessage(ChatRole.User, $"Answer the following question using the provided sources:\n\n{context}\n\nQuestion: {question}")
            };

            // Get the response from the chat model
            var response = await chatClient.GetResponseAsync(messagses, new ChatOptions { Temperature = 0.1f }, cancellationToken: ct);

            return new AskResponse(response.Text, 
                                   top.Select(x => new SourceRef 
                                   ( 
                                     x.FileName, 
                                     x.PageNumber,
                                     x.Content.Length > 200 ? x.Content[..200] + "..." : x.Content 
                                   )).ToList());

        }

        public async IAsyncEnumerable<string> StreamAsync(string question, Guid? documentId, [EnumeratorCancellation] CancellationToken ct)
        {
            var queryVector = new Vector(await embedder.GenerateVectorAsync(question, cancellationToken: ct));

            var top = await appDbContext.DocumentChunks
                      .Where(x => documentId == null || x.DocumentId == documentId)
                      .OrderBy(x => x.Embedding.CosineDistance(queryVector))
                      .Take(5)
                      .Select(x => new
                      {
                          x.Content,
                          x.PageNumber,
                          x.Document.FileName
                      })
                      .ToListAsync(ct);

            // Construct the context string from the top sources
            var context = string.Join("\n\n", top.Select((x, i) => $"[Source {i + 1}] {x.FileName} (Page {x.PageNumber}):\n{x.Content}"));


            List<ChatMessage> messagses = new List<ChatMessage>
            {
                new ChatMessage(ChatRole.System, SystemPrompt),
                new ChatMessage(ChatRole.User, $"Answer the following question using the provided sources:\n\n{context}\n\nQuestion: {question}")
            };

            await foreach(var update in chatClient.GetStreamingResponseAsync(messagses, new ChatOptions { Temperature = 0.1f}, ct))
            {
                yield return update.Text;
            }
        }
    }
}

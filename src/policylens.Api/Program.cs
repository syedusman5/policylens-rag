using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Pgvector;
using Pgvector.EntityFrameworkCore;
using policylens.Api;
using policylens.Api.Data;
using policylens.Api.DTOs;
using policylens.Api.Service;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddPolicyLensAI(builder.Configuration);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

builder.Services.AddDbContext<AppDbContext>(p => 
    p.UseNpgsql(builder.Configuration.GetConnectionString("Default"),
        npgsql => npgsql.UseVector()));

//Class registration
builder.Services.AddScoped<PdfTextExtractor>();
builder.Services.AddScoped<TextChunker>();
builder.Services.AddScoped<IngestionService>();
builder.Services.AddScoped<AskService>();


var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
}

app.UseDefaultFiles();
app.UseStaticFiles();

app.MapGet("/api/playground/chat", async (string prompt, float? temperature, IChatClient chat) =>
{
    var response = await chat.GetResponseAsync(prompt, new ChatOptions { Temperature = temperature ?? 0.7f });
    return Results.Ok(new { prompt, temperature, answer = response.Text, usage = response.Usage });
});

app.MapGet("/api/playground/similarity", async (string a, string b, IEmbeddingGenerator<string, Embedding<float>> embedder, CancellationToken ct) =>
{
    var vectors = await embedder.GenerateAsync([a, b], cancellationToken: ct);
    
    var v1 = vectors[0].Vector.Span;
    var v2 = vectors[1].Vector.Span;

    // Similarity(A,B) = A.B 
    //                  ------
    //                 |A| x |B|

    // Eg. A  = [2, 3]
    //    |A| = sqrt(2^2 + 3^2) = sqrt(13) = 3.60555127546

    float dot = 0, magA = 0, magB = 0;

    for(int i = 0; i < v1.Length; i++)
    {
        dot += v1[i] * v2[i];
        magA += v1[i] * v1[i];
        magB += v2[i] * v2[i];
    }

    var similarity = dot / (Math.Sqrt(magA) * Math.Sqrt(magB));

    return Results.Ok(new
    {
        a,
        b,
        Dimension = v1.Length,
        CosineSimilarity = Math.Round(similarity, 4),
        CosineDistance = Math.Round(1 - similarity, 4),
    });
});

app.MapPost("/api/documents", async (IFormFile file, IngestionService ingestionService, CancellationToken ct) =>
{
    if(file == null || file.Length == 0)
    {
        return Results.BadRequest("No file uploaded.");
    }

    if(!file.FileName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
    {
        return Results.BadRequest("Only PDF files are supported.");
    }

    using var ms = new MemoryStream();
    await file.CopyToAsync(ms);
    ms.Position = 0;

    var document = await ingestionService.IngestAsync(file.FileName, ms, ct);
    return Results.Ok(new { document.Id, document.FileName, document.UploadedAt, Chunks = document.Chunks.Count });
}).DisableAntiforgery();

app.MapGet("/api/search", async (string query, AppDbContext appContext, IEmbeddingGenerator<string, Embedding<float>> embedder, CancellationToken ct) =>
{
    var queryVector = new Vector(await embedder.GenerateVectorAsync(query, cancellationToken: ct));

    var result = await appContext.DocumentChunks
                        .OrderBy(x => x.Embedding.CosineDistance(queryVector))
                        .Take(5)
                        .Select(x => new
                        {
                            x.Document.FileName,
                            x.PageNumber,
                            Distance = x.Embedding.CosineDistance(queryVector),
                            x.Content
                        }).ToListAsync(ct);

    return result;


});

app.MapPost("api/ask", async (AskRequest request, AskService askService, CancellationToken ct) =>
{
    return await askService.AskAsync(request.Question, request.DocumentId, ct);
});

app.MapPost("api/ask/stream", (AskRequest request, AskService askService,CancellationToken ct) => 
{
    return TypedResults.ServerSentEvents(askService.StreamAsync(request.Question, request.DocumentId, ct));
});

app.MapGet("api/documents", async (AppDbContext appContext, CancellationToken ct) => { 

    return await appContext.Documents
            .OrderByDescending(d => d.UploadedAt)
            .Select(d => new DocumentSummary(d.Id, d.FileName, d.Chunks.Count, d.UploadedAt))
            .ToListAsync(ct);
});

app.Run();
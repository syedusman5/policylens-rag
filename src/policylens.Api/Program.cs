using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.AI;
using policylens.Api;
using policylens.Api.Data;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddPolicyLensAI(builder.Configuration);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

builder.Services.AddDbContext<AppDbContext>(p => 
    p.UseNpgsql(builder.Configuration.GetConnectionString("Default"),
        npgsql => npgsql.UseVector()));

var app = builder.Build();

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

app.Run();
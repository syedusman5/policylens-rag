using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.AI;
using policylens.Api;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddPolicyLensAI(builder.Configuration);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

app.MapGet("/api/playground/chat", async (string prompt, float? temperature, IChatClient chat) =>
{
    var response = await chat.GetResponseAsync(prompt, new ChatOptions { Temperature = temperature ?? 0.7f });
    return Results.Ok(new { prompt, temperature, answer = response.Text, usage = response.Usage });
});


app.Run();
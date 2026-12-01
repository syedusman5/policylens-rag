using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.AI;
using policylens.Api;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddPolicyLensAI(builder.Configuration);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

app.MapGet("/api/playground/chat", async ([FromQuery] string prompt, [FromServices] IChatClient chat) =>
{
    var response = await chat.GetResponseAsync(prompt);
    return Results.Ok(new { answer = response.Text });
});


app.Run();
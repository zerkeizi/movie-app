var builder = WebApplication.CreateBuilder(args);

// Registro de serviços no container de injeção de dependência.
builder.Services.AddOpenApi();
builder.Services.AddHealthChecks();

var app = builder.Build();

// Pipeline HTTP: a ordem dos middlewares e endpoints importa.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapHealthChecks("/health");

app.Run();

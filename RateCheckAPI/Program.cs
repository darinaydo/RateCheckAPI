using RateCheckAPI.Services;

var builder = WebApplication.CreateBuilder(args);

// Render передаёт порт через переменную PORT
var port = Environment.GetEnvironmentVariable("PORT") ?? "8080";

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddHttpClient<CurrencyService>();

var app = builder.Build();

// Включаем Swagger и в Production, чтобы документация была доступна в облаке
if (app.Environment.IsDevelopment() || app.Environment.IsProduction())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "RateCheckAPI v1");
    });
}

//app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

// Запуск на нужном адресе и порту
app.Run($"http://0.0.0.0:{port}");
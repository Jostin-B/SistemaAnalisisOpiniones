using SistemaAnalisisOpiniones.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddScoped<IComentarioService, ComentarioService>();

var app = builder.Build();

app.UseExceptionHandler(errorApp => errorApp.Run(context =>
    Results.Problem(
        statusCode: StatusCodes.Status500InternalServerError,
        title: "No se pudo completar la solicitud.")
    .ExecuteAsync(context)));

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapControllers();

await app.RunAsync();

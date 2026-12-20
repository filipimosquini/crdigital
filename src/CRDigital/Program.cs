using System.Text.Json;
using CRDigital.Application.Features.Reunioes.Queries.ListarReunioes;
using CRDigital.Infrastructure;
using CRDigital.Api.Infrastructure;
using FluentValidation;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers().AddJsonOptions(options =>
    options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower);
builder.Services.AddOpenApi(options => options.AddOperationTransformer(ParametrosOpenApi.AjustarInteiros));
builder.Services.AddMediatR(options => options.RegisterServicesFromAssemblyContaining<ListarReunioesQuery>());
builder.Services.AddScoped<IValidator<ListarReunioesQuery>, ListarReunioesValidator>();
builder.Services.AddConsultas(builder.Configuration.GetConnectionString("Postgres"));
builder.Services.AddExceptionHandler<Erros>();
builder.Services.AddProblemDetails();

var app = builder.Build();
app.UseExceptionHandler();
if (app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("Swagger:Enabled"))
{
    app.MapOpenApi();
    app.UseSwaggerUI(options =>
        options.SwaggerEndpoint("/openapi/v1.json", "CR Digital v1"));
}

app.MapControllers();
app.Run();

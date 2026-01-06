using Microsoft.AspNetCore.Http.Features;
using OrangeMlApi.Config;
using OrangeMlApi.Models;
using OrangeMlApi.Services;
using OrangeMlApi.Utils;
using System.Text.Json;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.UseUrls("http://0.0.0.0:8080");

// -------------------- Mongo --------------------
builder.Services.Configure<MongoSettings>(
    builder.Configuration.GetSection("Mongo"));
builder.Services.AddSingleton<PredictionRepository>();

// -------------------- ONNX --------------------
var modelPath = builder.Configuration["Onnx:ModelPath"];
if (string.IsNullOrWhiteSpace(modelPath))
{
    throw new InvalidOperationException("Brak konfiguracji Onnx:ModelPath w appsettings.");
}
builder.Services.AddSingleton(new OnnxInferenceService(modelPath));

// -------------------- Classes JSON --------------------
var classesPath = builder.Configuration["Onnx:ClassesPath"];
List<string> classNames = new();

if (!string.IsNullOrWhiteSpace(classesPath) && File.Exists(classesPath))
{
    var json = File.ReadAllText(classesPath);
    classNames = JsonSerializer.Deserialize<List<string>>(json) ?? new();
}

builder.Services.AddSingleton(classNames);

// -------------------- Swagger --------------------
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// -------------------- CORS --------------------
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
        policy.AllowAnyOrigin()
              .AllowAnyHeader()
              .AllowAnyMethod());
});

// -------------------- Upload limit --------------------
builder.Services.Configure<FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = 1024L * 1024L * 20; // 20 MB
});

var app = builder.Build();

// -------------------- Middleware --------------------

// Swagger ALWAYS ON (Docker / Demo / Local)
app.UseSwagger();
app.UseSwaggerUI();

app.UseCors();

// ❌ HTTPS wyłączone – Docker = HTTP
// app.UseHttpsRedirection();

// -------------------- Endpoints --------------------

// GET /api/predictions
app.MapGet("/api/predictions", async (PredictionRepository repo) =>
{
    var results = await repo.GetLatestAsync();
    return Results.Ok(results);
});

// POST /api/predict
var predictEndpoint = app.MapPost("/api/predict",
    async (
        IFormFile file,
        PredictionRepository repo,
        OnnxInferenceService onnx,
        List<string> classNames
    ) =>
    {
        if (file is null || file.Length == 0)
            return Results.BadRequest("No image uploaded");

        using var ms = new MemoryStream();
        await file.CopyToAsync(ms);

        // preprocessing
        var inputTensor = ImagePreprocessor.PrepareImage(ms, 224);

        // inference
        var classIdx = onnx.PredictClass(inputTensor);

        string className = classIdx >= 0 && classIdx < classNames.Count
            ? classNames[classIdx]
            : $"class_{classIdx}";

        var prediction = new PredictionResult
        {
            FileName = file.FileName,
            PredictedClass = classIdx
        };

        await repo.InsertAsync(prediction);

        return Results.Ok(new
        {
            prediction.Id,
            prediction.FileName,
            PredictedClassIndex = classIdx,
            PredictedClassName = className,
            prediction.CreatedAt
        });
    });

predictEndpoint.DisableAntiforgery();

app.Run();

namespace OrangeMlApi.Models;

public class PredictionResult
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string FileName { get; set; } = string.Empty;
    public int PredictedClass { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

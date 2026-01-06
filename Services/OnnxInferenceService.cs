using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;

namespace OrangeMlApi.Services;

public class OnnxInferenceService : IDisposable
{
    private readonly InferenceSession _session;

    public OnnxInferenceService(string modelPath)
    {
        _session = new InferenceSession(modelPath);
    }

    /// <summary>
    /// Przyjmuje tensor CHW (3 * 224 * 224) i zwraca indeks klasy.
    /// </summary>
    public int PredictClass(float[] chw)
    {
        // shape: [1, 3, 224, 224]
        var tensor = new DenseTensor<float>(chw, new[] { 1, 3, 224, 224 });

        var inputs = new List<NamedOnnxValue>
        {
            NamedOnnxValue.CreateFromTensor("input", tensor)
        };

        using var results = _session.Run(inputs);

        //"logits" – tak jak w eksporcie z Pythona
        var logits = results.First(r => r.Name == "logits")
                            .AsEnumerable<float>()
                            .ToArray();

        // argmax
        var maxVal = logits[0];
        var maxIdx = 0;
        for (int i = 1; i < logits.Length; i++)
        {
            if (logits[i] > maxVal)
            {
                maxVal = logits[i];
                maxIdx = i;
            }
        }

        return maxIdx;
    }

    public void Dispose() => _session.Dispose();
}

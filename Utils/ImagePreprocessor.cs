using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;

namespace OrangeMlApi.Utils;

public static class ImagePreprocessor
{
    /// <summary>
    ///  skaluje do size x size i zwraca tensor float[]
    ///  [3, size, size]
    /// </summary>
    public static float[] PrepareImage(Stream imageStream, int size = 224)
    {
        imageStream.Position = 0;

        using var image = Image.Load<Rgb24>(imageStream);

        // skalowanie
        image.Mutate(x => x.Resize(size, size));

        // 3 kanały po size*size pikseli
        var tensor = new float[3 * size * size];

        int planeSize = size * size;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                // pobierz piksel
                Rgb24 pixel = image[x, y];

                float r = pixel.R / 255f;
                float g = pixel.G / 255f;
                float b = pixel.B / 255f;

                int idx = y * size + x; // pozycja w "plane"

                // CHW:
                tensor[idx] = r;                 // kanał R
                tensor[idx + planeSize] = g;     // kanał G
                tensor[idx + 2 * planeSize] = b; // kanał B
            }
        }

        return tensor;
    }
}

using ImageMagick;
using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Lively.ML.DepthEstimate
{
    public class MiDaS : IDepthEstimate
    {
        public string ModelPath { get; private set; } = string.Empty;
        private InferenceSession? session;
        private string inputName = string.Empty;
        private int width, height;
        private bool disposedValue;

        public MiDaS() { }

        public void LoadModel(string path)
        {
            var nextSession = new InferenceSession(path);
            try
            {
                var nextInputName = nextSession.InputMetadata.Keys.First();
                var dimensions = nextSession.InputMetadata[nextInputName].Dimensions;
                var nextWidth = dimensions[2];
                var nextHeight = dimensions[3];

                Debug.WriteLine($"Model version: {nextSession.ModelMetadata.Version}");
                session?.Dispose();
                session = nextSession;
                ModelPath = path;
                inputName = nextInputName;
                width = nextWidth;
                height = nextHeight;
            }
            catch
            {
                nextSession.Dispose();
                throw;
            }
        }

        public ModelOutput Run(string imagePath)
        {
            var activeSession = session ?? throw new InvalidOperationException("Load a model before estimating depth.");

            if (!File.Exists(imagePath))
                throw new FileNotFoundException(imagePath);

            using var inputImage = new MagickImage(imagePath);
            var inputModel = new ModelInput(imagePath, (int)inputImage.Width, (int)inputImage.Height);
            inputImage.Resize(new MagickGeometry((uint)width, (uint)height) { IgnoreAspectRatio = true });

            var t1 = new DenseTensor<float>(new[] { 1, 3, height, width });
            using var pixels = inputImage.GetPixels();
            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    var color = pixels.GetPixel(x, y).ToColor()
                        ?? throw new InvalidOperationException("Could not read a pixel from the depth input image.");
                    t1[0, 0, y, x] = color.R / 255f;
                    t1[0, 1, y, x] = color.G / 255f;
                    t1[0, 2, y, x] = color.B / 255f;
                }
            }

            var inputs = new List<NamedOnnxValue>() {
                NamedOnnxValue.CreateFromTensor<float>(inputName, t1),
            };

            using var results = activeSession.Run(inputs);
            var outputModel = results.First().AsEnumerable<float>().ToArray();
            var normalisedOutput = NormaliseOutput(outputModel);

            return new ModelOutput(normalisedOutput, width, height,inputModel.Width, inputModel.Height);
        }

        private static float[] NormaliseOutput(float[] data)
        {
            if (data.Length == 0)
                throw new InvalidOperationException("Depth model returned no values.");

            var depthMax = data.Max();
            var depthMin = data.Min();
            var depthRange = depthMax - depthMin;

            if (depthRange <= float.Epsilon)
                return new float[data.Length];

            var normalisedOutput = data.Select(d => (d - depthMin) / depthRange)
                .Select(n => ((1f - n) * 0f + n * 1f)).ToArray();
            return normalisedOutput;
        }

        protected virtual void Dispose(bool disposing)
        {
            if (!disposedValue)
            {
                if (disposing)
                {
                    session?.Dispose();
                }

                // TODO: free unmanaged resources (unmanaged objects) and override finalizer
                // TODO: set large fields to null
                disposedValue = true;
            }
        }

        // // TODO: override finalizer only if 'Dispose(bool disposing)' has code to free unmanaged resources
        // ~MiDaS()
        // {
        //     // Do not change this code. Put cleanup code in 'Dispose(bool disposing)' method
        //     Dispose(disposing: false);
        // }

        public void Dispose()
        {
            // Do not change this code. Put cleanup code in 'Dispose(bool disposing)' method
            Dispose(disposing: true);
            GC.SuppressFinalize(this);
        }
    }
}

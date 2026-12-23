using SkiaSharp;
using System;

namespace eAutoShop.Services.Helpers
{
    public static class ThumbnailHelper
    {
        private const int MaximumDimension = 200;
        private const int Quality = 80;

        public static string? Create(byte[]? image)
        {
            if (image == null || image.Length == 0)
            {
                return null;
            }

            try
            {
                using var original = SKBitmap.Decode(image);

                if (original == null || original.Width <= 0 || original.Height <= 0)
                {
                    return null;
                }

                var scale = Math.Min(1.0, (double)MaximumDimension / Math.Max(original.Width, original.Height)
                );

                var width = Math.Max(1, (int)Math.Round(original.Width * scale));
                var height = Math.Max(1, (int)Math.Round(original.Height * scale));

                var info = new SKImageInfo(width, height);

                using var resized = original.Resize(info,new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));

                if (resized == null)
                {
                    return null;
                }

                using var thumbnail = SKImage.FromBitmap(resized);

                if (thumbnail == null)
                {
                    return null;
                }

                using var data = thumbnail.Encode(SKEncodedImageFormat.Jpeg,Quality);

                return data == null? null : Convert.ToBase64String(data.ToArray());
            }
            catch (ArgumentException)
            {
                return null;
            }
        }
    }
}
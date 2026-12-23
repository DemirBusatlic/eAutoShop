using eAutoShop.Model.Exceptions;

namespace eAutoShop.Services.Helpers
{
    public static class ImageValidator
    {
        private const int MaximumImageSize = 5 * 1024 * 1024;
        private const int MaximumBase64Length = ((MaximumImageSize + 2) / 3) * 4;

        private const string PngPrefix = "data:image/png;base64,";
        private const string JpegPrefix = "data:image/jpeg;base64,";

        public static byte[] Parse(string image)
        {
            if (string.IsNullOrWhiteSpace(image))
            {
                throw new UserException("Slika nije proslijeđena.");
            }

            bool isPngMime = image.StartsWith(PngPrefix, StringComparison.OrdinalIgnoreCase);
            bool isJpegMime = image.StartsWith(JpegPrefix, StringComparison.OrdinalIgnoreCase);

            if (!isPngMime && !isJpegMime)
            {
                throw new UserException("Dozvoljeni su samo PNG i JPEG MIME tipovi.");
            }

            var prefixLength = isPngMime ? PngPrefix.Length : JpegPrefix.Length;

            if (image.Length - prefixLength > MaximumBase64Length)
            {
                throw new UserException("Slika ne smije biti veća od 5 MB.");
            }

            byte[] bytes;

            try
            {
                bytes = Convert.FromBase64String(image[prefixLength..]);
            }
            catch (FormatException)
            {
                throw new UserException("Slika nije u ispravnom Base64 formatu.");
            }

            if (bytes.Length == 0 || bytes.Length > MaximumImageSize)
            {
                throw new UserException("Slika mora sadržavati podatke i ne smije biti veća od 5 MB.");
            }

            var isPng = bytes.Length >= 8 && bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47 && bytes[4] == 0x0D && bytes[5] == 0x0A && bytes[6] == 0x1A && bytes[7] == 0x0A;

            var isJpeg = bytes.Length >= 3 && bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF;

            if ((isPngMime && !isPng) || (isJpegMime && !isJpeg))
            {
                throw new UserException("MIME tip slike ne odgovara njenom sadržaju.");
            }

            return bytes;
        }
    }
}
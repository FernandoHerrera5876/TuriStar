using Google.Cloud.Storage.V1;

namespace TuriStar.Helpers
{
    public class CloudStorageHelper
    {
        public static bool EstaHabilitado(IConfiguration config)
        {
            return !string.IsNullOrWhiteSpace(config["GCS_BUCKET_NAME"]);
        }

        public static async Task<string> SubirImagenAsync(
            IConfiguration config,
            IFormFile archivo,
            string carpeta)
        {
            string bucket = config["GCS_BUCKET_NAME"]!.Trim();
            string extension = Path.GetExtension(archivo.FileName).ToLowerInvariant();
            string nombreObjeto = $"{carpeta.Trim('/')}/{Guid.NewGuid():N}{extension}";

            var client = await StorageClient.CreateAsync();
            using var stream = archivo.OpenReadStream();

            await client.UploadObjectAsync(
                bucket: bucket,
                objectName: nombreObjeto,
                contentType: archivo.ContentType,
                source: stream);

            return $"https://storage.googleapis.com/{bucket}/{nombreObjeto}";
        }

        public static async Task EliminarImagenPorUrlAsync(IConfiguration config, string urlFoto)
        {
            string? bucket = config["GCS_BUCKET_NAME"]?.Trim();
            if (string.IsNullOrWhiteSpace(bucket) || string.IsNullOrWhiteSpace(urlFoto))
                return;

            string prefijo = $"https://storage.googleapis.com/{bucket}/";
            if (!urlFoto.StartsWith(prefijo, StringComparison.OrdinalIgnoreCase))
                return;

            string nombreObjeto = urlFoto.Substring(prefijo.Length);
            try
            {
                var client = await StorageClient.CreateAsync();
                await client.DeleteObjectAsync(bucket, nombreObjeto);
            }
            catch
            {
                // Si el archivo ya no existe en el bucket, continuamos sin interrumpir el flujo
            }
        }
    }
}

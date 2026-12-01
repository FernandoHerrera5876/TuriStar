using Microsoft.AspNetCore.Mvc;
using TuriStar.Helpers;

namespace MiWebAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class UploadController : ControllerBase
    {
        private readonly IWebHostEnvironment _env;
        private readonly IConfiguration _config;

        public UploadController(IWebHostEnvironment env, IConfiguration config)
        {
            _env = env;
            _config = config;
        }

        [HttpPost("imagen")]
        public async Task<IActionResult> SubirImagen(IFormFile archivo)
        {
            var (esValida, error) = ValidadorImagen.Validar(archivo);
            if (!esValida)
                return BadRequest(new { isSuccess = false, respuesta = error, mensaje = error });

            try
            {
                if (CloudStorageHelper.EstaHabilitado(_config))
                {
                    string urlPublica = await CloudStorageHelper.SubirImagenAsync(_config, archivo, "destinos");
                    return Ok(new { isSuccess = true, url = urlPublica });
                }

                string rutaCarpeta = Path.Combine(_env.ContentRootPath, "wwwroot", "img");
                if (!Directory.Exists(rutaCarpeta)) Directory.CreateDirectory(rutaCarpeta);

                string extension = Path.GetExtension(archivo.FileName).ToLowerInvariant();
                string nombreArchivo = Guid.NewGuid().ToString("N")[..8] + extension;
                string rutaCompleta = Path.Combine(rutaCarpeta, nombreArchivo);

                using (var stream = new FileStream(rutaCompleta, FileMode.Create))
                {
                    await archivo.CopyToAsync(stream);
                }

                return Ok(new { isSuccess = true, url = $"/img/{nombreArchivo}" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { isSuccess = false, respuesta = "Error al guardar imagen: " + ex.Message });
            }
        }
    }
}
using Microsoft.AspNetCore.Mvc;
using MiWebAPI.Data;
using MiWebAPI.Models;
using TuriStar.Helpers;

namespace MiWebAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ResenaController : ControllerBase
    {
        private readonly ResenaData _resenaData;
        private readonly IConfiguration _config;

        public ResenaController(IConfiguration configuracion)
        {
            _resenaData = new ResenaData(configuracion);
            _config = configuracion;
        }

        [HttpPost("registrar")]
        public async Task<IActionResult> Registrar(
            [FromForm] int idUsuario,
            [FromForm] int idDestino,
            [FromForm] decimal calificacion,
            [FromForm] string comentario,
            [FromForm] List<IFormFile>? fotos = null)
        {
            if (fotos != null && fotos.Count > 0)
            {
                foreach (var archivo in fotos)
                {
                    var (esValida, error) = ValidadorImagen.Validar(archivo);
                    if (!esValida)
                    {
                        return BadRequest(new { isSuccess = false, respuesta = error, mensaje = error });
                    }
                }
            }

            var resena = new Resena
            {
                IdUsuario = idUsuario,
                IdDestino = idDestino,
                Calificacion = calificacion,
                Comentario = comentario
            };

            var respuesta = await _resenaData.Registrar(resena);

            if (respuesta.IsSuccess && respuesta.Objeto != null)
            {
                int idNuevaResena = Convert.ToInt32(respuesta.Objeto);

                if (fotos != null && fotos.Count > 0)
                {
                    string rutaCarpeta = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "img", "resenas");

                    foreach (var archivo in fotos)
                    {
                        string urlGuardada;
                        if (CloudStorageHelper.EstaHabilitado(_config))
                        {
                            urlGuardada = await CloudStorageHelper.SubirImagenAsync(_config, archivo, "resenas");
                        }
                        else
                        {
                            if (!Directory.Exists(rutaCarpeta)) Directory.CreateDirectory(rutaCarpeta);
                            string extension = Path.GetExtension(archivo.FileName).ToLowerInvariant();
                            string nombreArchivo = Guid.NewGuid().ToString() + extension;
                            string rutaFisica = Path.Combine(rutaCarpeta, nombreArchivo);

                            using (var stream = new FileStream(rutaFisica, FileMode.Create))
                            {
                                await archivo.CopyToAsync(stream);
                            }

                            urlGuardada = $"/img/resenas/{nombreArchivo}";
                        }

                        await _resenaData.InsertarFotoResena(idNuevaResena, urlGuardada);
                    }
                }

                return Ok(new { isSuccess = true, mensaje = respuesta.Mensaje });
            }

            return BadRequest(new { isSuccess = false, respuesta = respuesta.Mensaje, mensaje = respuesta.Mensaje });
        }

        [HttpGet("destino/{idDestino}")]
        public async Task<IActionResult> ObtenerPorDestino(long idDestino)
        {
            var lista = await _resenaData.ObtenerPorDestino(idDestino);
            return Ok(new { isSuccess = true, objeto = lista });
        }

        [HttpGet("todas")]
        public async Task<IActionResult> ObtenerTodas()
        {
            var lista = await _resenaData.ObtenerTodas();
            return Ok(new { isSuccess = true, objeto = lista });
        }

        [HttpGet("usuario/{idUsuario}")]
        public async Task<IActionResult> ObtenerPorUsuario(int idUsuario)
        {
            var lista = await _resenaData.ObtenerPorUsuario(idUsuario);
            return Ok(new { isSuccess = true, objeto = lista });
        }

        [HttpPut("actualizar")]
        public async Task<IActionResult> Actualizar(
            [FromForm] long idResena,
            [FromForm] int idUsuario,
            [FromForm] decimal calificacion,
            [FromForm] string comentario,
            [FromForm] List<string>? fotosEliminar = null,
            [FromForm] List<IFormFile>? fotosNuevas = null)
        {
            if (fotosNuevas != null && fotosNuevas.Count > 0)
            {
                foreach (var archivo in fotosNuevas)
                {
                    var (esValida, error) = ValidadorImagen.Validar(archivo);
                    if (!esValida)
                    {
                        return BadRequest(new { isSuccess = false, respuesta = error, mensaje = error });
                    }
                }
            }

            var req = new Resena
            {
                IdResena = idResena,
                IdUsuario = idUsuario,
                Calificacion = calificacion,
                Comentario = comentario
            };

            var respuesta = await _resenaData.Actualizar(req);
            if (!respuesta.IsSuccess)
            {
                return BadRequest(new { isSuccess = false, respuesta = respuesta.Mensaje, mensaje = respuesta.Mensaje });
            }

            string rutaCarpeta = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "img", "resenas");

            if (fotosEliminar != null && fotosEliminar.Count > 0)
            {
                foreach (var url in fotosEliminar)
                {
                    if (string.IsNullOrWhiteSpace(url)) continue;

                    var resDel = await _resenaData.EliminarFotoResena(idResena, idUsuario, url.Trim());
                    if (resDel.IsSuccess)
                    {
                        if (CloudStorageHelper.EstaHabilitado(_config)
                            && url.Trim().StartsWith("https://storage.googleapis.com/", StringComparison.OrdinalIgnoreCase))
                        {
                            await CloudStorageHelper.EliminarImagenPorUrlAsync(_config, url.Trim());
                        }
                        else
                        {
                            string nombreArchivo = Path.GetFileName(url.Trim());
                            if (!string.IsNullOrWhiteSpace(nombreArchivo))
                            {
                                string rutaFisica = Path.Combine(rutaCarpeta, nombreArchivo);
                                if (System.IO.File.Exists(rutaFisica))
                                {
                                    try { System.IO.File.Delete(rutaFisica); } catch { }
                                }
                            }
                        }
                    }
                }
            }

            if (fotosNuevas != null && fotosNuevas.Count > 0)
            {
                foreach (var archivo in fotosNuevas)
                {
                    string urlGuardada;
                    if (CloudStorageHelper.EstaHabilitado(_config))
                    {
                        urlGuardada = await CloudStorageHelper.SubirImagenAsync(_config, archivo, "resenas");
                    }
                    else
                    {
                        if (!Directory.Exists(rutaCarpeta)) Directory.CreateDirectory(rutaCarpeta);
                        string extension = Path.GetExtension(archivo.FileName).ToLowerInvariant();
                        string nombreArchivo = Guid.NewGuid().ToString() + extension;
                        string rutaFisica = Path.Combine(rutaCarpeta, nombreArchivo);

                        using (var stream = new FileStream(rutaFisica, FileMode.Create))
                        {
                            await archivo.CopyToAsync(stream);
                        }

                        urlGuardada = $"/img/resenas/{nombreArchivo}";
                    }

                    await _resenaData.InsertarFotoResena(idResena, urlGuardada);
                }
            }

            return Ok(new { isSuccess = true, mensaje = respuesta.Mensaje });
        }

        [HttpDelete("eliminar/{idResena}/{idUsuario}")]
        public async Task<IActionResult> Eliminar(int idResena, int idUsuario)
        {
            var res = await _resenaData.Eliminar(idResena, idUsuario);
            return res.IsSuccess
                ? Ok(new { isSuccess = true, mensaje = res.Mensaje })
                : BadRequest(new { isSuccess = false, respuesta = res.Mensaje, mensaje = res.Mensaje });
        }
    }
}
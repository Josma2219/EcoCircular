using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using EcoCircular.Data;

namespace EcoCircular.Web.Controllers
{
    public class PruebaConexionController : Controller
    {
        private readonly EcoCircularContext _context;

        public PruebaConexionController(EcoCircularContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            try
            {
                bool conexion = await _context.Database.CanConnectAsync();

                if (conexion)
                {
                    return Content(
                        "CONEXIÓN EXITOSA: EcoCircularG5 está conectada correctamente."
                    );
                }

                return Content(
                    "ERROR: No se pudo establecer conexión con EcoCircularG5."
                );
            }
            catch (Exception ex)
            {
                return Content(
                    "ERROR DE CONEXIÓN: " + ex.Message
                );
            }
        }
    }
}
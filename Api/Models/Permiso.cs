using Api.Common;

namespace Api.Models
{
    public class Permiso : RegistroConEstado
    {
        public string IdPermiso { get; set; } = null!;
        public string? IdPadre { get; set; }
        public string Nombre { get; set; } = null!;
        public string? Descripcion { get; set; }
        public short Orden { get; set; }
        public Permiso? Padre { get; set; }
        public List<Permiso> Hijos { get; set; } = new();
    }
}
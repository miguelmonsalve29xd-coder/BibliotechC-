using System.Collections.Generic;
using BibliotecaConsola.Models;

namespace BibliotecaConsola.Repositories
{
    public interface IPrestamoRepository
    {
        long Crear(Prestamo prestamo);

        IReadOnlyList<Prestamo> ObtenerTodos();

        Prestamo? ObtenerPorId(long id);

        bool Actualizar(Prestamo prestamo);

        bool Eliminar(long id);

        bool RegistrarDevolucion(long id);

        int TotalPrestamos();

        int PrestamosActivos();
    }
}
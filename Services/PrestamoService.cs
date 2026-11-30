using System;
using System.Collections.Generic;
using System.Linq;
using BibliotecaConsola.Models;
using BibliotecaConsola.Repositories;

namespace BibliotecaConsola.Services
{
    public class PrestamoService
    {
        private readonly IPrestamoRepository _repositorio;

        public PrestamoService(IPrestamoRepository repositorio)
        {
            _repositorio = repositorio;
        }

        // Agregar préstamo
        public void AgregarPrestamo(Prestamo prestamo)
        {
            ValidarPrestamo(prestamo);

            // Pendiente: implementar transacción en la fase 7.
            throw new InvalidOperationException(
                "El registro de préstamos se habilitará " +
                "al implementar las transacciones.");
        }

        // Obtener todos los préstamos
        public List<Prestamo> ObtenerPrestamos()
        {
            return _repositorio.ObtenerTodos().ToList();
        }

        // Buscar por ID
        public Prestamo? BuscarPorId(int id)
        {
            return _repositorio.ObtenerPorId(id);
        }

        // Buscar por estado
        public List<Prestamo> BuscarPorEstado(
            EstadoPrestamo estado)
        {
            return _repositorio.ObtenerTodos()
                .Where(prestamo =>
                    prestamo.EstadoActual == estado)
                .ToList();
        }

        // Eliminar préstamo
        public bool EliminarPrestamo(int id)
        {
            Prestamo? prestamo = BuscarPorId(id);

            if (prestamo == null ||
                prestamo.EstadoActual != EstadoPrestamo.Devuelto)
            {
                return false;
            }

            return _repositorio.Eliminar(id);
        }

        // Ordenar por fecha de vencimiento
        public List<Prestamo> OrdenarPorFechaVencimiento()
        {
            return _repositorio.ObtenerTodos()
                .OrderBy(prestamo =>
                    prestamo.FechaVencimiento)
                .ToList();
        }

        // Registrar devolución
        public bool RegistrarDevolucion(int id)
        {
            Prestamo? prestamo = BuscarPorId(id);

            if (prestamo == null ||
                prestamo.EstadoActual == EstadoPrestamo.Devuelto)
            {
                return false;
            }

            // Pendiente: implementar transacción en la fase 7.
            throw new InvalidOperationException(
                "Las devoluciones se habilitarán " +
                "al implementar las transacciones.");
        }

        // KPI 1: Total de préstamos
        public int TotalPrestamos()
        {
            return _repositorio.TotalPrestamos();
        }

        // KPI 2: Préstamos activos
        public int PrestamosActivos()
        {
            return _repositorio.PrestamosActivos();
        }

        // KPI 3: Préstamos vencidos
        public int PrestamosVencidos()
        {
            return _repositorio.ObtenerTodos()
                .Count(prestamo =>
                    prestamo.EstadoActual ==
                    EstadoPrestamo.Vencido);
        }

        // KPI 4: Préstamos devueltos
        public int PrestamosDevueltos()
        {
            return _repositorio.ObtenerTodos()
                .Count(prestamo =>
                    prestamo.EstadoActual ==
                    EstadoPrestamo.Devuelto);
        }

        // KPI 5: Promedio de días de préstamo
        public double PromedioDiasPrestamo()
        {
            var prestamos = _repositorio.ObtenerTodos();

            if (prestamos.Count == 0)
            {
                return 0;
            }

            return prestamos.Average(prestamo =>
                prestamo.DiasTranscurridos());
        }

        // Validaciones de negocio
        private void ValidarPrestamo(Prestamo prestamo)
        {
            if (!prestamo.Libro.Disponible)
            {
                throw new InvalidOperationException(
                    "El libro no está disponible.");
            }

            if (!prestamo.Usuario.Activo)
            {
                throw new InvalidOperationException(
                    "El usuario está inactivo.");
            }

            if (prestamo.FechaVencimiento <=
                prestamo.FechaPrestamo)
            {
                throw new ArgumentException(
                    "La fecha de vencimiento no es válida.");
            }
        }
    }
}
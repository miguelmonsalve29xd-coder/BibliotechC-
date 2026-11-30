using System;
using System.Collections.Generic;
using System.Linq;
using BibliotecaConsola.Models;
using BibliotecaConsola.Repositories;
using Microsoft.Data.Sqlite;

namespace BibliotecaConsola.Services
{
    public class LibroService
    {
        private readonly ILibroRepository _repositorio;

        public LibroService(ILibroRepository repositorio)
        {
            _repositorio = repositorio;
        }

        // Agregar libro
       public void AgregarLibro(Libro libro)
{
    ValidarLibro(libro);

    try
    {
        long id = _repositorio.Crear(libro);

        libro.Id = checked((int)id);
    }
    catch (SqliteException ex)
        when (ex.SqliteErrorCode == 19 &&
            ex.SqliteExtendedErrorCode == 2067)
    {
        throw new InvalidOperationException(
            "Ya existe un libro registrado con ese ISBN.", ex);
    }
}

        // Obtener todos los libros
        public List<Libro> ObtenerLibros()
        {
            return _repositorio.ObtenerTodos().ToList();
        }

        // Buscar por ISBN
        public Libro? BuscarPorISBN(string isbn)
        {
            return _repositorio.ObtenerTodos()
                .FirstOrDefault(libro => libro.ISBN == isbn);
        }

        // Buscar por título
        public List<Libro> BuscarPorTitulo(string titulo)
        {
            return _repositorio.ObtenerTodos()
                .Where(libro =>
                    libro.Titulo.Contains(
                        titulo,
                        StringComparison.OrdinalIgnoreCase
                    )
                ).ToList();
        }

        // Buscar por autor
        public List<Libro> BuscarPorAutor(string autor)
        {
            return _repositorio.ObtenerTodos()
                .Where(libro =>
                    libro.Autor.Contains(
                        autor,
                        StringComparison.OrdinalIgnoreCase
                    )
                ).ToList();
        }

        // Actualizar libro
        public bool ActualizarLibro(Libro libro)
        {
            ValidarLibro(libro);

            return _repositorio.Actualizar(libro);
        }

        // Eliminar por ISBN
        public bool EliminarLibro(string isbn)
        {
            Libro? libro = BuscarPorISBN(isbn);

            if (libro != null)
            {
                return _repositorio.Eliminar(libro.Id);
            }

            return false;
        }

        // Ordenar por título
        public List<Libro> OrdenarPorTitulo()
        {
            return _repositorio.ObtenerTodos()
                .OrderBy(libro => libro.Titulo)
                .ToList();
        }

        // Ordenar por año
        public List<Libro> OrdenarPorAnio()
        {
            return _repositorio.ObtenerTodos()
                .OrderBy(libro => libro.Anio)
                .ToList();
        }

        // KPI 1: Total de libros
        public int TotalLibros()
        {
            return _repositorio.TotalLibros();
        }

        // KPI 2: Libros disponibles
        public int LibrosDisponibles()
        {
            return _repositorio.ObtenerTodos()
                .Count(libro => libro.Disponible);
        }

        // KPI 3: Libros prestados
        public int LibrosPrestados()
        {
            return _repositorio.ObtenerTodos()
                .Count(libro => !libro.Disponible);
        }

        // Validaciones de negocio
        private void ValidarLibro(Libro libro)
        {
            if (string.IsNullOrWhiteSpace(libro.ISBN))
            {
                throw new ArgumentException(
                    "El ISBN no puede estar vacío.");
            }

            if (string.IsNullOrWhiteSpace(libro.Titulo))
            {
                throw new ArgumentException(
                    "El título no puede estar vacío.");
            }

            if (string.IsNullOrWhiteSpace(libro.Autor))
            {
                throw new ArgumentException(
                    "El autor no puede estar vacío.");
            }

            if (string.IsNullOrWhiteSpace(libro.Categoria))
            {
                throw new ArgumentException(
                    "La categoría no puede estar vacía.");
            }

            if (libro.Anio <= 0 ||
                libro.Anio > DateTime.Today.Year)
            {
                throw new ArgumentException(
                    "El año del libro no es válido.");
            }
        }
    }
}
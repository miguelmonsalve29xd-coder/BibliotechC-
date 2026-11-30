using System;
using BibliotecaConsola.Exceptions;
using System.Collections.Generic;
using System.Globalization;
using Microsoft.Data.Sqlite;
using BibliotecaConsola.Models;
using Bibliotech.Data;

namespace BibliotecaConsola.Repositories
{
    public class PrestamoRepository : IPrestamoRepository
    {
        private readonly Database _database;

        public PrestamoRepository(Database database)
        {
            _database = database;
        }

        // CONSULTA BASE PARA RELACIONAR LAS TRES TABLAS
        private const string ConsultaBase = """
            SELECT
                p.id,
                p.fecha_prestamo,
                p.fecha_limite,
                p.fecha_devolucion,
                p.estado,

                l.id,
                l.isbn,
                l.titulo,
                l.autor,
                l.anio,
                l.categoria,
                l.disponible,

                u.id,
                u.documento,
                u.nombre,
                u.correo,
                u.telefono,
                u.activo

            FROM prestamos p
            INNER JOIN libros l ON p.libro_id = l.id
            INNER JOIN usuarios u ON p.usuario_id = u.id
            """;

        // CREAR PRÉSTAMO
        public long Crear(Prestamo prestamo)
{
    using var connection = _database.GetConnection();
    using var transaction = connection.BeginTransaction();

    try
    {
        // Verificar que el usuario esté activo
        using var verificarUsuario = connection.CreateCommand();

        verificarUsuario.Transaction = transaction;

        verificarUsuario.CommandText = """
            SELECT COUNT(*)
            FROM usuarios
            WHERE id = $usuarioId AND activo = 1;
            """;

        verificarUsuario.Parameters.AddWithValue(
            "$usuarioId", prestamo.Usuario.Id);

        int usuariosActivos = Convert.ToInt32(
            verificarUsuario.ExecuteScalar());

        if (usuariosActivos == 0)
        {
            throw new InvalidOperationException(
                "El usuario no existe o está inactivo.");
        }

        // 1. Registrar el préstamo
        using var insertar = connection.CreateCommand();

        insertar.Transaction = transaction;

        insertar.CommandText = """
            INSERT INTO prestamos
                (libro_id, usuario_id, fecha_prestamo,
                fecha_limite, fecha_devolucion, estado)
            VALUES
                ($libroId, $usuarioId, $fechaPrestamo,
                $fechaLimite, NULL, $estado)
            RETURNING id;
            """;

        insertar.Parameters.AddWithValue(
            "$libroId", prestamo.Libro.Id);

        insertar.Parameters.AddWithValue(
            "$usuarioId", prestamo.Usuario.Id);

        insertar.Parameters.AddWithValue(
            "$fechaPrestamo",
            prestamo.FechaPrestamo.ToString(
                "O", CultureInfo.InvariantCulture));

        insertar.Parameters.AddWithValue(
            "$fechaLimite",
            prestamo.FechaVencimiento.ToString(
                "O", CultureInfo.InvariantCulture));

        insertar.Parameters.AddWithValue(
            "$estado", EstadoPrestamo.Activo.ToString());

        long id = Convert.ToInt64(
            insertar.ExecuteScalar());

        // 2. Marcar el libro como no disponible
        using var actualizar = connection.CreateCommand();

        actualizar.Transaction = transaction;

        actualizar.CommandText = """
            UPDATE libros
            SET disponible = 0
            WHERE id = $libroId
            AND disponible = 1;
            """;

        actualizar.Parameters.AddWithValue(
            "$libroId", prestamo.Libro.Id);

        int filasAfectadas = actualizar.ExecuteNonQuery();

        if (filasAfectadas == 0)
        {
            throw new LibroNoDisponibleException(
                "El libro no está disponible para préstamo.");
        }

        // Confirmar todos los cambios
        transaction.Commit();

        return id;
    }
    catch
    {
        transaction.Rollback();
        throw;
    }
}

// OBTENER TODOS LOS PRÉSTAMOS
public IReadOnlyList<Prestamo> ObtenerTodos()
{
    List<Prestamo> prestamos = new List<Prestamo>();

    using var connection = _database.GetConnection();
    using var command = connection.CreateCommand();

    command.CommandText = ConsultaBase;

    using var reader = command.ExecuteReader();

    while (reader.Read())
    {
        prestamos.Add(MapearPrestamo(reader));
    }

    return prestamos;
}
        // OBTENER PRÉSTAMO POR ID
        public Prestamo? ObtenerPorId(long id)
        {
            using var connection = _database.GetConnection();
            using var command = connection.CreateCommand();

            command.CommandText = ConsultaBase + """

                WHERE p.id = $id;
                """;

            command.Parameters.AddWithValue("$id", id);

            using var reader = command.ExecuteReader();

            if (reader.Read())
            {
                return MapearPrestamo(reader);
            }

            return null;
        }

        // ACTUALIZAR PRÉSTAMO
        public bool Actualizar(Prestamo prestamo)
{
    if (prestamo.FechaVencimiento <= prestamo.FechaPrestamo)
    {
        throw new ArgumentException(
            "La fecha de vencimiento no es válida.");
    }

    using var connection = _database.GetConnection();
    using var command = connection.CreateCommand();

    command.CommandText = """
        UPDATE prestamos
        SET fecha_limite = $fechaLimite
        WHERE id = $id
        AND estado != $devuelto
        AND fecha_devolucion IS NULL;
        """;

    command.Parameters.AddWithValue(
        "$id", prestamo.Id);

    command.Parameters.AddWithValue(
        "$fechaLimite",
        prestamo.FechaVencimiento.ToString(
            "O", CultureInfo.InvariantCulture));

    command.Parameters.AddWithValue(
        "$devuelto", EstadoPrestamo.Devuelto.ToString());

    return command.ExecuteNonQuery() > 0;
}

        // ELIMINAR PRÉSTAMO DEVUELTO
        public bool Eliminar(long id)
        {
            using var connection = _database.GetConnection();
            using var command = connection.CreateCommand();

            command.CommandText = """
                DELETE FROM prestamos
                WHERE id = $id
                AND estado = $estado;
                """;

            command.Parameters.AddWithValue("$id", id);

            command.Parameters.AddWithValue(
                "$estado", EstadoPrestamo.Devuelto.ToString());

            return command.ExecuteNonQuery() > 0;
        }

        // REGISTRAR DEVOLUCIÓN CON TRANSACCIÓN
public bool RegistrarDevolucion(long id)
{
    using var connection = _database.GetConnection();
    using var transaction = connection.BeginTransaction();

    try
    {
        // Obtener el ID del libro asociado
        using var consultar = connection.CreateCommand();

        consultar.Transaction = transaction;

        consultar.CommandText = """
            SELECT libro_id
            FROM prestamos
            WHERE id = $id
            AND estado != $devuelto
            AND fecha_devolucion IS NULL;
            """;

        consultar.Parameters.AddWithValue("$id", id);

        consultar.Parameters.AddWithValue(
            "$devuelto", EstadoPrestamo.Devuelto.ToString());

        object? resultado = consultar.ExecuteScalar();

        if (resultado == null || resultado == DBNull.Value)
        {
            transaction.Rollback();
            return false;
        }

        long libroId = Convert.ToInt64(resultado);

        // 1. Actualizar el préstamo
        using var actualizarPrestamo = connection.CreateCommand();

        actualizarPrestamo.Transaction = transaction;

        actualizarPrestamo.CommandText = """
            UPDATE prestamos
            SET estado = $estado,
                fecha_devolucion = $fechaDevolucion
            WHERE id = $id
            AND fecha_devolucion IS NULL;
            """;

        actualizarPrestamo.Parameters.AddWithValue("$id", id);

        actualizarPrestamo.Parameters.AddWithValue(
            "$estado", EstadoPrestamo.Devuelto.ToString());

        actualizarPrestamo.Parameters.AddWithValue(
            "$fechaDevolucion",
            DateTime.Now.ToString(
                "O", CultureInfo.InvariantCulture));

        if (actualizarPrestamo.ExecuteNonQuery() == 0)
        {
            transaction.Rollback();
            return false;
        }

        // 2. Marcar el libro como disponible
        using var actualizarLibro = connection.CreateCommand();

        actualizarLibro.Transaction = transaction;

        actualizarLibro.CommandText = """
            UPDATE libros
            SET disponible = 1
            WHERE id = $libroId
            AND disponible = 0;
            """;

        actualizarLibro.Parameters.AddWithValue(
            "$libroId", libroId);

        if (actualizarLibro.ExecuteNonQuery() == 0)
        {
            throw new InvalidOperationException(
                "No se pudo actualizar la disponibilidad del libro.");
        }

        // Confirmar todos los cambios
        transaction.Commit();

        return true;
    }
    catch
    {
        transaction.Rollback();
        throw;
    }
}

        // KPI: TOTAL DE PRÉSTAMOS
        public int TotalPrestamos()
        {
            using var connection = _database.GetConnection();
            using var command = connection.CreateCommand();

            command.CommandText = """
                SELECT COUNT(*) FROM prestamos;
                """;

            return Convert.ToInt32(command.ExecuteScalar());
        }

        // KPI: PRÉSTAMOS ACTIVOS
        public int PrestamosActivos()
        {
            using var connection = _database.GetConnection();
            using var command = connection.CreateCommand();

            command.CommandText = """
                SELECT COUNT(*)
                FROM prestamos
                WHERE estado != $devuelto
                AND fecha_devolucion IS NULL
                AND date(fecha_limite) >= $hoy;
                """;

            command.Parameters.AddWithValue(
                "$devuelto", EstadoPrestamo.Devuelto.ToString());

            command.Parameters.AddWithValue(
                "$hoy", DateTime.Today.ToString(
                    "yyyy-MM-dd", CultureInfo.InvariantCulture));

            return Convert.ToInt32(command.ExecuteScalar());
        }

        // ASIGNAR PARÁMETROS SQL
        private void AsignarParametros(
            SqliteCommand command, Prestamo prestamo)
        {
            command.Parameters.AddWithValue(
                "$libroId", prestamo.Libro.Id);

            command.Parameters.AddWithValue(
                "$usuarioId", prestamo.Usuario.Id);

            command.Parameters.AddWithValue(
                "$fechaPrestamo",
                prestamo.FechaPrestamo.ToString(
                    "O", CultureInfo.InvariantCulture));

            command.Parameters.AddWithValue(
                "$fechaLimite",
                prestamo.FechaVencimiento.ToString(
                    "O", CultureInfo.InvariantCulture));

            command.Parameters.AddWithValue(
                "$fechaDevolucion",
                prestamo.FechaDevolucion.HasValue
                    ? (object)prestamo.FechaDevolucion.Value.ToString(
                        "O", CultureInfo.InvariantCulture)
                    : DBNull.Value);

            command.Parameters.AddWithValue(
                "$estado", prestamo.EstadoActual.ToString());
        }

        // MAPEAR LOS DATOS DE SQLITE
        private Prestamo MapearPrestamo(SqliteDataReader reader)
        {
            Libro libro = new Libro(
                reader.GetInt32(5),
                reader.GetString(6),
                reader.GetString(7),
                reader.GetString(8),
                reader.GetInt32(9),
                reader.GetString(10),
                reader.GetInt32(11) == 1
            );

            Usuario usuario = new Usuario(
                reader.GetInt32(12),
                reader.GetString(13),
                reader.GetString(14),
                reader.GetString(15),
                reader.GetString(16),
                reader.GetInt32(17) == 1
            );

            DateTime fechaPrestamo = DateTime.Parse(
                reader.GetString(1),
                CultureInfo.InvariantCulture,
                DateTimeStyles.RoundtripKind);

            DateTime fechaVencimiento = DateTime.Parse(
                reader.GetString(2),
                CultureInfo.InvariantCulture,
                DateTimeStyles.RoundtripKind);

            DateTime? fechaDevolucion = reader.IsDBNull(3)
                ? null
                : DateTime.Parse(
                    reader.GetString(3),
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.RoundtripKind);

            EstadoPrestamo estado = Enum.Parse<EstadoPrestamo>(
                reader.GetString(4));

            return new Prestamo(
                reader.GetInt32(0),
                libro,
                usuario,
                fechaPrestamo,
                fechaVencimiento,
                fechaDevolucion,
                estado
            );
        }
    }
}
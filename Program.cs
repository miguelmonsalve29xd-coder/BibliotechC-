using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BibliotecaConsola.Models;
using BibliotecaConsola.Services;
using BibliotecaConsola.Repositories;
using Bibliotech.Data;
using Microsoft.Data.Sqlite;
using BibliotecaConsola.Exceptions;

class Program
{
    static LibroService libroService = null!;
    static UsuarioService usuarioService = null!;
    static PrestamoService prestamoService = null!;

    static void Main()
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;

        try
        {
            Database database = new Database();

            database.Initialize();

            ILibroRepository libroRepository =
                new LibroRepository(database);

            IUsuarioRepository usuarioRepository =
                new UsuarioRepository(database);

            IPrestamoRepository prestamoRepository =
                new PrestamoRepository(database);

            libroService = new LibroService(libroRepository);

            usuarioService = new UsuarioService(usuarioRepository);

            prestamoService = new PrestamoService(prestamoRepository);

            Console.WriteLine(
                "Base de datos inicializada correctamente.");

            Pause();

            ShowMainMenu();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error del sistema: {ex.Message}");
        }
    }
    static void ShowMainMenu()
{
    bool running = true;

    while (running)
    {
        Limpiar();

        Console.WriteLine("========================================");
        Console.WriteLine("       SISTEMA DE BIBLIOTECA V2");
        Console.WriteLine("========================================");
        Console.WriteLine("1. Libros");
        Console.WriteLine("2. Usuarios");
        Console.WriteLine("3. Préstamos");
        Console.WriteLine("4. Búsquedas y reportes");
        Console.WriteLine("5. Información de la base de datos");
        Console.WriteLine("6. Salir");
        Console.WriteLine("========================================");

        try
        {
            switch (ReadOption(1, 6))
            {
                case 1:
                    ShowBooksMenu();
                    break;

                case 2:
                    ShowUsersMenu();
                    break;

                case 3:
                    ShowLoansMenu();
                    break;

                case 4:
                    ShowSearchReportsMenu();
                    break;

                case 5:
                    MostrarInformacionDatabase();
                    Pause();
                    break;

                case 6:
                    running = false;
                    break;
            }
        }
        catch (LibroNoDisponibleException ex)
{
    Console.WriteLine($"Error: {ex.Message}");
    Pause();
}
catch (SqliteException ex)
    when (ex.SqliteErrorCode == 19)
{
    Console.WriteLine(
        "La operación no se pudo realizar porque " +
        "incumple una restricción de la base de datos.");

    Pause();
}
catch (SqliteException ex)
    when (ex.SqliteErrorCode == 5 ||
          ex.SqliteErrorCode == 6)
{
    Console.WriteLine(
        "La base de datos está ocupada. Intenta nuevamente.");

    Pause();
}
catch (SqliteException ex)
{
    Console.WriteLine($"Error de base de datos: {ex.Message}");
    Pause();
}
catch (ArgumentException ex)
{
    Console.WriteLine($"Datos inválidos: {ex.Message}");
    Pause();
}
catch (InvalidOperationException ex)
{
    Console.WriteLine($"Operación no permitida: {ex.Message}");
    Pause();
}
catch (Exception ex)
{
    Console.WriteLine($"Error inesperado: {ex.Message}");
    Pause();
}
    }

    Console.WriteLine("Programa finalizado.");
}
    
    // ======================== LIBROS ========================
    static void ShowBooksMenu()
    {
        while (true)
        {
            Limpiar();
            Console.WriteLine("========== MENÚ DE LIBROS ==========");
            Console.WriteLine("1. Registrar libro");
            Console.WriteLine("2. Listar libros");
            Console.WriteLine("3. Ver detalle por ID/ISBN");
            Console.WriteLine("4. Actualizar libro");
            Console.WriteLine("5. Eliminar libro");
            Console.WriteLine("6. Volver al menú principal");
            int opcion = ReadOption(1, 6);
            if (opcion == 6) return;
            Limpiar();
            switch (opcion)
            {
                case 1: RegisterBook(); break;
                case 2: ListBooksMenu(); break;
                case 3: ViewBookDetail(); break;
                case 4: UpdateBookMenu(); break;
                case 5: DeleteBook(); break;
            }
            if (opcion != 2) Pause(); // El submenú de listados ya hace sus propias pausas.
        }
    }

    static void RegisterBook()
{
    Console.WriteLine("=== REGISTRAR LIBRO ===");

    string isbn = LeerTexto("ISBN: ");

    if (libroService.BuscarPorISBN(isbn) != null)
    {
        Console.WriteLine("Ese ISBN ya está registrado.");
        return;
    }

    string titulo = LeerTexto("Título: ");
    string autor = LeerTexto("Autor: ");
    int anio = LeerEntero("Año: ", 1, DateTime.Today.Year);
    string categoria = LeerTexto("Categoría: ");

    Libro libro = new Libro(
        0, isbn, titulo, autor, anio, categoria);

    libroService.AgregarLibro(libro);

    Console.WriteLine(
        $"Libro registrado correctamente con ID {libro.Id}.");
}

    static void ListBooksMenu()
    {
        while (true)
        {
            Limpiar();
            Console.WriteLine("========== LISTAR LIBROS ==========");
            Console.WriteLine("1. Listar todos");
            Console.WriteLine("2. Listar disponibles");
            Console.WriteLine("3. Listar prestados");
            Console.WriteLine("4. Ordenar por título");
            Console.WriteLine("5. Ordenar por año");
            Console.WriteLine("6. Volver");
            int opcion = ReadOption(1, 6);
            if (opcion == 6) return;
            Limpiar();
            switch (opcion)
            {
                case 1: ListBooksAll(); break;
                case 2: ListBooksAvailable(); break;
                case 3: ListBooksBorrowed(); break;
                case 4: MostrarLibros("=== LIBROS ORDENADOS POR TÍTULO ===", libroService.OrdenarPorTitulo()); break;
                case 5: MostrarLibros("=== LIBROS ORDENADOS POR AÑO ===", libroService.OrdenarPorAnio()); break;
            }
            Pause();
        }
    }

    static void ListBooksAll() => MostrarLibros("=== TODOS LOS LIBROS ===", libroService.ObtenerLibros());
    static void ListBooksAvailable() => MostrarLibros("=== LIBROS DISPONIBLES ===", libroService.ObtenerLibros().Where(l => l.Disponible));
    static void ListBooksBorrowed() => MostrarLibros("=== LIBROS PRESTADOS ===", libroService.ObtenerLibros().Where(l => !l.Disponible));

    static void MostrarLibros(string titulo, IEnumerable<Libro> libros)
    {
        Console.WriteLine(titulo);
        var lista = libros.ToList();
        if (lista.Count == 0) Console.WriteLine("No hay libros para mostrar.");
        foreach (Libro libro in lista)
            Console.WriteLine($"{libro.ResumenCorto()} | Año: {libro.Anio} | Disponible: {(libro.Disponible ? "Sí" : "No")}");
    }

    static Libro? BuscarLibroEntrada()
    {
        string dato = LeerTexto("Ingresa ID o ISBN del libro: ");
        return libroService.ObtenerLibros().FirstOrDefault(l => l.ISBN.Equals(dato, StringComparison.OrdinalIgnoreCase) || l.Id.ToString() == dato);
    }

    static void ViewBookDetail()
    {
        Console.WriteLine("=== DETALLE DE LIBRO ===");
        Libro? libro = BuscarLibroEntrada();
        Console.WriteLine(libro == null ? "Libro no encontrado." : libro.DetalleCompleto());
    }

    static void UpdateBookMenu()
    {
        Console.WriteLine("=== ACTUALIZAR LIBRO ===");
        Libro? libro = BuscarLibroEntrada();
        if (libro == null) { Console.WriteLine("Libro no encontrado."); return; }
        Console.WriteLine("1. Editar título");
        Console.WriteLine("2. Editar autor");
        Console.WriteLine("3. Editar año y categoría");
        Console.WriteLine("4. Cancelar");
        switch (ReadOption(1, 4))
        {
            case 1: libro.Titulo = LeerTexto("Nuevo título: "); break;
            case 2: libro.Autor = LeerTexto("Nuevo autor: "); break;
            case 3:
                libro.Anio = LeerEntero("Nuevo año: ", 1, DateTime.Today.Year);
                libro.Categoria = LeerTexto("Nueva categoría: ");
                break;
            case 4: return;
        }
        if (libroService.ActualizarLibro(libro))
{
    Console.WriteLine("Libro actualizado correctamente.");
}
else
{
    Console.WriteLine("No se pudo actualizar el libro.");
}
    }

    static void DeleteBook()
    {
        Console.WriteLine("=== ELIMINAR LIBRO ===");
        Libro? libro = BuscarLibroEntrada();
        if (libro == null) { Console.WriteLine("Libro no encontrado."); return; }
        if (prestamoService.ObtenerPrestamos().Any(p => p.Libro.Id == libro.Id))
        {
            Console.WriteLine("No se puede eliminar: el libro aparece en el historial de préstamos.");
            return;
        }
        if (!LeerSiNo($"¿Eliminar '{libro.Titulo}'? (S/N): ")) return;
        Console.WriteLine(libroService.EliminarLibro(libro.ISBN) ? "Libro eliminado correctamente." : "No se pudo eliminar el libro.");
    }

    // ======================== USUARIOS ========================
    static void ShowUsersMenu()
    {
        while (true)
        {
            Limpiar();
            Console.WriteLine("========== MENÚ DE USUARIOS ==========");
            Console.WriteLine("1. Registrar usuario");
            Console.WriteLine("2. Listar usuarios");
            Console.WriteLine("3. Ver detalle por ID/documento");
            Console.WriteLine("4. Actualizar usuario");
            Console.WriteLine("5. Eliminar usuario");
            Console.WriteLine("6. Volver al menú principal");
            int opcion = ReadOption(1, 6);
            if (opcion == 6) return;
            Limpiar();
            switch (opcion)
            {
                case 1: RegisterUser(); break;
                case 2: ListUsers(); break;
                case 3: ViewUserDetail(); break;
                case 4: UpdateUserMenu(); break;
                case 5: DeleteUser(); break;
            }
            if (opcion != 2) Pause();
        }
    }

    static void RegisterUser()
{
    Console.WriteLine("=== REGISTRAR USUARIO ===");

    string documento = LeerTexto("Documento: ");

    if (usuarioService.BuscarPorDocumento(documento) != null)
    {
        Console.WriteLine("Ese documento ya está registrado.");
        return;
    }

    string nombre = LeerTexto("Nombre: ");
    string correo = LeerTexto("Correo: ");
    string telefono = LeerTexto("Teléfono: ");

    Usuario usuario = new Usuario(
        0, documento, nombre, correo, telefono);

    usuarioService.AgregarUsuario(usuario);

    Console.WriteLine(
        $"Usuario registrado correctamente con ID {usuario.Id}.");
}

    static void ListUsers()
    {
        while (true)
        {
            Limpiar();
            Console.WriteLine("========== LISTAR USUARIOS ==========");
            Console.WriteLine("1. Todos los usuarios");
            Console.WriteLine("2. Usuarios activos (disponibles)");
            Console.WriteLine("3. Usuarios inactivos");
            Console.WriteLine("4. Ordenar por nombre");
            Console.WriteLine("5. Volver");
            int opcion = ReadOption(1, 5);
            if (opcion == 5) return;
            Limpiar();
            var usuarios = usuarioService.ObtenerUsuarios();
            switch (opcion)
            {
                case 1: MostrarUsuarios("=== TODOS LOS USUARIOS ===", usuarios); break;
                case 2: MostrarUsuarios("=== USUARIOS ACTIVOS ===", usuarios.Where(u => u.Activo)); break;
                case 3: MostrarUsuarios("=== USUARIOS INACTIVOS ===", usuarios.Where(u => !u.Activo)); break;
                case 4: MostrarUsuarios("=== USUARIOS ORDENADOS POR NOMBRE ===", usuarioService.OrdenarPorNombre()); break;
            }
            Pause();
        }
    }

    static void MostrarUsuarios(string titulo, IEnumerable<Usuario> usuarios)
    {
        Console.WriteLine(titulo);
        var lista = usuarios.ToList();
        if (lista.Count == 0) Console.WriteLine("No hay usuarios para mostrar.");
        foreach (Usuario usuario in lista)
            Console.WriteLine($"{usuario.ResumenCorto()} | Activo: {(usuario.Activo ? "Sí" : "No")}");
    }

    static Usuario? BuscarUsuarioEntrada()
    {
        string dato = LeerTexto("Ingresa ID o documento del usuario: ");
        return usuarioService.ObtenerUsuarios().FirstOrDefault(u => u.Documento == dato || u.Id.ToString() == dato);
    }

    static void ViewUserDetail()
    {
        Console.WriteLine("=== DETALLE DE USUARIO ===");
        Usuario? usuario = BuscarUsuarioEntrada();
        Console.WriteLine(usuario == null ? "Usuario no encontrado." : usuario.DetalleCompleto());
    }

    static void UpdateUserMenu()
    {
        Console.WriteLine("=== ACTUALIZAR USUARIO ===");
        Usuario? usuario = BuscarUsuarioEntrada();
        if (usuario == null) { Console.WriteLine("Usuario no encontrado."); return; }
        Console.WriteLine("1. Editar nombre");
        Console.WriteLine("2. Editar contacto");
        Console.WriteLine("3. Activar / Desactivar");
        Console.WriteLine("4. Cancelar");
        switch (ReadOption(1, 4))
        {
            case 1: usuario.Nombre = LeerTexto("Nuevo nombre: "); break;
            case 2:
                usuario.Correo = LeerTexto("Nuevo correo: ");
                usuario.Telefono = LeerTexto("Nuevo teléfono: ");
                break;
            case 3: usuario.Activo = !usuario.Activo; break;
            case 4: return;
        }
        if (usuarioService.ActualizarUsuario(usuario))
{
    Console.WriteLine("Usuario actualizado correctamente.");
}
else
{
    Console.WriteLine("No se pudo actualizar el usuario.");
}
    }

    static void DeleteUser()
    {
        Console.WriteLine("=== ELIMINAR USUARIO ===");
        Usuario? usuario = BuscarUsuarioEntrada();
        if (usuario == null) { Console.WriteLine("Usuario no encontrado."); return; }
        if (prestamoService.ObtenerPrestamos().Any(p => p.Usuario.Id == usuario.Id))
        {
            Console.WriteLine("No se puede eliminar: el usuario aparece en el historial de préstamos.");
            return;
        }
        if (!LeerSiNo($"¿Eliminar a {usuario.Nombre}? (S/N): ")) return;
        Console.WriteLine(usuarioService.EliminarUsuario(usuario.Documento) ? "Usuario eliminado correctamente." : "No se pudo eliminar el usuario.");
    }

    // ======================== PRÉSTAMOS ========================
    static void ShowLoansMenu()
    {
        while (true)
        {
            Limpiar();
            Console.WriteLine("========== MENÚ DE PRÉSTAMOS ==========");
            Console.WriteLine("1. Crear préstamo");
            Console.WriteLine("2. Listar préstamos");
            Console.WriteLine("3. Ver detalle de préstamo");
            Console.WriteLine("4. Registrar devolución");
            Console.WriteLine("5. Eliminar préstamo devuelto");
            Console.WriteLine("6. Volver al menú principal");
            int opcion = ReadOption(1, 6);
            if (opcion == 6) return;
            Limpiar();
            switch (opcion)
            {
                case 1: CreateLoan(); break;
                case 2: ListLoansMenu(); break;
                case 3: ViewLoanDetail(); break;
                case 4: RegisterReturn(); break;
                case 5: DeleteLoan(); break;
            }
            if (opcion != 2) Pause();
        }
    }

    static void CreateLoan()
{
    Console.WriteLine("=== CREAR PRÉSTAMO ===");

    Libro? libro = BuscarLibroEntrada();

    if (libro == null)
    {
        Console.WriteLine("Libro no encontrado.");
        return;
    }

    if (!libro.Disponible)
    {
        Console.WriteLine("El libro no está disponible.");
        return;
    }

    Usuario? usuario = BuscarUsuarioEntrada();

    if (usuario == null)
    {
        Console.WriteLine("Usuario no encontrado.");
        return;
    }

    if (!usuario.Activo)
    {
        Console.WriteLine("El usuario está inactivo.");
        return;
    }

    int dias = LeerEntero(
        "Días del préstamo (1 a 365): ", 1, 365);

    Prestamo prestamo = new Prestamo(
        0,
        libro,
        usuario,
        DateTime.Today,
        DateTime.Today.AddDays(dias)
    );

    prestamoService.AgregarPrestamo(prestamo);

    Console.WriteLine(
        $"Préstamo registrado con ID {prestamo.Id}.");

    Console.WriteLine(
        $"Vence el {prestamo.FechaVencimiento:dd/MM/yyyy}.");
}

    static void ListLoansMenu()
    {
        while (true)
        {
            Limpiar();
            Console.WriteLine("========== LISTAR PRÉSTAMOS ==========");
            Console.WriteLine("1. Listar todos");
            Console.WriteLine("2. Listar activos");
            Console.WriteLine("3. Listar vencidos");
            Console.WriteLine("4. Listar devueltos (cerrados)");
            Console.WriteLine("5. Ordenar por fecha de vencimiento");
            Console.WriteLine("6. Volver");
            int opcion = ReadOption(1, 6);
            if (opcion == 6) return;
            Limpiar();
            switch (opcion)
            {
                case 1: MostrarPrestamos("=== TODOS LOS PRÉSTAMOS ===", prestamoService.ObtenerPrestamos()); break;
                case 2: MostrarPrestamos("=== PRÉSTAMOS ACTIVOS ===", prestamoService.BuscarPorEstado(EstadoPrestamo.Activo)); break;
                case 3: MostrarPrestamos("=== PRÉSTAMOS VENCIDOS ===", prestamoService.BuscarPorEstado(EstadoPrestamo.Vencido)); break;
                case 4: MostrarPrestamos("=== PRÉSTAMOS DEVUELTOS ===", prestamoService.BuscarPorEstado(EstadoPrestamo.Devuelto)); break;
                case 5: MostrarPrestamos("=== PRÉSTAMOS ORDENADOS POR VENCIMIENTO ===", prestamoService.OrdenarPorFechaVencimiento()); break;
            }
            Pause();
        }
    }

    static void MostrarPrestamos(string titulo, IEnumerable<Prestamo> prestamos)
    {
        Console.WriteLine(titulo);
        var lista = prestamos.ToList();
        if (lista.Count == 0) Console.WriteLine("No hay préstamos para mostrar.");
        foreach (Prestamo prestamo in lista) Console.WriteLine($"{prestamo.ResumenCorto()} | Vence: {prestamo.FechaVencimiento:dd/MM/yyyy}");
    }

    static void ViewLoanDetail()
    {
        Console.WriteLine("=== DETALLE DE PRÉSTAMO ===");
        int id = LeerEntero("ID del préstamo: ", 1);
        Prestamo? prestamo = prestamoService.BuscarPorId(id);
        Console.WriteLine(prestamo == null ? "Préstamo no encontrado." : prestamo.DetalleCompleto());
    }

    static void RegisterReturn()
    {
        Console.WriteLine("=== REGISTRAR DEVOLUCIÓN ===");
        int id = LeerEntero("ID del préstamo: ", 1);
        Console.WriteLine(prestamoService.RegistrarDevolucion(id)
            ? "Devolución registrada. El libro vuelve a estar disponible."
            : "Préstamo inexistente o ya devuelto.");
    }

    static void DeleteLoan()
    {
        Console.WriteLine("=== ELIMINAR PRÉSTAMO ===");
        int id = LeerEntero("ID del préstamo: ", 1);
        Prestamo? prestamo = prestamoService.BuscarPorId(id);
        if (prestamo == null) { Console.WriteLine("Préstamo no encontrado."); return; }
        if (prestamo.EstadoActual != EstadoPrestamo.Devuelto)
        {
            Console.WriteLine("Primero debes registrar la devolución. No se elimina un préstamo en curso o vencido.");
            return;
        }
        if (!LeerSiNo("¿Eliminar el préstamo devuelto del historial? (S/N): ")) return;
        Console.WriteLine(prestamoService.EliminarPrestamo(id) ? "Préstamo eliminado correctamente." : "No se pudo eliminar.");
    }

    // ======================== BÚSQUEDAS Y REPORTES ========================
    static void ShowSearchReportsMenu()
    {
        while (true)
        {
            Limpiar();
            Console.WriteLine("======= BÚSQUEDAS Y REPORTES =======");
            Console.WriteLine("1. Buscar libro");
            Console.WriteLine("2. Buscar usuario");
            Console.WriteLine("3. Reportes");
            Console.WriteLine("4. Volver al menú principal");
            int opcion = ReadOption(1, 4);
            if (opcion == 4) return;
            Limpiar();
            switch (opcion)
            {
                case 1: SearchBook(); break;
                case 2: SearchUser(); break;
                case 3: ReportsMenu(); break;
            }
            if (opcion != 3) Pause();
        }
    }

    static void SearchBook()
    {
        Console.WriteLine("=== BUSCAR LIBROS ===");
        Console.WriteLine("1. Por título");
        Console.WriteLine("2. Por autor");
        Console.WriteLine("3. Por ID o ISBN");
        Console.WriteLine("4. Por categoría");
        int opcion = ReadOption(1, 4);
        if (opcion == 3)
        {
            Libro? libro = BuscarLibroEntrada();
            if (libro == null) Console.WriteLine("Libro no encontrado.");
            else MostrarLibros("=== RESULTADO ===", new[] { libro });
            return;
        }
        string busqueda = LeerTexto("Texto para buscar: ");
        IEnumerable<Libro> resultado = opcion switch
        {
            1 => libroService.BuscarPorTitulo(busqueda),
            2 => libroService.BuscarPorAutor(busqueda),
            _ => libroService.ObtenerLibros().Where(l => l.Categoria.Contains(busqueda, StringComparison.OrdinalIgnoreCase))
        };
        MostrarLibros("=== RESULTADOS DE LIBROS ===", resultado);
    }

    static void SearchUser()
    {
        Console.WriteLine("=== BUSCAR USUARIOS ===");
        Console.WriteLine("1. Por nombre");
        Console.WriteLine("2. Por ID o documento");
        int opcion = ReadOption(1, 2);
        if (opcion == 1)
            MostrarUsuarios("=== RESULTADOS ===", usuarioService.BuscarPorNombre(LeerTexto("Nombre: ")));
        else
        {
            Usuario? usuario = BuscarUsuarioEntrada();
            if (usuario == null) Console.WriteLine("Usuario no encontrado.");
            else MostrarUsuarios("=== RESULTADO ===", new[] { usuario });
        }
    }

    static void ReportsMenu()
    {
        while (true)
        {
            Limpiar();
            Console.WriteLine("========== REPORTES ==========");
            Console.WriteLine("1. Reporte por usuario");
            Console.WriteLine("2. Reporte por libro");
            Console.WriteLine("3. Préstamos vencidos");
            Console.WriteLine("4. Resumen general / KPIs");
            Console.WriteLine("5. Volver");
            int opcion = ReadOption(1, 5);
            if (opcion == 5) return;
            Limpiar();
            switch (opcion)
            {
                case 1: ReportByUser(); break;
                case 2: ReportByBook(); break;
                case 3: MostrarPrestamos("=== PRÉSTAMOS VENCIDOS ===", prestamoService.BuscarPorEstado(EstadoPrestamo.Vencido)); break;
                case 4: ReportSummary(); break;
            }
            Pause();
        }
    }

    static void ReportByUser()
    {
        Console.WriteLine("=== REPORTE POR USUARIO ===");
        Usuario? usuario = BuscarUsuarioEntrada();
        if (usuario == null) { Console.WriteLine("Usuario no encontrado."); return; }
        MostrarPrestamos($"=== PRÉSTAMOS DE {usuario.Nombre} ===", prestamoService.ObtenerPrestamos().Where(p => p.Usuario.Id == usuario.Id));
    }

    static void ReportByBook()
    {
        Console.WriteLine("=== REPORTE POR LIBRO ===");
        Libro? libro = BuscarLibroEntrada();
        if (libro == null) { Console.WriteLine("Libro no encontrado."); return; }
        MostrarPrestamos($"=== PRÉSTAMOS DE {libro.Titulo} ===", prestamoService.ObtenerPrestamos().Where(p => p.Libro.Id == libro.Id));
    }

    static void ReportSummary()
    {
        Console.WriteLine("========== KPIs DE BIBLIOTECA ==========");
        Console.WriteLine("=== LIBROS ===");
        Console.WriteLine($"Total: {libroService.TotalLibros()}");
        Console.WriteLine($"Disponibles: {libroService.LibrosDisponibles()}");
        Console.WriteLine($"Prestados: {libroService.LibrosPrestados()}");
        Console.WriteLine("=== USUARIOS ===");
        Console.WriteLine($"Total: {usuarioService.TotalUsuarios()}");
        Console.WriteLine($"Activos: {usuarioService.UsuariosActivos()}");
        Console.WriteLine($"Inactivos: {usuarioService.UsuariosInactivos()}");
        Console.WriteLine("=== PRÉSTAMOS ===");
        Console.WriteLine($"Total: {prestamoService.TotalPrestamos()}");
        Console.WriteLine($"Activos: {prestamoService.PrestamosActivos()}");
        Console.WriteLine($"Vencidos: {prestamoService.PrestamosVencidos()}");
        Console.WriteLine($"Devueltos: {prestamoService.PrestamosDevueltos()}");
        Console.WriteLine($"Promedio de días transcurridos: {prestamoService.PromedioDiasPrestamo():F2}");
    }

   // ======================== PERSISTENCIA SQLITE ========================

static void MostrarInformacionDatabase()
{
    string rutaDatabase = Path.Combine(
        Environment.GetFolderPath(
            Environment.SpecialFolder.LocalApplicationData),
        "Bibliotech",
        "biblioteca.db"
    );

    Console.WriteLine("=== INFORMACIÓN DE LA BASE DE DATOS ===");
    Console.WriteLine("Motor: SQLite");
    Console.WriteLine($"Ubicación: {rutaDatabase}");
    Console.WriteLine($"Archivo existente: {File.Exists(rutaDatabase)}");
    Console.WriteLine("Los cambios se guardan automáticamente.");
}
    // ======================== AYUDAS ========================
    static void Limpiar()
    {
        if (!Console.IsOutputRedirected) Console.Clear();
    }

    static void Pause()
    {
        Console.WriteLine("\nPresiona ENTER para continuar...");
        Console.ReadLine();
    }

    static int ReadOption(int min, int max) => LeerEntero("Selecciona una opción: ", min, max);

    static int LeerEntero(string mensaje, int minimo, int maximo = int.MaxValue)
    {
        while (true)
        {
            Console.Write(mensaje);
            string? entrada = Console.ReadLine();
            if (int.TryParse(entrada, out int valor) && valor >= minimo && valor <= maximo) return valor;
            Console.WriteLine($"Ingresa un número entero entre {minimo} y {maximo}.");
        }
    }

    static string LeerTexto(string mensaje)
    {
        while (true)
        {
            Console.Write(mensaje);
            string valor = (Console.ReadLine() ?? "").Trim();
            if (!string.IsNullOrWhiteSpace(valor)) return valor;
            Console.WriteLine("El campo no puede estar vacío.");
        }
    }

    static bool LeerSiNo(string mensaje)
    {
        while (true)
        {
            Console.Write(mensaje);
            string respuesta = (Console.ReadLine() ?? "").Trim().ToUpperInvariant();
            if (respuesta == "S") return true;
            if (respuesta == "N") return false;
            Console.WriteLine("Respuesta inválida. Escribe S o N.");
        }
    }

    
}
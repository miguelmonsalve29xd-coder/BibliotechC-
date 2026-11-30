using System;

namespace BibliotecaConsola.Exceptions
{
    public class LibroNoDisponibleException : Exception
    {
        public LibroNoDisponibleException(string mensaje)
            : base(mensaje)
        {
        }
    }
}
using System;
using System.Collections.Generic;

namespace Medicines.Domain.Exceptions
{
    public class ValidationException : Exception
    {
        public Dictionary<string, string> Errors { get; }

        // Constructor 1: Solo recibe errores (usa un mensaje por defecto)
        // Este es el que ya tenías
        public ValidationException(Dictionary<string, string> errors)
            : base("Error de validación")
        {
            Errors = errors;
        }

        // Constructor 2: Recibe mensaje personalizado + errores
        // ESTE ES EL QUE TE FALTABA para solucionar el error de "2 argumentos"
        public ValidationException(string message, Dictionary<string, string> errors)
            : base(message)
        {
            Errors = errors;
        }
    }
}
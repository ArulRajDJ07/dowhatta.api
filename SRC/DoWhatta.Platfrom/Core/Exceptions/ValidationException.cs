using System;
using System.Collections.Generic;

namespace DoWhatta.Platform.Core.Exceptions
{
    public sealed class ValidationExceptionHandler : AppException
    {
        public ValidationExceptionHandler(IReadOnlyDictionary<string, string[]> errorsDictionary)
            : base("Validation Failure", "One or more validation errors occurred")
        {
            ErrorDictionary = errorsDictionary ?? throw new ArgumentNullException(nameof(errorsDictionary));
        }

        public IReadOnlyDictionary<string, string[]> ErrorDictionary { get; }
    }

    public abstract class AppException : Exception
    {
        protected AppException(string title, string message, Exception? innerException = null)
            : base(message, innerException)
        {
            Title = title ?? throw new ArgumentNullException(nameof(title));
        }

        public string Title { get; }
    }
}
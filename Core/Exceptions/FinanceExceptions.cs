namespace FinanzasPersonal.Core.Exceptions
{
    public class FinanceException : Exception
    {
        public string OperationName { get; }
        public FinanceException(string message) : base(message) { }
        public FinanceException(string message, string operationName) : base(message) { OperationName = operationName; }
        public FinanceException(string message, Exception inner, string operationName) : base(message, inner) { OperationName = operationName; }
    }

    public class ValidationException : FinanceException
    {
        public ValidationException(string message) : base(message, "Validation") { }
        public ValidationException(string message, string field) : base($"{field}: {message}", "Validation") { }
    }

    public class DataAccessException : FinanceException
    {
        public DataAccessException(string message, Exception inner) : base(message, inner, "DataAccess") { }
        public DataAccessException(string message, string query, Exception inner) : base($"{message} [Query: {query}]", inner, "DataAccess") { }
    }

    public class ImportException : FinanceException
    {
        public string FilePath { get; }
        public ImportException(string message, string filePath) : base(message, "Import") { FilePath = filePath; }
        public ImportException(string message, string filePath, Exception inner) : base(message, inner, "Import") { FilePath = filePath; }
    }

    public class ExportException : FinanceException
    {
        public string FilePath { get; }
        public ExportException(string message, string filePath) : base(message, "Export") { FilePath = filePath; }
        public ExportException(string message, string filePath, Exception inner) : base(message, inner, "Export") { FilePath = filePath; }
    }

    public class ServiceException : FinanceException
    {
        public ServiceException(string message, string serviceName) : base(message, serviceName) { }
        public ServiceException(string message, string serviceName, Exception inner) : base(message, inner, serviceName) { }
    }
}

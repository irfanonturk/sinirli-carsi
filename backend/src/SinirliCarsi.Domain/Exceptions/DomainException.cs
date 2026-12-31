namespace SinirliCarsi.Domain.Exceptions;

public class DomainException : Exception
{
    public DomainException(string message) : base(message) { }
}

public class InsufficientStockException : DomainException
{
    public InsufficientStockException(string productName, int available, int requested)
        : base($"'{productName}' için yetersiz stok. Mevcut: {available}, İstenen: {requested}.")
    {
    }
}

namespace MiniShop.Core.Exceptions;

public class NotFoundException : Exception
{
    public NotFoundException(string message) : base(message) { }
    
    public NotFoundException(string entityName, int id) 
        : base($"{entityName} with Id {id} not found") { }
}

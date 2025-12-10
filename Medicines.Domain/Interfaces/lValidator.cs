
using FluentResults;

namespace Medicines.Domain.Interfaces
{
    public interface IValidator<T>
    {
        Result Validate(T entity);
    }
}
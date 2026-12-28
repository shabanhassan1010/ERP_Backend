#region
using FluentValidation;
using MediatR;
#endregion

namespace ErpSystem.Application.Behaviors;

// MediatR runs this before every handler: if the request has a validator and it refuses, the handler never starts.
public class ValidationBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse> where TRequest : notnull
{
    private readonly IEnumerable<IValidator<TRequest>> _validators;

    public ValidationBehavior(IEnumerable<IValidator<TRequest>> validators)
    {
        _validators = validators;
    }

    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        foreach (var validator in _validators)
            await validator.ValidateAndThrowAsync(request, cancellationToken);   // throws ValidationException, which becomes 400

        return await next();
    }
}

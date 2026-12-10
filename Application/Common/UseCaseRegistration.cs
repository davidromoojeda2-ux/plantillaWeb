using System.Reflection;
using Application.Security;
using Microsoft.Extensions.DependencyInjection;

namespace Application.Common;

/// <summary>
/// Registra los handlers de un ensamblado envueltos en los decoradores comunes (ADR-002). Se hace a mano,
/// sin Scrutor, porque la capa de aplicación solo depende de <c>Microsoft.Extensions.*</c>.
/// Orden de ejecución: logging → permiso → excepciones de dominio → handler.
/// </summary>
public static class UseCaseRegistration
{
    public static IServiceCollection AddUseCases(this IServiceCollection services, Assembly assembly)
    {
        var handlers = assembly.GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false, IsGenericTypeDefinition: false })
            .SelectMany(t => t.GetInterfaces()
                .Where(i => i.IsGenericType && IsHandlerInterface(i.GetGenericTypeDefinition()))
                .Select(i => (Implementation: t, Service: i)));

        foreach (var (implementation, service) in handlers)
        {
            var args = service.GetGenericArguments();
            var isCommand = service.GetGenericTypeDefinition() == typeof(ICommandHandler<,>);
            var exceptionDecorator = (isCommand ? typeof(DomainExceptionCommandDecorator<,>) : typeof(DomainExceptionQueryDecorator<,>))
                .MakeGenericType(args);
            var loggingDecorator = (isCommand ? typeof(LoggingCommandDecorator<,>) : typeof(LoggingQueryDecorator<,>))
                .MakeGenericType(args);

            var authorizationDecorator = (isCommand ? typeof(AuthorizationCommandDecorator<,>) : typeof(AuthorizationQueryDecorator<,>))
                .MakeGenericType(args);
            var permission = args[0].GetCustomAttribute<RequiresPermissionAttribute>()?.Permission;

            services.AddScoped(implementation);
            services.AddScoped(service, sp =>
            {
                var handler = sp.GetRequiredService(implementation);
                var translated = ActivatorUtilities.CreateInstance(sp, exceptionDecorator, handler);
                if (permission is { } required)
                    translated = ActivatorUtilities.CreateInstance(sp, authorizationDecorator, translated, required);
                return ActivatorUtilities.CreateInstance(sp, loggingDecorator, translated);
            });
        }

        return services;
    }

    private static bool IsHandlerInterface(Type definition) =>
        definition == typeof(ICommandHandler<,>) || definition == typeof(IQueryHandler<,>);
}

namespace Application.Models;

/// <summary>Marker interfaces used as C# return types for union-returning resolvers.
/// BindRuntimeType maps these interfaces to their SDL union type names, allowing
/// HotChocolate to look up the existing SDL union type at schema-build time without
/// auto-creating a conflicting new type.</summary>

public interface ISendingIdentityResult { }

public interface IDeleteSendingIdentityResult { }

public interface IEmailNotificationResult { }

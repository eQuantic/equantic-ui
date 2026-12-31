using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using System.Threading.Tasks;
using eQuantic.UI.Server.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace eQuantic.UI.Server;

/// <summary>
/// The endpoint <c>MapUI</c> maps for Server Actions: <c>POST /api/_equantic/actions</c>, secure RPC-style invocation
/// of server-side methods from client components (#2366).
/// <para>
/// An endpoint and not a middleware, so it runs after every middleware the app wrote, wherever it wrote
/// <c>UseAuthentication</c>, <c>UseAuthorization</c> and <c>UseRequestLocalization</c>, and an app writes no call of
/// its own for its actions to be answered. It is mapped <c>AllowAnonymous</c> for ASP.NET Core's authorization
/// middleware, which therefore never decides an action: the SDK's rule does (<see cref="IServerActionAuthorizationService"/>),
/// because a method's <c>[Authorize]</c> closes its component's <c>[AllowAnonymous]</c> where the middleware would open
/// the endpoint, and the endpoint is one for every action, so no metadata on it can say which action a body names.
/// </para>
/// </summary>
/// <remarks>
/// What it does, in order:
/// <list type="bullet">
///   <item>Refuses another site's request, a body that is not JSON and one over the cap</item>
///   <item>Enforces authorization via <see cref="IServerActionAuthorizationService"/>, the app's fallback policy standing
///   for an action that names no requirement</item>
///   <item>Validates the deserialized arguments' DataAnnotations, refusing invalid ones with a validation problem</item>
///   <item>Invokes the Server Action method with deserialized arguments</item>
///   <item>Returns JSON responses with success/failure status</item>
/// </list>
/// </remarks>
internal sealed class ServerActionsEndpoint
{
    private readonly IServerActionRegistry _registry;
    private readonly ILogger<ServerActionsEndpoint> _logger;
    private readonly HashSet<Assembly> _allowedAssemblies;
    private readonly AllowedRequestOrigins _origins;
    private readonly IOptionsMonitor<ServerActionsOptions> _actions;
    private readonly ServerActionArgumentValidator _validator;

    /// <summary>Where the actions are posted; the runtime's client sends to the same path.</summary>
    public const string Path = "/api/_equantic/actions";

    /// <summary>
    /// How an action's arguments are read: as the wire writes them, in whatever case a client of the app's own writes a
    /// name, unless the case is what tells two members apart (<see cref="Json.CaseApartArgumentConverter"/>), and an
    /// <see cref="Primitives.UploadedFile"/> refused anywhere but as an action's own parameter
    /// (<see cref="UploadedFileArgumentConverter"/>).
    /// </summary>
    internal static readonly JsonSerializerOptions ArgumentOptions = ReadingArguments();

    /// <summary>The wire's options, with what only an argument needs: its files, and the readers of what a browser sends
    /// that System.Text.Json cannot rebuild by itself (<see cref="Json.EqJson.ArgumentReaders"/>).</summary>
    private static JsonSerializerOptions ReadingArguments()
    {
        var options = new JsonSerializerOptions(Json.EqJson.Options)
        {
            PropertyNameCaseInsensitive = true,
            Converters = { new UploadedFileArgumentConverter() },
            TypeInfoResolver = Json.EqJson.Options.TypeInfoResolver!
                .WithAddedModifier(Json.EqJson.RefuseATileWithNoSize)
                .WithAddedModifier(Json.CaseApartArgumentConverter.TakeDiscriminators),
        };
        // The first converter that takes a type reads it, and a fill has readers of its own.
        foreach (var reader in Json.EqJson.ArgumentReaders()) options.Converters.Add(reader);
        options.Converters.Add(new Json.CaseApartArgumentConverter());
        return options;
    }

    public ServerActionsEndpoint(
        IServerActionRegistry registry,
        UIOptions options,
        IOptionsMonitor<ServerActionsOptions> actions,
        ILogger<ServerActionsEndpoint> logger)
    {
        _registry = registry;
        _logger = logger;

        // Complex Server Action parameter types are only deserialized when declared in the
        // application's own (scanned) assemblies or an explicitly opted-in assembly.
        _allowedAssemblies = new HashSet<Assembly>(options.AssembliesToScan);
        _allowedAssemblies.UnionWith(options.ServerActionTypeAssemblies);
        // A reloaded appsettings.json changes the allowed origins without a restart.
        _origins = new AllowedRequestOrigins(actions);
        _actions = actions;
        // The walk enters the models an action may receive, and reads each type's shape once, for the app's life.
        _validator = new ServerActionArgumentValidator(IsModel);
    }

    /// <summary>Answers one posted action, or ends with the request that asked for it: a page that cancelled the call,
    /// stopped waiting or closed once its arguments arrived, while the call is authorized as while it runs (#3013).</summary>
    public async Task HandleAsync(HttpContext context)
    {
        try
        {
            await AnswerAsync(context);
        }
        catch (Exception ex) when (IsLeft(context, ex))
        {
            _logger.LogDebug(ex, "A Server Action ended with the request that asked for it");
            // The cancellation leaves, as any endpoint's does, for whoever cancelled the request to answer. A server takes
            // it for no failure when the caller closed the connection. Where the app gives its requests a time of their
            // own, with ASP.NET Core's middleware or with one it wrote, the caller still waits and that middleware reads a
            // cancellation: held here, a request that took too long was answered as one nobody waits for.
            ExceptionDispatchInfo.Throw(Thrown(ex) as OperationCanceledException
                ?? new OperationCanceledException(ex.Message, ex, context.RequestAborted));
        }
    }

    private async Task AnswerAsync(HttpContext context)
    {
        // A request another site's page sends is refused before anything of it is read (#678).
        if (!_origins.Allows(context.Request))
        {
            _logger.LogWarning(
                "Server Action request refused - it came from another site: Origin {Origin}, Sec-Fetch-Site {FetchSite}",
                AllowedRequestOrigins.ForLog(context.Request.Headers.Origin.ToString()),
                AllowedRequestOrigins.ForLog(context.Request.Headers["Sec-Fetch-Site"].ToString()));
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            await WriteErrorResponse(context, "A request from another site cannot call a Server Action.");
            return;
        }

        // A JSON body, which a page's fetch sends: another content type is one a plain form can post
        // without a preflight, so it is refused before anything of it is read, beside the origin check (#1291).
        if (!context.Request.HasJsonContentType())
        {
            _logger.LogWarning(
                "Server Action request refused - its content type is {ContentType}, not JSON",
                AllowedRequestOrigins.ForLog(context.Request.ContentType ?? "none"));
            context.Response.StatusCode = StatusCodes.Status415UnsupportedMediaType;
            await WriteErrorResponse(context, "A Server Action takes a JSON body.");
            return;
        }

        var maxRequestBodySize = _actions.CurrentValue.MaxRequestBodySize;

        // Validate Content-Length to prevent oversized payloads
        if (context.Request.ContentLength > maxRequestBodySize)
        {
            _logger.LogWarning(
                "Server Action request rejected - payload too large: {Size} bytes (max: {MaxSize})",
                context.Request.ContentLength,
                maxRequestBodySize);

            context.Response.StatusCode = StatusCodes.Status413PayloadTooLarge;
            await WriteErrorResponse(context, "Request payload too large.");
            return;
        }

        // Content-Length is absent for chunked / Transfer-Encoding requests, so the check
        // above does not catch them. Kestrel stops reading at the cap where its feature is still
        // writable, and the body is read through the cap in every case: a middleware that started
        // reading it first leaves the feature read-only, and the cap was skipped (#1291).
        var maxBodySizeFeature = context.Features.Get<IHttpMaxRequestBodySizeFeature>();
        if (maxBodySizeFeature is { IsReadOnly: false })
        {
            maxBodySizeFeature.MaxRequestBodySize = maxRequestBodySize;
        }

        ServerActionRequest? request;
        try
        {
            // Enable buffering for potential re-reads and limit body size
            context.Request.EnableBuffering();

            request = await JsonSerializer.DeserializeAsync<ServerActionRequest>(
                new BoundedReadStream(context.Request.Body, maxRequestBodySize),
                new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true,
                    MaxDepth = 32 // Prevent deeply nested payloads
                }
            );
        }
        catch (BadHttpRequestException ex) when (ex.StatusCode == StatusCodes.Status413PayloadTooLarge)
        {
            _logger.LogWarning(ex, "Server Action request body exceeded the {MaxSize}-byte limit", maxRequestBodySize);
            context.Response.StatusCode = ex.StatusCode;
            await WriteErrorResponse(context, "Request payload too large.");
            return;
        }
        catch (BadHttpRequestException ex)
        {
            // The server throws one type for all it refuses while a body is read, and says which in the status: past
            // its limit is 413, and one that ended early was logged as past it too (#2731). How much of it came is not
            // said: what arrives together with the end is never handed to the read, so the count would be short.
            if (ex.StatusCode == StatusCodes.Status400BadRequest && context.Request.ContentLength is { } length)
                _logger.LogWarning(ex, "Server Action request body ended before the {Length} bytes it announced", length);
            else
                _logger.LogWarning(ex, "Server Action request body could not be read: {Reason}", ex.Message);
            context.Response.StatusCode = ex.StatusCode;
            await WriteErrorResponse(context, "The request body did not arrive whole.");
            return;
        }
        catch (JsonException ex)
        {
            _logger.LogWarning(ex, "Invalid JSON in Server Action request");
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            await WriteErrorResponse(context, "Invalid request format.");
            return;
        }

        if (request == null || string.IsNullOrEmpty(request.ActionId))
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            await WriteErrorResponse(context, "Missing or invalid ActionId.");
            return;
        }

        // Sanitize action ID to prevent injection
        var actionId = SanitizeActionId(request.ActionId);
        // The caller's own text, so it reaches a plain-text log without a line break of its own (#1291).
        var loggedId = AllowedRequestOrigins.ForLog(actionId);

        var descriptor = _registry.GetAction(actionId);
        if (descriptor == null)
        {
            _logger.LogWarning("Server Action not found: {ActionId}", loggedId);
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            // The id is not echoed: the response says nothing the request did not (#1291).
            await WriteErrorResponse(context, "Action not found.");
            return;
        }

        // Authorization check
        // Resolved from the request's services, as the app registered it: a service with a scoped dependency, or
        // scoped itself, is built in the request's scope, where one resolved once from the root would capture it.
        ServerActionAuthorizationResult authResult;
        try
        {
            authResult = await context.RequestServices.GetRequiredService<IServerActionAuthorizationService>()
                .AuthorizeAsync(context, descriptor);
        }
        catch (Exception ex) when (!IsLeft(context, ex))
        {
            // A service that cannot be built or that throws is the app's to fix, and the client reads a JSON error as it
            // does for any failure of an action. The log says the action never ran.
            _logger.LogError(ex, "Server Action {ActionId} did not run: its authorization failed with exception", loggedId);
            await AnswerFailureAsync(context, ex);
            return;
        }

        if (!authResult.Succeeded)
        {
            if (authResult.IsUnauthenticated)
            {
                _logger.LogWarning(
                    "Unauthenticated access attempt to Server Action {ActionId}",
                    loggedId);
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                await WriteErrorResponse(context, "Authentication required.");
            }
            else
            {
                _logger.LogWarning(
                    "Forbidden access attempt to Server Action {ActionId}: {Reason}",
                    loggedId,
                    authResult.FailureReason);
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                // The reason names the roles and policies the action requires: it stays in the log (#1291).
                await WriteErrorResponse(context, "Access denied.");
            }
            return;
        }

        // Where a component finds a capability DURING the action — the same request container the
        // renderer arms, so GetService<T>() answers here exactly as it answers inside Build. It did
        // not, and the gap forced a page to choose: take services through the constructor and reach
        // them in actions, or take none and keep its prefetched state. Neither half was optional,
        // and no page could have both.
        var outerScope = Primitives.CapabilityScope.Current;
        Primitives.CapabilityScope.Current = context.RequestServices.GetService;

        try
        {
            // Deserialize and validate arguments. A malformed one is the caller's, answered 400 with a warning:
            // it answered 500 and logged an error, so any caller could fill the log (#1291).
            object?[] args;
            try
            {
                args = await DeserializeArgumentsAsync(context, request.Arguments, descriptor);
            }
            catch (JsonException ex)
            {
                _logger.LogWarning("Server Action {ActionId} refused its arguments: {Reason}", loggedId,
                    AllowedRequestOrigins.ForLog(ex.Message));
                context.Response.StatusCode = StatusCodes.Status400BadRequest;
                await WriteErrorResponse(context, "The action's arguments are not what it takes.");
                return;
            }

            // Arguments that break their DataAnnotations never reach the action: the refusal is .NET's own
            // validation problem, written in the request's culture, the page's (#1984).
            var refused = _validator.Validate(descriptor.Method, args, context.RequestServices);
            if (refused.Count > 0)
            {
                _logger.LogInformation("Server Action {ActionId} refused {Count} invalid argument paths", loggedId, refused.Count);
                await TypedResults.ValidationProblem(refused).ExecuteAsync(context);
                return;
            }

            // Built from THIS REQUEST's services. This endpoint is a singleton, so the provider it was constructed with
            // is the ROOT one — and a server action is exactly where the scoped things live: the DbContext the action
            // queries, the unit of work it commits, the tenant it belongs to. .NET refuses to resolve those from the
            // root by design.
            var component = ActivatorUtilities.CreateInstance(context.RequestServices, descriptor.ComponentType);

            // Invoke the method
            object? result;
            if (descriptor.IsAsync)
            {
                var task = (Task)descriptor.Method.Invoke(component, args)!;
                await task;

                // Get result from Task<T> if applicable
                var resultProperty = task.GetType().GetProperty("Result");
                result = resultProperty?.GetValue(task);
            }
            else
            {
                result = descriptor.Method.Invoke(component, args);
            }

            _logger.LogDebug(
                "Server Action {ActionId} executed successfully",
                loggedId);

            // EqJson serializes Int64/UInt64 as strings (the eQuantic long wire protocol) so values
            // beyond 2^53 survive into the client BigInt-backed `long` runtime. The result is written as
            // the type the action declares: written as its runtime type, an entity returned where a
            // summary was declared sent every field it has (#1291).
            await WriteResultAsync(context, result, descriptor.Method);
        }
        catch (UploadNotBoundException ex)
        {
            // The page named an upload it may not receive, or one not finished: the action never ran, and
            // the reason is one the page shows.
            _logger.LogWarning("Server Action {ActionId} refused its file: {Reason}", loggedId, ex.Message);
            context.Response.StatusCode = ex.StatusCode;
            await WriteErrorResponse(context, ex.Message);
        }
        catch (Exception ex) when (!IsLeft(context, ex))
        {
            _logger.LogError(ex, "Server Action {ActionId} failed with exception", loggedId);
            await AnswerFailureAsync(context, ex);
        }
        finally
        {
            // RESTORED, not cleared: whatever armed the scope before this action is entitled to
            // still be in force after it.
            Primitives.CapabilityScope.Current = outerScope;
        }
    }

    /// <summary>
    /// Whether <paramref name="failure"/> is what ends an action whose request is gone: a cancellation, or a read or a
    /// write of a connection that closed, the two ASP.NET Core's exception handler takes for one.
    /// </summary>
    private static bool IsLeft(HttpContext context, Exception failure) =>
        context.RequestAborted.IsCancellationRequested
        && Thrown(failure) is OperationCanceledException or IOException;

    /// <summary>What the action threw: one that is no <c>async</c> method throws it through the call by reflection, which
    /// wraps it.</summary>
    private static Exception Thrown(Exception failure) =>
        failure is TargetInvocationException { InnerException: { } thrown } ? thrown : failure;

    /// <summary>Answers a failure 500 as JSON, telling the client no more than a person may know. The caller logs it.</summary>
    private async Task AnswerFailureAsync(HttpContext context, Exception ex)
    {
        context.Response.StatusCode = StatusCodes.Status500InternalServerError;

        // In production, don't expose internal error details
        var errorMessage = IsDevelopment(context)
            ? ex.InnerException?.Message ?? ex.Message
            : "An error occurred while processing the request.";

        await WriteErrorResponse(context, errorMessage);
    }

    private static string SanitizeActionId(string actionId)
    {
        // Remove any potentially dangerous characters
        // ActionId format should be: "ComponentName/MethodName"
        return actionId
            .Replace("..", "")
            .Replace("\\", "")
            .Trim();
    }

    /// <summary>The type an action declares it answers: the <c>T</c> of a <c>Task&lt;T&gt;</c>, its return type
    /// otherwise, and none for <c>void</c> or a bare <c>Task</c>.</summary>
    private static Type? DeclaredResultType(MethodInfo method)
    {
        var returned = method.ReturnType;
        if (returned == typeof(void) || returned == typeof(Task)) return null;
        return returned.IsGenericType && returned.GetGenericTypeDefinition() == typeof(Task<>)
            ? returned.GetGenericArguments()[0]
            : returned;
    }

    /// <summary>The answer <c>{ success, result }</c>, the result serialized once, as the type <paramref name="action"/> declares,
    /// without what the browser's twin of it computes (<see cref="Json.TwinWire"/>).</summary>
    /// <param name="context">The request.</param>
    /// <param name="result">What the action answered.</param>
    /// <param name="action">The action, whose component's code reads the answer.</param>
    private static async Task WriteResultAsync(HttpContext context, object? result, MethodInfo action)
    {
        var component = action.DeclaringType;
        // One a component inherits of a generic base is read by the base's own code, one for every type it is closed over.
        var open = component is { IsGenericType: true }
            && DeclaredResultType((MethodInfo)component.GetGenericTypeDefinition().GetMemberWithSameMetadataDefinitionAs(action)) is { ContainsGenericParameters: true } said ? said : null;
        var buffer = new System.Buffers.ArrayBufferWriter<byte>();
        await using (var writer = new Utf8JsonWriter(buffer, new JsonWriterOptions { Encoder = Json.EqJson.Options.Encoder }))
        {
            writer.WriteStartObject();
            writer.WriteBoolean("success", true);
            writer.WritePropertyName("result");
            if (result is null || DeclaredResultType(action) is not { } declared) writer.WriteNullValue();
            else Json.TwinWire.Of(WebRoot(context)).Answer(writer, result, declared, Json.HeldTypes.Of(WebRoot(context)).In(component), open);
            writer.WriteEndObject();
        }
        context.Response.ContentType = "application/json; charset=utf-8";
        await context.Response.Body.WriteAsync(buffer.WrittenMemory, context.RequestAborted);
    }

    private static async Task WriteErrorResponse(HttpContext context, string error)
    {
        await context.Response.WriteAsJsonAsync(new { success = false, error }, Json.EqJson.Options);
    }

    private static Microsoft.Extensions.FileProviders.IFileProvider? WebRoot(HttpContext context) =>
        context.RequestServices?.GetService<Microsoft.AspNetCore.Hosting.IWebHostEnvironment>()?.WebRootFileProvider;

    private static bool IsDevelopment(HttpContext context)
    {
        var env = context.RequestServices.GetService<Microsoft.AspNetCore.Hosting.IWebHostEnvironment>();
        return env?.EnvironmentName == "Development";
    }

    private async Task<object?[]> DeserializeArgumentsAsync(HttpContext context, JsonElement[]? arguments, ServerActionDescriptor descriptor)
    {
        var sent = arguments ?? [];
        var parameters = descriptor.Method.GetParameters();
        var expected = parameters.Count(parameter => !IsRequestToken(ValueTypeOf(parameter)));
        if (sent.Length > expected)
        {
            _logger.LogWarning(
                "Server Action received more arguments ({Received}) than expected ({Expected})",
                sent.Length,
                expected);
        }

        var result = new object?[parameters.Length];
        var next = 0;

        for (int i = 0; i < parameters.Length; i++)
        {
            var paramType = ValueTypeOf(parameters[i]);

            // The request's own token, as ASP.NET Core hands one to a controller or a minimal API. A page never
            // sends one, so it takes no place among the arguments that arrive (#3013).
            if (IsRequestToken(paramType))
            {
                result[i] = context.RequestAborted;
                continue;
            }

            // One the request leaves out is the parameter's own default, as a call in C# that leaves it out, and an
            // action with none is never run on what nobody sent.
            if (next == sent.Length)
            {
                result[i] = DefaultOf(parameters[i]);
                continue;
            }

            var argument = sent[next++];

            // A file the person uploaded: the argument names it, and the server binds its own record of
            // it, for its owner alone.
            if (paramType == typeof(Primitives.UploadedFile))
            {
                result[i] = await UploadBinding.BindAsync(context, argument);
                continue;
            }

            // Validate that we're not deserializing to dangerous types
            if (!IsAllowedType(paramType))
            {
                _logger.LogWarning(
                    "Attempted to deserialize to disallowed type: {Type}",
                    paramType.FullName);
                throw new InvalidOperationException($"Type '{paramType.Name}' is not allowed for deserialization.");
            }

            // EqJson.Options accepts Int64/UInt64 as either string (the eQuantic long wire
            // protocol) or number, so large values from the client BigInt runtime survive.
            result[i] = ReadArgument(argument, paramType);
        }

        return result;
    }

    /// <summary>The type of the value a parameter takes: an <c>in</c> one is a reference to it. A <c>ref</c> or an
    /// <c>out</c> one gives a value back, which no answer carries, so its type is the reference, which no argument is.</summary>
    private static Type ValueTypeOf(ParameterInfo parameter) =>
        parameter is { IsIn: true, ParameterType: { IsByRef: true } type } ? type.GetElementType()! : parameter.ParameterType;

    /// <summary>The value C# gives a parameter a call leaves out: its default, and no elements for a <c>params</c> array. A
    /// nullable enum's comes as the number the metadata holds.</summary>
    /// <exception cref="JsonException">The parameter has none, so the request lacks an argument.</exception>
    private static object? DefaultOf(ParameterInfo parameter)
    {
        if (parameter.ParameterType.IsArray && parameter.IsDefined(typeof(ParamArrayAttribute)))
            return Array.CreateInstance(parameter.ParameterType.GetElementType()!, 0);
        if (!parameter.HasDefaultValue) throw new JsonException($"The argument '{parameter.Name}' is missing.");
        var value = parameter.DefaultValue;
        return value is not null && Nullable.GetUnderlyingType(ValueTypeOf(parameter)) is { IsEnum: true } type
            ? Enum.ToObject(type, value)
            : value;
    }

    /// <summary>Whether a parameter is the request's cancellation token, nullable or not: the rule eqc writes an action's
    /// stub by, which leaves it out of the arguments.</summary>
    private static bool IsRequestToken(Type type) => (Nullable.GetUnderlyingType(type) ?? type) == typeof(CancellationToken);

    /// <summary>
    /// One argument, read as the type its parameter declares. A value whose own type refuses to be built, such as a
    /// gradient with no stop (#2528) or a type scaling whose growth is negative (#343), is what the caller sent and so a
    /// malformed argument: its constructor throws an <see cref="ArgumentException"/>, a number written as a word a
    /// <see cref="FormatException"/> and one its type does not hold an <see cref="OverflowException"/>, which would otherwise be
    /// answered as the action's failure.
    /// </summary>
    internal static object? ReadArgument(JsonElement argument, Type type)
    {
        try
        {
            return argument.Deserialize(type, ArgumentOptions);
        }
        catch (Exception refused) when (refused is ArgumentException or FormatException or OverflowException)
        {
            throw new JsonException(AllowedRequestOrigins.ForLog(refused.Message), refused);
        }
    }

    /// <summary>
    /// Whether the validation walk enters a value of <paramref name="type"/> as a model: a class or a struct of
    /// the assemblies an action may receive one from, which are the app's own, and no collection, whose elements
    /// the walk enters instead. A type of .NET's base library is none, whatever the app opted in: a tuple taken for one hid the
    /// models it holds from the walk.
    /// </summary>
    internal bool IsModel(Type type) =>
        (type.IsClass || type.IsValueType) && !type.IsPrimitive && !type.IsEnum
        && !typeof(System.Collections.IEnumerable).IsAssignableFrom(type)
        && !ActionTypes.AnswersFor(type.Assembly) && _allowedAssemblies.Contains(type.Assembly);

    /// <summary>The types of .NET's own an argument may be read as, the list eqc refuses an action's parameter by.</summary>
    private static readonly HashSet<Type> OfThePlatform = [.. ActionTypes.OfThePlatform];

    /// <summary>
    /// Whether an argument may be read as <paramref name="type"/>: an enum, an array of what may be, a type of .NET's own the
    /// list names (<see cref="ActionTypes"/>), with what it holds, or a model declared in an assembly the app scans or opted in
    /// with <see cref="UIOptions.AllowServerActionTypesFrom"/>. Any other type of the framework or of a third party is refused, and
    /// one of .NET's base library whatever the app opted in. A generic collection of those assemblies is taken with what it holds, as
    /// one of the list is, and a dictionary the wire writes and reads none back into is not. What the members of a model are is
    /// not asked here.
    /// </summary>
    internal bool IsAllowedType(Type type)
    {
        if (type.IsEnum) return true;
        if (type.IsArray) return IsAllowedType(type.GetElementType()!);
        if (OfThePlatform.Contains(type.IsGenericType ? type.GetGenericTypeDefinition() : type))
            return type.GetGenericArguments().All(IsAllowedType) && !IsNoTuple(type);
        if (!type.IsClass && !type.IsValueType || ActionTypes.AnswersFor(type.Assembly) || !_allowedAssemblies.Contains(type.Assembly)) return false;
        return !typeof(System.Collections.IEnumerable).IsAssignableFrom(type)
            || Json.EqJson.DictionaryEntries(type) is null && type.GetGenericArguments().All(IsAllowedType);
    }

    /// <summary>Whether a type is a <c>ValueTuple</c> of eight type arguments whose last is no tuple, which C# writes for no
    /// tuple: read as an object it has no member, and the action ran on zeros.</summary>
    private static bool IsNoTuple(Type type) =>
        typeof(System.Runtime.CompilerServices.ITuple).IsAssignableFrom(type) && Json.EqJson.Positions(type) is null;
}

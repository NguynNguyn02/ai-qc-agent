#nullable enable
using System.Buffers;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using AiQc.Core.Idempotent.IdempotentAPI.AccessCache;
using AiQc.Core.Idempotent.IdempotentAPI.AccessCache.Exceptions;
using AiQc.Core.Idempotent.IdempotentAPI.Extensions;
using AiQc.Core.Idempotent.IdempotentAPI.Helpers;

namespace AiQc.Core.Idempotent.IdempotentAPI.Core;

public class Idempotency
{
    private const string FastEndpointsResponseItemKey = "FastEndpointsResponse";
    private const string FastEndpointsEndpointFactory = "FastEndpoints.EndpointFactory";
    private readonly object _cacheEntryOptions;
    private readonly bool _cacheOnlySuccessResponses;
    private readonly IIdempotencyAccessCache _distributedCache;
    private readonly string _distributedCacheKeysPrefix;
    private readonly TimeSpan? _distributedLockTimeout;
    /// <summary>
    /// The read-only list of HTTP Header Keys will be handled from the selected HTTP Server and
    /// not included in the cache.
    /// </summary>
    private readonly IReadOnlyList<string> _excludeHttpHeaderKeys = new List<string>() { "Transfer-Encoding" };

    private readonly double _expiresInMilliseconds;
    private readonly HashAlgorithm _hashAlgorithm;
    private readonly string _headerKeyName;
    private readonly string _bodyKeyName;
    private readonly ILogger<Idempotency>? _logger;
    private readonly bool _isIdempotencyOptional;
    private readonly JsonSerializerSettings? _serializerSettings = null;
    private readonly List<Type>? _excludeRequestSpecialTypes = null;

    private string _idempotencyKey = string.Empty;
    private bool _isPreIdempotencyApplied = false;
    private bool _isPreIdempotencyCacheReturned = false;

    [Obsolete("Use the double Milliseconds overload")]
    public Idempotency(
        IIdempotencyAccessCache distributedCache,
        ILogger<Idempotency> logger,
        int expireHours,
        string headerKeyName,
        string bodyKeyName,
        string distributedCacheKeysPrefix,
        TimeSpan? distributedLockTimeout,
        bool cacheOnlySuccessResponses,
        bool isIdempotencyOptional) : this(
            distributedCache,
            logger,
            TimeSpan.FromHours(expireHours).TotalMilliseconds,
            headerKeyName,
            bodyKeyName,
            distributedCacheKeysPrefix,
            distributedLockTimeout,
            cacheOnlySuccessResponses,
            isIdempotencyOptional)
    {
    }

    public Idempotency(
         IIdempotencyAccessCache distributedCache,
         ILogger<Idempotency> logger,
         double expiresInMilliseconds,
         string headerKeyName,
         string bodyKeyName,
         string distributedCacheKeysPrefix,
         TimeSpan? distributedLockTimeout,
         bool cacheOnlySuccessResponses,
         bool isIdempotencyOptional,
         JsonSerializerSettings? serializerSettings = null,
         List<Type>? excludeRequestSpecialTypes = null)
    {
        _distributedCache = distributedCache
            ?? throw new ArgumentNullException($"An {nameof(IIdempotencyAccessCache)} is not configured." +
            $" You should register the required services by using the \"AddIdempotentAPIUsing{{YourCacheProvider}}\" function.");
        _expiresInMilliseconds = expiresInMilliseconds;
        _headerKeyName = headerKeyName;
        _bodyKeyName = bodyKeyName;
        _distributedCacheKeysPrefix = distributedCacheKeysPrefix;
        _distributedLockTimeout = distributedLockTimeout;
        _logger = logger;

        _hashAlgorithm = new SHA256CryptoServiceProvider();
        _cacheEntryOptions = _distributedCache.CreateCacheEntryOptions(_expiresInMilliseconds);
        _cacheOnlySuccessResponses = cacheOnlySuccessResponses;
        _isIdempotencyOptional = isIdempotencyOptional;
        _serializerSettings = serializerSettings;
        _excludeRequestSpecialTypes = excludeRequestSpecialTypes;
    }

    private string DistributedCacheKey
    {
        set
        {
            _idempotencyKey = value;
        }
        get
        {
            return _distributedCacheKeysPrefix + _idempotencyKey;
        }
    }

    /// <summary>
    /// Cache the Response in relation to the provided idempotencyKey
    /// </summary>
    /// <param name="context"></param>
    public async Task ApplyPostIdempotency(ResultExecutingContext context)
    {
        if (IsLoggerEnabled(LogLevel.Information))
        {
            _logger.LogInformation("IdempotencyFilterAttribute [After Controller execution]: Response for {HttpContextResponseStatusCode} sent ({HttpContextResponseContentLength} bytes)", context.HttpContext.Response.StatusCode, context.HttpContext.Response.ContentLength ?? 0);
        }

        if (!_isPreIdempotencyApplied || _isPreIdempotencyCacheReturned)
        {
            if (IsLoggerEnabled(LogLevel.Information))
            {
                _logger.LogInformation("IdempotencyFilterAttribute [After Controller execution]: SKIPPED (isPreIdempotencyApplied:{_isPreIdempotencyApplied}, isPreIdempotencyCacheReturned:{_isPreIdempotencyCacheReturned})", _isPreIdempotencyApplied, _isPreIdempotencyCacheReturned);
            }
            return;
        }

        // Return when the current response is unsuccessful, and we should accept only the success status codes.
        if (_cacheOnlySuccessResponses
            && !context.HttpContext.Response.IsSuccessStatusCode())
        {
            try
            {
                await _distributedCache.Remove(DistributedCacheKey, _distributedLockTimeout)
                    .ConfigureAwait(false);
            }
            catch (DistributedLockNotAcquiredException distributedLockNotAcquiredException)
            {
                LogDistributedLockNotAcquiredException("After Controller execution", distributedLockNotAcquiredException);
            }

            if (IsLoggerEnabled(LogLevel.Information))
            {
                _logger.LogInformation("IdempotencyFilterAttribute [After Controller execution]: SKIPPED (Status Code {StatusCode} is not success 2xx).", context.HttpContext.Response.StatusCode);
            }
            return;
        }

        // Generate the data to be cached
        var cacheDataBytes = GenerateCacheData(context);

        // Save to cache:
        try
        {
            await _distributedCache.Set(DistributedCacheKey, cacheDataBytes, _cacheEntryOptions, _distributedLockTimeout)
                .ConfigureAwait(false);
        }
        catch (DistributedLockNotAcquiredException distributedLockNotAcquiredException)
        {
            LogDistributedLockNotAcquiredException("After Controller execution", distributedLockNotAcquiredException);
        }

        if (IsLoggerEnabled(LogLevel.Information))
        {
            _logger.LogInformation("IdempotencyFilterAttribute [After Controller execution]: Result is cached for idempotencyKey: {idempotencyKey}", _idempotencyKey);
        }
    }

    public async Task PrepareIdempotency(ResourceExecutingContext context)
    {
        // Check if Idempotency can be applied:
        if (!CanPerformIdempotency(context.HttpContext.Request))
        {
            return;
        }

        var requestsDataHash = await GenerateRequestsDataHashAsync(context.HttpContext.Request);

        context.HttpContext.SetRequestsDataHash(requestsDataHash);
    }

    public async Task PrepareMinimalApiIdempotencyAsync(HttpContext httpContext, IList<object?> arguments)
    {
        // Check if Idempotency can be applied:
        if (!CanPerformIdempotency(httpContext.Request))
        {
            return;
        }

        // Remove the special types because they causes a self-referencing loop when serializing.
        // In addition, they are unnecessary to generate the request's data hash.
        // Reference: https://learn.microsoft.com/en-us/aspnet/core/fundamentals/minimal-apis?view=aspnetcore-8.0#special-types
        var filteredArguments = arguments.Where(a =>
            a is not null
            && a is not HttpRequest
                and not HttpContext
                and not HttpResponse
                and not ClaimsPrincipal
                and not CancellationToken
            && (_excludeRequestSpecialTypes is null ||
                _excludeRequestSpecialTypes is not null &&
                 !_excludeRequestSpecialTypes.Any(t => a.GetType() == t || a.GetType().IsSubclassOf(t)))
            ).ToList();

        var requestsDataHash = await GenerateRequestsDataHashMinimalApiAsync(filteredArguments, httpContext.Request);

        httpContext.SetRequestsDataHash(requestsDataHash);
    }

    /// <summary>
    /// Return the cached response based on the provided idempotencyKey
    /// </summary>
    /// <param name="context"></param>
    public async Task ApplyPreIdempotency(ActionExecutingContext context)
    {
        if (IsLoggerEnabled(LogLevel.Information))
        {
            _logger.LogInformation("IdempotencyFilterAttribute [Before Controller execution]: Request for {HttpContextRequestMethod}: {HttpContextRequestPath} received ({HttpContextRequestContentLength} bytes)", context.HttpContext.Request.Method, context.HttpContext.Request.Path, context.HttpContext.Request.ContentLength ?? 0);
        }

        // Check if Idempotency can be applied:
        if (!CanPerformIdempotency(context.HttpContext.Request))
        {
            if (IsLoggerEnabled(LogLevel.Information))
            {
                _logger.LogInformation("IdempotencyFilterAttribute [Before Controller execution]: Idempotency SKIPPED, httpRequest Method is: {httpRequestMethod}", context.HttpContext.Request.Method.ToString());
            }

            return;
        }

        // Try to get the IdempotencyKey value from header. If its optional and not found just return.
        if (_isIdempotencyOptional
            && !TryGetIdempotencyKey(context.HttpContext.Request, out _idempotencyKey))
        {
            if (IsLoggerEnabled(LogLevel.Information))
            {
                _logger.LogInformation("IdempotencyFilterAttribute [Before Controller execution]: Idempotency SKIPPED, because it is optional, and a unique IdempotencyKey was not found.");
            }

            return;
        }
        else
        {
            _idempotencyKey = GetIdempotencyKeyOrThrow(context.HttpContext.Request);
        }

        // Check if idempotencyKey exists in cache and return value:
        var uniqueRequestId = Guid.NewGuid();
        byte[] cacheDataBytes;

        try
        {
            cacheDataBytes = await _distributedCache.GetOrSet(
                DistributedCacheKey,
                defaultValue: GenerateRequestInFlightCacheData(uniqueRequestId),
                options: _cacheEntryOptions,
                distributedLockTimeout: _distributedLockTimeout)
                .ConfigureAwait(false);
        }
        catch (DistributedLockNotAcquiredException distributedLockNotAcquiredException)
        {
            LogDistributedLockNotAcquiredException("Before Controller", distributedLockNotAcquiredException);

            context.Result = new ConflictResult();
            return;
        }

        var cacheData = cacheDataBytes.DeSerialize<IReadOnlyDictionary<string, object>>(_serializerSettings);
        if (cacheData is null)
        {
            throw new Exception("Cannot DeSerialize cached data.");
        }

        // RPG - 2021-07-05 - Check if there is a copy of this request in flight, if so return a 409 HTTP Conflict response.
        if (cacheData.ContainsKey("Request.Inflight")
            && uniqueRequestId.ToString().ToLower() != cacheData["Request.Inflight"].ToString().ToLower())
        {
            context.Result = new ConflictResult();
            return;
        }

        if (!cacheData.ContainsKey("Request.Inflight"))
        {
            // 2019-07-06: Evaluate the "Request.DataHash" in order to be sure that the cached
            // response is returned for the same combination of IdempotencyKey and Request
            var cachedRequestDataHash = cacheData["Request.DataHash"].ToString();
            var currentRequestDataHash = context.HttpContext.GetRequestsDataHash();
            if (cachedRequestDataHash != currentRequestDataHash)
            {
                if (string.IsNullOrEmpty(_bodyKeyName))
                {
                    throw new FluentValidation.ValidationException($"The Idempotency header key value '{_idempotencyKey}' was used in a different request.");
                }
                else
                {
                    throw new FluentValidation.ValidationException($"Item '{_bodyKeyName}' was used in a different request.");
                }
                //context.Result = new BadRequestObjectResult($"The Idempotency header key value '{_idempotencyKey}' was used in a different request.");
                //return;
            }

            // Set the StatusCode and Response result (based on the IActionResult type)
            // The response body will be created from a .NET middle-ware in a following step.
            var responseStatusCode = Convert.ToInt32(cacheData["Response.StatusCode"]);

            var resultObjects = (Dictionary<string, object>)cacheData["Context.Result"];
            var contextResultType = Type.GetType(resultObjects["ResultType"].ToString());
            if (contextResultType == null)
            {
                throw new NotImplementedException($"ApplyPreIdempotency, ResultType {resultObjects["ResultType"]} is not recognized");
            }


            // Initialize the IActionResult based on its type:
            if (contextResultType == typeof(CreatedAtRouteResult))
            {
                var value = resultObjects["ResultValue"];
                var routeName = (string)resultObjects["ResultRouteName"];
                var RouteValues = (Dictionary<string, string>)resultObjects["ResultRouteValues"];

                context.Result = new CreatedAtRouteResult(routeName, RouteValues, value);
            }
            else if (contextResultType.BaseType == typeof(ObjectResult)
                || contextResultType == typeof(ObjectResult))
            {
                var value = resultObjects["ResultValue"];
                var ctor = contextResultType.GetConstructor(new[] { typeof(object) });
                if (ctor != null && ctor.DeclaringType != typeof(ObjectResult))
                {
                    context.Result = (IActionResult)ctor.Invoke(new object[] { value });
                }
                else
                {
                    context.Result = new ObjectResult(value) { StatusCode = responseStatusCode };
                }
            }
            else if (contextResultType.BaseType == typeof(StatusCodeResult)
                || contextResultType.BaseType == typeof(ActionResult))
            {
                var ctor = contextResultType.GetConstructor(Array.Empty<Type>());
                if (ctor != null)
                {
                    context.Result = (IActionResult)ctor.Invoke(Array.Empty<object>());
                }
            }
            else
            {
                throw new NotImplementedException($"ApplyPreIdempotency is not implemented for IActionResult type {contextResultType}");
            }

            // Include cached headers (if does not exist) at the response:
            var headerKeyValues = (Dictionary<string, List<string>>)cacheData["Response.Headers"];
            if (headerKeyValues != null)
            {
                foreach (var headerKeyValue in headerKeyValues)
                {
                    if (!context.HttpContext.Response.Headers.ContainsKey(headerKeyValue.Key))
                    {
                        context.HttpContext.Response.Headers.Add(headerKeyValue.Key, headerKeyValue.Value.ToArray());
                    }
                }
            }

            if (IsLoggerEnabled(LogLevel.Information))
            {
                _logger.LogInformation("IdempotencyFilterAttribute [Before Controller]: Return result from idempotency cache (of type {contextResultType})", contextResultType.ToString());
            }
            _isPreIdempotencyCacheReturned = true;
        }

        if (IsLoggerEnabled(LogLevel.Information))
        {
            _logger.LogInformation("IdempotencyFilterAttribute [Before Controller]: End");
        }
        _isPreIdempotencyApplied = true;
    }

    /// <summary>
    /// Cancel the idempotency by removing the related cached data. For example, this function
    /// can be used when exceptions occur.
    /// </summary>
    public async Task CancelIdempotency()
    {
        try
        {
            await _distributedCache.Remove(DistributedCacheKey, _distributedLockTimeout)
                .ConfigureAwait(false);
        }
        catch (DistributedLockNotAcquiredException distributedLockNotAcquiredException)
        {
            LogDistributedLockNotAcquiredException("After Controller execution", distributedLockNotAcquiredException);
        }

        if (IsLoggerEnabled(LogLevel.Information))
        {
            _logger.LogInformation("IdempotencyFilterAttribute [After Controller execution]: SKIPPED (An exception occurred).");
        }
    }

    private bool CanPerformIdempotency(HttpRequest httpRequest)
    {
        // If distributedCache is not configured
        if (_distributedCache == null)
        {
            throw new Exception("An IDistributedCache is not configured.");
        }

        // Idempotency is applied on Post & Patch HTTP methods:
        if (httpRequest.Method != HttpMethods.Post
            && httpRequest.Method != HttpMethods.Put
            && httpRequest.Method != HttpMethods.Patch)
        {
            return false;
        }

        // For multiple executions of the PreStep:
        if (_isPreIdempotencyApplied)
        {
            return false;
        }

        return true;
    }

    private byte[] GenerateCacheData(ResultExecutingContext context)
    {
        Dictionary<string, object> cacheData = new();
        // Cache Request params:
        cacheData.Add("Request.Method", context.HttpContext.Request.Method);
        cacheData.Add("Request.Path", context.HttpContext.Request.Path.HasValue ? context.HttpContext.Request.Path.Value : string.Empty);
        cacheData.Add("Request.QueryString", context.HttpContext.Request.QueryString.ToUriComponent());
        cacheData.Add("Request.DataHash", context.HttpContext.GetRequestsDataHash());

        //Cache Response params:
        cacheData.Add("Response.StatusCode", context.HttpContext.Response.StatusCode);
        cacheData.Add("Response.ContentType", context.HttpContext.Response.ContentType);

        var headers = context.HttpContext.Response.Headers
            .Where(h => !_excludeHttpHeaderKeys.Contains(h.Key))
            .ToDictionary(h => h.Key, h => h.Value.ToList());

        cacheData.Add("Response.Headers", headers);


        // 2019-07-05: Response.Body cannot be accessed because its not yet created.
        // We are saving the Context.Result, because based on this the Response.Body is created.
        Dictionary<string, object> resultObjects = new();
        var contextResult = context.Result;
        resultObjects.Add("ResultType", contextResult.GetType().AssemblyQualifiedName);

        if (context.HttpContext.Items.ContainsKey(FastEndpointsResponseItemKey))
        {
            resultObjects.Add("ResultValue", context.HttpContext.Items[FastEndpointsResponseItemKey]);
        }
        else if (contextResult is CreatedAtRouteResult route)
        {
            //CreatedAtRouteResult.CreatedAtRouteResult(string routeName, object routeValues, object value)
            resultObjects.Add("ResultValue", route.Value);
            resultObjects.Add("ResultRouteName", route.RouteName);

            var RouteValues = route.RouteValues.ToDictionary(r => r.Key, r => r.Value.ToString());
            resultObjects.Add("ResultRouteValues", RouteValues);
        }
        else if (contextResult is ObjectResult objectResult)
        {
            if (objectResult.Value.IsAnonymousType())
            {
                resultObjects.Add("ResultValue", Utils.AnonymousObjectToDictionary(objectResult.Value, Convert.ToString));
            }
            else
            {
                resultObjects.Add("ResultValue", objectResult.Value);
            }
        }
        else if (contextResult is StatusCodeResult || contextResult is ActionResult)
        {
            // Known types that do not need additional data
        }
        else
        {
            throw new NotImplementedException($"ApplyPostIdempotency.generateCacheData is not implement for IActionResult type {contextResult.GetType()}");
        }

        cacheData.Add("Context.Result", resultObjects);


        var serializedCacheData = cacheData.Serialize(_serializerSettings);

        if (serializedCacheData is null)
            throw new Exception("Cannot Serialize the inFlightCacheData.");

        return serializedCacheData;
    }

    private byte[] GenerateRequestInFlightCacheData(Guid guid)
    {
        Dictionary<string, object> inFlightCacheData = new()
        {
            { "Request.Inflight", guid }
        };

        var serializedCacheData = inFlightCacheData.Serialize(_serializerSettings);
        if (serializedCacheData is null)
            throw new Exception("Cannot Serialize the inFlightCacheData.");

        return serializedCacheData;
    }

    private async Task<string> GenerateRequestsDataHashMinimalApiAsync(IList<object?> arguments, HttpRequest httpRequest)
    {
        List<object?> requestsData = new(arguments);

        // The request's URL:
        if (httpRequest.Path.HasValue)
        {
            requestsData.Add(httpRequest.Path.ToString());
        }

        // Read the post data from the request body
        if (arguments.Any(a => a?.GetType().ToString() == FastEndpointsEndpointFactory))
        {
            var requestBodyHash = await GenerateRequestsBodyHashAsync(httpRequest);
            requestsData.Add(requestBodyHash);
        }

        return Utils.GetHash(_hashAlgorithm, JsonConvert.SerializeObject(requestsData));
    }

    private async Task<string> GenerateRequestsBodyHashAsync(HttpRequest httpRequest)
    {
        httpRequest.EnableBuffering();
        httpRequest.Body.Position = 0;

        var buffer = ArrayPool<byte>.Shared.Rent(4096);
        int bytesRead;

        string requestBodyHash;
        using (var ms = new MemoryStream())
        {
            while ((bytesRead = await httpRequest.Body.ReadAsync(buffer, 0, buffer.Length)) > 0)
            {
                ms.Write(buffer, 0, bytesRead);
            }

            requestBodyHash = Utils.GetHash(_hashAlgorithm, ms.ToArray());
        }

        ArrayPool<byte>.Shared.Return(buffer);

        httpRequest.Body.Position = 0;
        return requestBodyHash;
    }

    private async Task<string> GenerateRequestsDataHashAsync(HttpRequest httpRequest)
    {
        List<object> requestsData = new();

        // The Request body:
        if (httpRequest.ContentLength.HasValue
            && httpRequest.Body != null)
        {
            var rawBody = await httpRequest.GetRawBodyAsync();
            if (rawBody != null)
            {
                requestsData.Add(rawBody);
            }
        }

        // The Form data:
        if (httpRequest.HasFormContentType
            && httpRequest.Form != null)
        {
            requestsData.Add(httpRequest.Form);
        }

        // Form-Files data:
        if (httpRequest.HasFormContentType
            && httpRequest.Form != null
            && httpRequest.Form.Files != null
            && httpRequest.Form.Files.Count > 0)
        {
            foreach (var formFile in httpRequest.Form.Files)
            {
                var fileStream = formFile.OpenReadStream();
                if (fileStream.CanRead
                    && fileStream.CanSeek
                    && fileStream.Length > 0)
                {
                    using MemoryStream memoryStream = new();
                    fileStream.Position = 0;
                    await fileStream.CopyToAsync(memoryStream)
                        .ConfigureAwait(false);
                    requestsData.Add(memoryStream.ToArray());
                }
                else
                {
                    requestsData.Add(formFile.FileName + "_" + formFile.Length.ToString() + "_" + formFile.Name);
                }
            }
        }

        // The request's URL:
        if (httpRequest.Path.HasValue)
        {
            requestsData.Add(httpRequest.Path.ToString());
        }

        return Utils.GetHash(_hashAlgorithm, JsonConvert.SerializeObject(requestsData));
    }

    private bool IsLoggerEnabled(LogLevel logLevel)
    {
        return _logger?.IsEnabled(logLevel) ?? false;
    }

    private void LogDistributedLockNotAcquiredException(
        string message,
        DistributedLockNotAcquiredException distributedLockNotAcquiredException)
    {
        if (IsLoggerEnabled(LogLevel.Error) && distributedLockNotAcquiredException.InnerException is not null)
        {
            _logger.LogError(
                distributedLockNotAcquiredException.InnerException,
                $"IdempotencyFilterAttribute [{message}]: DistributedLockNotAcquired. {distributedLockNotAcquiredException.Message}");
        }
        else if (IsLoggerEnabled(LogLevel.Warning))
        {
            _logger.LogWarning($"IdempotencyFilterAttribute [{message}]: DistributedLockNotAcquired. {distributedLockNotAcquiredException.Message}");
        }
    }

    /// <summary>
    /// Get the IdempotencyKey from Headers or Throw Exception.
    /// </summary>
    /// <param name="httpRequest"></param>
    /// <returns></returns>
    /// <exception cref="ArgumentNullException"></exception>
    /// <exception cref="ArgumentException"></exception>
    private string GetIdempotencyKeyOrThrow(HttpRequest httpRequest)
    {
        if (!string.IsNullOrEmpty(_bodyKeyName) && httpRequest.ContentType != null
            && httpRequest.ContentType.Contains("application/json") && httpRequest.Body.CanSeek)
        {
            // Reset the request body stream position
            httpRequest.Body.Position = 0;

            using var reader = new StreamReader(httpRequest.Body);
            var body = reader.ReadToEnd();

            try
            {
                // Parse the JSON body
                var jsonDocument = JsonDocument.Parse(body);
                var rootElement = jsonDocument.RootElement;

                // Case-insensitive search for "_bodyKeyName"
                string id = null;
                foreach (var property in rootElement.EnumerateObject())
                {
                    if (string.Equals(property.Name, _bodyKeyName, StringComparison.OrdinalIgnoreCase))
                    {
                        id = property.Value.GetString();
                        break;
                    }
                }

                if (id != null)
                {
                    httpRequest.Body.Position = 0;
                    return id;
                }
            }
            catch (Newtonsoft.Json.JsonException)
            {
                throw new ArgumentNullException(_bodyKeyName, "The Idempotency body key is not found.");
            }
            // Reset the stream position for the next middleware/controller
            httpRequest.Body.Position = 0;


        }


        // The "headerKeyName" must be provided as a Header:
        if (!httpRequest.Headers.ContainsKey(_headerKeyName))
        {
            throw new ArgumentNullException(_headerKeyName, "The Idempotency header key is not found.");
        }

        if (!httpRequest.Headers.TryGetValue(_headerKeyName, out var idempotencyKeys))
        {
            throw new ArgumentException("The Idempotency header key value is not found.", _headerKeyName);
        }

        if (idempotencyKeys.Count > 1)
        {
            throw new ArgumentException("Multiple Idempotency keys were found.", _headerKeyName);
        }

        if (idempotencyKeys.Count <= 0 || string.IsNullOrEmpty(idempotencyKeys.First()))
        {
            throw new ArgumentNullException(_headerKeyName, "An Idempotency header value is not found.");
        }

        return idempotencyKeys.ToString();
    }

    /// <summary>
    /// Try to get the IdempotencyKey from Headers.
    /// </summary>
    /// <param name="httpRequest"></param>
    /// <param name="idempotencyKey"></param>
    /// <returns></returns>
    private bool TryGetIdempotencyKey(HttpRequest httpRequest, out string idempotencyKey)
    {
        idempotencyKey = string.Empty;


        if (!string.IsNullOrEmpty(_bodyKeyName) && httpRequest.ContentType != null
           && httpRequest.ContentType.Contains("application/json") && httpRequest.Body.CanSeek)
        {
            // Reset the request body stream position
            httpRequest.Body.Position = 0;

            using var reader = new StreamReader(httpRequest.Body);
            var body = reader.ReadToEnd();

            try
            {
                // Parse the JSON body
                var jsonDocument = JsonDocument.Parse(body);
                var rootElement = jsonDocument.RootElement;

                // Case-insensitive search for "_bodyKeyName"
                string id = null;
                foreach (var property in rootElement.EnumerateObject())
                {
                    if (string.Equals(property.Name, _bodyKeyName, StringComparison.OrdinalIgnoreCase))
                    {
                        id = property.Value.GetString();
                        break;
                    }
                }

                if (id != null)
                {
                    httpRequest.Body.Position = 0;
                    idempotencyKey = id;
                    return true;
                }
            }
            catch (Newtonsoft.Json.JsonException)
            {
                return false;
            }
            httpRequest.Body.Position = 0;

            // Reset the stream position for the next middleware/controller
            return false;
        }


        // The "headerKeyName" must be provided as a Header:
        if (!httpRequest.Headers.ContainsKey(_headerKeyName))
        {
            return false;
        }

        if (!httpRequest.Headers.TryGetValue(_headerKeyName, out var idempotencyKeys))
        {
            return false;
        }

        if (idempotencyKeys.Count > 1)
        {
            return false;
        }

        if (idempotencyKeys.Count <= 0 || string.IsNullOrEmpty(idempotencyKeys.First()))
        {
            return false;
        }

        idempotencyKey = idempotencyKeys.ToString();
        return true;
    }
}

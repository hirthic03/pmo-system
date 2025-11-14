using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace PMO.API.Authentication;

public class ApiKeyAuthenticationHandler : AuthenticationHandler<ApiKeyAuthenticationOptions>
{
    private const string ApiKeyHeaderName = "X-API-Key";
    private readonly IApiKeyService _apiKeyService;
    
    public ApiKeyAuthenticationHandler(
        IOptionsMonitor<ApiKeyAuthenticationOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        ISystemClock clock,
        IApiKeyService apiKeyService)
        : base(options, logger, encoder, clock)
    {
        _apiKeyService = apiKeyService;
    }
    
    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.ContainsKey(ApiKeyHeaderName))
        {
            return AuthenticateResult.NoResult();
        }
        
        var apiKey = Request.Headers[ApiKeyHeaderName].ToString();
        
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            return AuthenticateResult.Fail("Invalid API key");
        }
        
        var validationResult = await _apiKeyService.ValidateApiKeyAsync(apiKey);
        
        if (!validationResult.IsValid)
        {
            return AuthenticateResult.Fail("Invalid API key");
        }
        
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, validationResult.ClientId),
            new Claim(ClaimTypes.Name, validationResult.ClientName),
            new Claim("ApiKey", apiKey)
        };
        
        foreach (var scope in validationResult.Scopes)
        {
            claims.Add(new Claim("scope", scope));
        }
        
        var identity = new ClaimsIdentity(claims, Scheme.Name);
        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, Scheme.Name);
        
        return AuthenticateResult.Success(ticket);
    }
}

public class ApiKeyAuthenticationOptions : AuthenticationSchemeOptions
{
    public string Realm { get; set; } = "PMO API";
}

public interface IApiKeyService
{
    Task<ApiKeyValidationResult> ValidateApiKeyAsync(string apiKey);
    Task<string> GenerateApiKeyAsync(string clientId, string clientName, string[] scopes);
    Task<bool> RevokeApiKeyAsync(string apiKey);
}

public class ApiKeyValidationResult
{
    public bool IsValid { get; set; }
    public string ClientId { get; set; } = string.Empty;
    public string ClientName { get; set; } = string.Empty;
    public string[] Scopes { get; set; } = Array.Empty<string>();
}
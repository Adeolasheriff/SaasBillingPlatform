using System.Text.Json.Serialization;

namespace SaasBillingPlatform.Infrastructure.ExternalServices.Paystack;

public class PaystackInitializeResponse
{
    [JsonPropertyName("status")]
    public bool Status { get; set; }

    [JsonPropertyName("message")]
    public string Message { get; set; } = string.Empty;

    [JsonPropertyName("data")]
    public PaystackInitializeData? Data { get; set; }
}

public class PaystackInitializeData
{
    [JsonPropertyName("authorization_url")] 
    public string AuthorizationUrl { get; set; } = string.Empty;

    [JsonPropertyName("access_code")]  
    public string AccessCode { get; set; } = string.Empty;

    [JsonPropertyName("reference")]
    public string Reference { get; set; } = string.Empty;
}

public class PaystackVerifyResponse
{
    [JsonPropertyName("status")]
    public bool Status { get; set; }

    [JsonPropertyName("message")]
    public string Message { get; set; } = string.Empty;

    [JsonPropertyName("data")]
    public PaystackVerifyData? Data { get; set; }
}

public class PaystackVerifyData
{
    [JsonPropertyName("status")]
    public string Status { get; set; } = string.Empty;

    [JsonPropertyName("reference")]
    public string Reference { get; set; } = string.Empty;

    [JsonPropertyName("amount")]
    public long Amount { get; set; }

    [JsonPropertyName("gateway_response")]
    public string GatewayResponse { get; set; } = string.Empty;

    [JsonPropertyName("customer")]
    public PaystackCustomer? Customer { get; set; }
}

public class PaystackCustomer
{
    [JsonPropertyName("email")]
    public string Email { get; set; } = string.Empty;
}
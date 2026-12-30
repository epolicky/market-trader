using System.Text.Json.Serialization;

namespace MarketTrader.Common.DataModels.Robinhood
{
    public class Token
    {
        [JsonPropertyName("access_token")]
        public required string AccessToken { get; set; }
        [JsonPropertyName("expires_in")]
        public int ExpiresIn { get; set; }
        [JsonPropertyName("token_type")]
        public required string TokenType { get; set; }
        [JsonPropertyName("scope")]
        public required string Scope { get; set; }
        [JsonPropertyName("refresh_token")]
        public required string RefreshToken { get; set; }
    }
}

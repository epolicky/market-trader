namespace MarketTrader.Common.Configurations
{
    public class RobinhoodConfiguration
    {
        public const string SectionName = "Robinhood";

        public required string ClientID { get; set; }
        public required string DeviceToken { get; set; }
        public required string Username { get; set; }
        public required string Password { get; set; }
        public required string BaseUrl { get; set; }
        public required string AccountNumber { get; set; }
    }
}

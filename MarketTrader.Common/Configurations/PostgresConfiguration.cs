namespace MarketTrader.Common.Configurations
{
    public class PostgresConfiguration
    {
        public const string SectionName = "Postgres";

        public required string ConnectionString { get; set; }
    }
}
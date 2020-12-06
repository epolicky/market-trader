# MarketTrader
A .NET Core C# solution built to check the market and trigger buy/sell action.  Planning to include a web application to allow adding Robinhood creds, updating market variables minimums and limits, and testing historical data.

# Projects
Worker Service - Checks the market and triggers buy/sell action.
Web Application - To allow adding Robinhood creds, updating market variables minimums and limits, and testing historical data.
Database - To allow querying existing runs to find which variable values work best.

# Variables
StartTime - When the service can start triggering buy/sell actions.
EndTime - When the service stops triggering buy/sell actions.
PriceChangedQueueLimit - How many price changed percentages the fixed queue can hold.
GracePeriod - How long the service waits after a stock buy until trying to sell.
MarketCapMin - The minimum market cap allowed for a stock to be buyable.
OpenPositionsMin - The minimum open positions allowed for a stock to by buyable.
AverageVolumeMin - The minimum average volume allowed for a stock to be buyable
PricePercentChangedMin - The price changed percentage before a buy can be triggered.
VolumeOverAvgMin - The volume/avg volume percentage before a buy can be triggered.

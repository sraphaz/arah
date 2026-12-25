using Arah.Bff.Services;
using Xunit;

namespace Arah.Tests.Bff.Services;

public sealed class LogRedactionTests
{
    [Theory]
    [InlineData("", "")]
    [InlineData("?territoryId=t1&pageNumber=2", "?territoryId=t1&pageNumber=2")]
    [InlineData("?territoryId=t1&checkIn=2027-06-01&guests=3&south=-23.7", "?territoryId=t1&checkIn=***&guests=***&south=***")]
    [InlineData("http://api/api/v1/stays?checkOut=2027-06-04&scope=all", "http://api/api/v1/stays?checkOut=***&scope=all")]
    [InlineData("http://api/api/v1/stays", "http://api/api/v1/stays")]
    public void Query_HidesValues_AndKeepsNames(string value, string expected) => Assert.Equal(expected, LogRedaction.Query(value));
}

using System.Net;
using AwesomeAssertions;
using Microsoft.AspNetCore.Http;
using Usp;

namespace UspTests;

[TestClass]
public class HelperTests
{
    [TestMethod]
    [DataRow("127.0.0.1", "127.0.0.1", true)]
    [DataRow("::1", "::1", true)]
    [DataRow("::ffff:127.0.0.1", "::ffff:127.0.0.1", true)]
    [DataRow("192.168.1.10", "192.168.1.10", true)]
    [DataRow("::ffff:192.168.1.11", "::ffff:192.168.1.10", false)]
    [DataRow("192.168.1.11", "192.168.1.10", false)]
    [DataRow(null, null, false)]
    public void IsLocal(string? remote, string? local, bool expected)
    {
        var context = new DefaultHttpContext
        {
            Connection =
            {
                RemoteIpAddress = remote == null ? null : IPAddress.Parse(remote),
                LocalIpAddress = local == null ? null : IPAddress.Parse(local)
            }
        };

        Helper.IsLocal(context).Should().Be(expected);
    }
}

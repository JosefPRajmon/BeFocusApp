using FocusApp.Models;

namespace FocusApp.Tests.Models;

public class TimeFormatTests
{
    [Theory]
    [InlineData(0, "<1 min")]
    [InlineData(59, "<1 min")]
    [InlineData(60, "0 h 1 min")]
    [InlineData(61, "0 h 1 min")]
    [InlineData(59 * 60 + 59, "0 h 59 min")]
    [InlineData(3600, "1 h 0 min")]
    [InlineData(65 * 60, "1 h 5 min")]
    [InlineData(25 * 3600 + 7 * 60, "25 h 7 min")]
    public void Duration_FormatsHoursAndMinutes(int seconds, string expected)
    {
        Assert.Equal(expected, TimeFormat.Duration(TimeSpan.FromSeconds(seconds)));
    }
}

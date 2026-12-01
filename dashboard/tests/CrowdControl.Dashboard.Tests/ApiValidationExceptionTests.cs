using CrowdControl.Dashboard.Core.Ports;

namespace CrowdControl.Dashboard.Tests;

/// <summary>
/// A page looks up the messages for one field with For(). The adapter has already normalized
/// the keys to camelCase, so For() only matches that spelling.
/// </summary>
public class ApiValidationExceptionTests
{
    private static readonly ApiValidationException Exception = new ApiValidationException(
        new Dictionary<string, string[]>
        {
            ["name"] = ["A zone with that name already exists", "The name is too long"],
            ["area"] = ["The zone must lie inside the event's area"]
        });

    [Fact]
    public void For_KnownField_ReturnsItsMessagesInOrder()
    {
        Assert.Equal(["A zone with that name already exists", "The name is too long"], Exception.For("name"));
    }

    [Fact]
    public void For_UnknownField_ReturnsNoMessages()
    {
        Assert.Empty(Exception.For("startTime"));
    }

    [Fact]
    public void For_KeyWithADifferentCase_ReturnsNoMessages()
    {
        Assert.Empty(Exception.For("Name"));
    }

    [Fact]
    public void Message_ListsEveryFieldAndMessage()
    {
        Assert.Contains("name: A zone with that name already exists The name is too long", Exception.Message);
        Assert.Contains("area: The zone must lie inside the event's area", Exception.Message);
    }
}

using System.Reflection;
using System.Text.Json;
using qatu.infrastructure.service;

namespace qatu.tests.unit.infrastructure.service;

public class RoleServiceImplParseRolesTests
{
    private static readonly MethodInfo ParseRolesMethod = typeof(RoleServiceImpl)
        .GetMethod("ParseRoles", BindingFlags.Instance | BindingFlags.NonPublic)!;

    private readonly RoleServiceImpl _service = new();

    [Fact]
    public void ParseRoles_WithNull_ReturnsEmpty()
    {
        Assert.Empty(ParseRoles(null));
    }

    [Fact]
    public void ParseRoles_WithSingleString_ReturnsThatRole()
    {
        Assert.Equal(new[] { "Admin" }, ParseRoles("Admin"));
    }

    [Fact]
    public void ParseRoles_WithJsonArrayOfStrings_ReturnsAllRoles()
    {
        var element = JsonSerializer.Deserialize<JsonElement>("[\"Admin\",\"Customer\"]");

        Assert.Equal(new[] { "Admin", "Customer" }, ParseRoles(element));
    }

    [Fact]
    public void ParseRoles_WithJsonArrayContainingNonStrings_KeepsOnlyStrings()
    {
        var element = JsonSerializer.Deserialize<JsonElement>("[\"Admin\", 5, null, true, \"Salesperson\"]");

        Assert.Equal(new[] { "Admin", "Salesperson" }, ParseRoles(element));
    }

    [Fact]
    public void ParseRoles_WithEmptyJsonArray_ReturnsEmpty()
    {
        var element = JsonSerializer.Deserialize<JsonElement>("[]");

        Assert.Empty(ParseRoles(element));
    }

    [Fact]
    public void ParseRoles_WithJsonString_ReturnsThatRole()
    {
        var element = JsonSerializer.Deserialize<JsonElement>("\"Customer\"");

        Assert.Equal(new[] { "Customer" }, ParseRoles(element));
    }

    [Theory]
    [InlineData("42")]
    [InlineData("true")]
    [InlineData("null")]
    [InlineData("{\"role\":\"Admin\"}")]
    public void ParseRoles_WithUnsupportedJsonKinds_ReturnsEmpty(string json)
    {
        var element = JsonSerializer.Deserialize<JsonElement>(json);

        Assert.Empty(ParseRoles(element));
    }

    [Fact]
    public void ParseRoles_WithStringArray_ReturnsAllRoles()
    {
        Assert.Equal(new[] { "Admin", "Customer" }, ParseRoles(new[] { "Admin", "Customer" }));
    }

    [Fact]
    public void ParseRoles_WithEnumerableContainingNullOrBlankEntries_SkipsThem()
    {
        var values = new List<object?> { "Admin", null, "", "   ", "Customer" };

        Assert.Equal(new[] { "Admin", "Customer" }, ParseRoles(values));
    }

    [Fact]
    public void ParseRoles_WithUnsupportedType_ReturnsEmpty()
    {
        Assert.Empty(ParseRoles(123));
    }

    private List<string> ParseRoles(object? value)
    {
        var result = ParseRolesMethod.Invoke(_service, new[] { value });
        return ((IEnumerable<string>)result!).ToList();
    }
}
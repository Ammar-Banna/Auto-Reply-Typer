using AutoReplyTyper.Core;

namespace AutoReplyTyper.Core.Tests;

public class TemplateFieldsTests
{
    [Fact]
    public void Finds_each_field_once_in_order() =>
        Assert.Equal(["Start Date", "اسم العميل"],
            TemplateFields.Extract("From [Start Date] to [اسم العميل], again [Start Date]"));

    [Theory]
    [InlineData("مرحبا و[اسم العميل]")]
    [InlineData("رسالة لـ[اسم العميل]")]
    [InlineData("مرحبًا[اسم العميل]")]
    [InlineData("([اسم العميل])")]
    public void Finds_a_field_joined_to_an_arabic_prefix(string text) =>
        Assert.Equal(["اسم العميل"], TemplateFields.Extract(text));

    [Theory]
    [InlineData("items[index]")]
    [InlineData("see [1] and [ ] and []")]
    [InlineData("array[0] = {x}")]
    [InlineData("[broken\nacross lines]")]
    [InlineData("no fields (at all) +50% ~ ^")]
    public void Leaves_other_brackets_alone(string text) => Assert.Empty(TemplateFields.Extract(text));

    [Fact]
    public void Fills_values_and_keeps_blank_ones_as_written()
    {
        var values = new Dictionary<string, string> { ["A b"] = "x", ["C"] = " " };
        Assert.Equal("x x [C] [D]", TemplateFields.Fill("[A b] [A b] [C] [D]", values));
    }

    [Fact]
    public void A_value_that_looks_like_a_field_is_not_expanded()
    {
        var values = new Dictionary<string, string> { ["A"] = "[B] $1", ["B"] = "no" };
        Assert.Equal("[B] $1", TemplateFields.Fill("[A]", values));
    }
}

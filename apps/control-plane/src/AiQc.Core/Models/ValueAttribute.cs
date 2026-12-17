namespace AiQc.Core.Models;

public class ValueAttribute : Attribute
{
    public string Value { get; set; }

    public ValueAttribute(string value)
    {
        Value = value;
    }
}

namespace Playground.Utils.Extensions;

using System.Text.Json;
using System.Text.Json.Serialization;

public static class CommonExtensions
{
    private static readonly JsonSerializerOptions BeautifyOptions = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public static bool HasPassed(this DateTime date) => date < DateTime.Now;

    // obj.GetType(): serialize the runtime type, so that all properties of derived/anonymous types are written.
    public static string Beautify(this object obj, JsonSerializerOptions options = null)
        => JsonSerializer.Serialize(obj, obj?.GetType() ?? typeof(object), options ?? BeautifyOptions);
}

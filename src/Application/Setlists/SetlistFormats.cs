using System;
using System.IO;

namespace Presentador.Setlists;

public static class SetlistFormats
{
    public const string XmlExtension = "pbpl";
    public const string JsonExtension = "json";

    public static bool Supports(string path) => IsXml(path) || IsJson(path);

    public static bool IsXml(string path) => HasExtension(path, XmlExtension);

    public static bool IsJson(string path) => HasExtension(path, JsonExtension);

    private static bool HasExtension(string path, string extension) =>
        string.Equals(Path.GetExtension(path), "." + extension, StringComparison.OrdinalIgnoreCase);
}

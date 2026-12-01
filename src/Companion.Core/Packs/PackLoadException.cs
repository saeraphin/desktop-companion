namespace Companion.Core.Packs;

/// <summary>A creature pack or sheet is missing something or malformed. The message says what and where.</summary>
public sealed class PackLoadException : Exception
{
    public PackLoadException(string message) : base(message) { }
    public PackLoadException(string message, Exception inner) : base(message, inner) { }
}

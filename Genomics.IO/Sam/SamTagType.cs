namespace Genomics.IO.Sam;

/// <summary>
/// The SAM optional-field value types indicated by the second character of a
/// <c>TAG:TYPE:VALUE</c> field.
/// </summary>
public enum SamTagType
{
    /// <summary>A single printable character (<c>A</c>).</summary>
    Character = 'A',

    /// <summary>A signed 32-bit integer (<c>i</c>).</summary>
    Integer = 'i',

    /// <summary>A single-precision float (<c>f</c>).</summary>
    Float = 'f',

    /// <summary>A printable string (<c>Z</c>).</summary>
    String = 'Z',

    /// <summary>A hexadecimal byte array (<c>H</c>).</summary>
    Hex = 'H',

    /// <summary>A typed numeric array (<c>B</c>), one element type (<c>c C s S i f</c>).</summary>
    ByteArray = 'B',
}
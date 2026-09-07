#if NETSTANDARD2_0

namespace System.Runtime.CompilerServices;

// <summary>
// Polyfill that enables C# record types on netstandard2.0. The type exists only
// in the netstandard2.0 build and is absent from the net10.0 build.
// </summary>
internal static class IsExternalInit
{
}

#endif
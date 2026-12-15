// Licensed to the project contributors.
// The license conditions are provided in the LICENSE file located in the project root

#if !NET
using System;
#endif

namespace FileLicenseMatcher.SPDX
{
    internal static class RegexTimeout
    {
        public const int Milliseconds = 10_000;
#if !NET
        public static TimeSpan Duration { get; } = TimeSpan.FromMilliseconds(Milliseconds);
#endif
    }
}

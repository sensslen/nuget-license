// Licensed to the project contributors.
// The license conditions are provided in the LICENSE file located in the project root

using System.Text.RegularExpressions;

namespace FileLicenseMatcher.SPDX
{
    internal static partial class CommentPatterns
    {
        private const string StartCommentCharPattern = "(//|/\\*|\\*|#|' |REM |<!--|--|;|\\(\\*|\\{-)|\\.\\\\\"";
        private const string EndCommentRegex = "(\\*/|-->|-}|\\*\\)|\\s\\*)\\s*$";
        private const string StartCommentRegex = "^\\s*" + StartCommentCharPattern;
        private const string BeginOptionalCommentRegex = "^\\s*<<beginOptional>>\\s*" + StartCommentCharPattern;

#if NET
        [GeneratedRegex(EndCommentRegex, RegexOptions.None, RegexTimeout.Milliseconds)]
        public static partial Regex EndCommentPattern { get; }
        [GeneratedRegex(StartCommentRegex, RegexOptions.None, RegexTimeout.Milliseconds)]
        public static partial Regex StartCommentPattern { get; }
        [GeneratedRegex(BeginOptionalCommentRegex, RegexOptions.None, RegexTimeout.Milliseconds)]
        public static partial Regex BeginOptionalCommentPattern { get; }
#else
        public static Regex EndCommentPattern { get; } = new(EndCommentRegex, RegexOptions.Compiled, RegexTimeout.Duration);
        public static Regex StartCommentPattern { get; } = new(StartCommentRegex, RegexOptions.Compiled, RegexTimeout.Duration);
        public static Regex BeginOptionalCommentPattern { get; } = new(BeginOptionalCommentRegex, RegexOptions.Compiled, RegexTimeout.Duration);
#endif
    }
}

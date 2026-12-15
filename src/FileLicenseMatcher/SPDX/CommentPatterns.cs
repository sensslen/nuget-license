// Licensed to the project contributors.
// The license conditions are provided in the LICENSE file located in the project root

using System.IO;
using System.Text;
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
        private static partial Regex EndCommentPattern { get; }
        [GeneratedRegex(StartCommentRegex, RegexOptions.None, RegexTimeout.Milliseconds)]
        private static partial Regex StartCommentPattern { get; }
        [GeneratedRegex(BeginOptionalCommentRegex, RegexOptions.None, RegexTimeout.Milliseconds)]
        private static partial Regex BeginOptionalCommentPattern { get; }
#else
        private static Regex EndCommentPattern { get; } = new(EndCommentRegex, RegexOptions.Compiled, RegexTimeout.Duration);
        private static Regex StartCommentPattern { get; } = new(StartCommentRegex, RegexOptions.Compiled, RegexTimeout.Duration);
        private static Regex BeginOptionalCommentPattern { get; } = new(BeginOptionalCommentRegex, RegexOptions.Compiled, RegexTimeout.Duration);
#endif

        /**
         * Remove common comment characters from either a template or license text
         * strings
         *
         * @param s string source
         * @return string without comment characters
         */
        public static string RemoveCommentChars(string s)
        {
            if (string.IsNullOrEmpty(s))
            {
                return "";
            }
            StringBuilder sb = new();
            using var reader = new StringReader(s);
            try
            {
                string? line = reader.ReadLine();
                bool firstLine = true;
                while (line != null)
                {
                    line = EndCommentPattern.Replace(line, "");
                    line = StartCommentPattern.Replace(line, "");
                    line = BeginOptionalCommentPattern.Replace(line, "<<beginOptional>>");

                    if (!firstLine)
                    {
                        sb.Append('\n');
                    }
                    else
                    {
                        firstLine = false;
                    }
                    sb.Append(line);
                    line = reader.ReadLine();
                }
            }
            catch (IOException)
            {
                return s;
            }
            return sb.ToString();
        }
    }
}

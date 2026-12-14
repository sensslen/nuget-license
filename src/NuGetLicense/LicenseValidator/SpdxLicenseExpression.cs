// Licensed to the project contributors.
// The license conditions are provided in the LICENSE file located in the project root

using System.Text.RegularExpressions;

namespace NuGetLicense.LicenseValidator
{
    internal sealed class SpdxLicenseExpression
    {
        private const string Id = @"[A-Za-z0-9.-]+";
        private const string DocumentPrefix = @"(?:DocumentRef-" + Id + @":)?";
        private const string NotReference = @"(?!LicenseRef-|AdditionRef-)";

        private static readonly Regex Tokens = new(@"[^\s()]+|[()]");
        private static readonly Regex LicenseOperand = new(@"\A(?:" + DocumentPrefix + "LicenseRef-" + Id + "|" + NotReference + @"[^\s():+]+\+?)\z");
        private static readonly Regex AdditionOperand = new(@"\A(?:" + DocumentPrefix + "AdditionRef-" + Id + "|" + NotReference + Id + @")\z");

        private readonly Func<string, bool> _isAllowed;
        private Match _current;

        private SpdxLicenseExpression(string expression, Func<string, bool> isAllowed)
        {
            _current = Tokens.Match(expression);
            _isAllowed = isAllowed;
        }

        public static bool IsAllowed(string expression, Func<string, bool> isAllowed)
        {
            var parser = new SpdxLicenseExpression(expression, isAllowed);
            return parser.ParseOr() == true && !parser._current.Success;
        }

        private bool? ParseOr()
        {
            if (ParseAnd() is not bool allowed)
                return null;

            while (Consume("OR"))
            {
                if (ParseAnd() is not bool right)
                    return null;

                allowed |= right;
            }
            return allowed;
        }

        private bool? ParseAnd()
        {
            if (ParseTerm() is not bool allowed)
                return null;

            while (Consume("AND"))
            {
                if (ParseTerm() is not bool right)
                    return null;

                allowed &= right;
            }
            return allowed;
        }

        private bool? ParseTerm()
        {
            if (Consume("("))
            {
                bool? allowed = ParseOr();
                return Consume(")") ? allowed : null;
            }

            if (ReadOperand(LicenseOperand) is not { } license)
                return null;

            if (!Consume("WITH"))
                return _isAllowed(license);

            return ReadOperand(AdditionOperand) is { } addition ? _isAllowed($"{license} WITH {addition}") : null;
        }

        private string? ReadOperand(Regex pattern)
        {
            string value = _current.Value;
            if (value.ToUpperInvariant() is "AND" or "OR" or "WITH" || !pattern.IsMatch(value))
                return null;

            _current = _current.NextMatch();
            return value;
        }

        private bool Consume(string token)
        {
            if (!_current.Value.Equals(token, StringComparison.OrdinalIgnoreCase))
                return false;

            _current = _current.NextMatch();
            return true;
        }
    }
}

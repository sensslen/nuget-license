// Licensed to the project contributors.
// The license conditions are provided in the LICENSE file located in the project root

namespace SpdxLicenseExpression
{
    public abstract record SpdxExpression
    {
        private SpdxExpression() { }

        public sealed record Term(string License, string? Exception) : SpdxExpression;

        public sealed record And(SpdxExpression Left, SpdxExpression Right) : SpdxExpression;

        public sealed record Or(SpdxExpression Left, SpdxExpression Right) : SpdxExpression;
    }
}

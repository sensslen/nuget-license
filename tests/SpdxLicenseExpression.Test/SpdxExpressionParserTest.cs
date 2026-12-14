// Licensed to the project contributors.
// The license conditions are provided in the LICENSE file located in the project root

namespace SpdxLicenseExpression.Test
{
    public class SpdxExpressionParserTest
    {
        public class Terms
        {
            [Test]
            [Arguments("MIT", "MIT", null)]
            [Arguments("User-Defined-1.0", "User-Defined-1.0", null)]
            [Arguments(" UNLICENSED ", "UNLICENSED", null)]
            [Arguments("or", "or", null)]
            [Arguments("Or", "Or", null)]
            [Arguments("GPL-2.0+", "GPL-2.0+", null)]
            [Arguments("(MIT)", "MIT", null)]
            [Arguments("((MIT))", "MIT", null)]
            [Arguments("GPL-2.0-only WITH Universal-FOSS-exception-1.0", "GPL-2.0-only", "Universal-FOSS-exception-1.0")]
            [Arguments("MIT WITH Unknown-Terms-1.0", "MIT", "Unknown-Terms-1.0")]
            [Arguments("Apache-2.0 WITH Linux-syscall-note", "Apache-2.0", "Linux-syscall-note")]
            [Arguments("User-Defined-1.0\tWITH\tExtra-Terms", "User-Defined-1.0", "Extra-Terms")]
            [Arguments("GPL-2.0+ WITH Extra-Terms", "GPL-2.0+", "Extra-Terms")]
            public async Task PreservesTheLicenseAndException(string expression, string license, string? exception)
            {
                await Assert.That(SpdxExpressionParser.Parse(expression)).IsEqualTo(new SpdxExpression.Term(license, exception));
            }
        }

        public class Precedence
        {
            [Test]
            public async Task AndBindsBeforeOr()
            {
                var expected = new SpdxExpression.Or(
                    new SpdxExpression.Term("MIT", null),
                    new SpdxExpression.And(new SpdxExpression.Term("Apache-2.0", null), new SpdxExpression.Term("BSD-3-Clause", null)));

                await Assert.That(SpdxExpressionParser.Parse("MIT OR Apache-2.0 AND BSD-3-Clause")).IsEqualTo(expected);
            }

            [Test]
            public async Task ParenthesesOverridePrecedence()
            {
                var expected = new SpdxExpression.And(
                    new SpdxExpression.Or(new SpdxExpression.Term("MIT", null), new SpdxExpression.Term("Apache-2.0", null)),
                    new SpdxExpression.Term("BSD-3-Clause", null));

                await Assert.That(SpdxExpressionParser.Parse("(MIT OR Apache-2.0)AND BSD-3-Clause")).IsEqualTo(expected);
            }

            [Test]
            public async Task TheSameIdentifierCanBeALicenseAndAnException()
            {
                var expected = new SpdxExpression.Or(
                    new SpdxExpression.Term("MIT", "New-Terms"),
                    new SpdxExpression.Term("New-Terms", null));

                await Assert.That(SpdxExpressionParser.Parse("MIT WITH New-Terms OR New-Terms")).IsEqualTo(expected);
            }

            [Test]
            public async Task OnlyUppercaseUnlicensedIsReserved()
            {
                var expected = new SpdxExpression.Or(
                    new SpdxExpression.Term("unlicensed", null),
                    new SpdxExpression.Term("MIT", null));

                await Assert.That(SpdxExpressionParser.Parse("unlicensed OR MIT")).IsEqualTo(expected);
            }
        }

        public class InvalidSyntax
        {
            [Test]
            [Arguments(null)]
            [Arguments("")]
            [Arguments("  ")]
            [Arguments("MIT Apache-2.0")]
            [Arguments("OR MIT")]
            [Arguments("()")]
            [Arguments("(MIT")]
            [Arguments("MIT)")]
            [Arguments("MIT OR")]
            [Arguments("MIT or Apache-2.0")]
            [Arguments("MIT and Apache-2.0")]
            [Arguments("MIT Or Apache-2.0")]
            [Arguments("MIT with One")]
            [Arguments("MIT WITH")]
            [Arguments("MIT WITH One WITH Two")]
            [Arguments("(MIT OR Apache-2.0) WITH One")]
            [Arguments("MIT +")]
            [Arguments("MIT WITH One+")]
            [Arguments("MIT WITH(One)")]
            [Arguments("UNLICENSED OR MIT")]
            [Arguments("UNLICENSED+")]
            [Arguments("(UNLICENSED)")]
            [Arguments("MIT WITH UNLICENSED")]
            [Arguments("LicenseRef-Local")]
            [Arguments("LICENSEREF-Local")]
            [Arguments("LicenseRef-Local+")]
            [Arguments("DocumentRef-Policy:LicenseRef-Local")]
            [Arguments("MIT WITH LicenseRef-Local")]
            [Arguments("MIT WITH AdditionRef-Extra")]
            [Arguments("MIT WITH DocumentRef-Policy:AdditionRef-Extra")]
            [Arguments("AdditionRef-Extra")]
            [Arguments("DocumentRef-Policy")]
            [Arguments("Vendor:EULA")]
            [Arguments("LicenseRef-Acme_Internal")]
            public async Task RejectsMalformedExpressions(string? expression)
            {
                await Assert.That(SpdxExpressionParser.Parse(expression)).IsNull();
            }
        }
    }
}

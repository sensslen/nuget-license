// Licensed to the project contributors.
// The license conditions are provided in the LICENSE file located in the project root

using FileLicenseMatcher.SPDX.JavaCore;

namespace FileLicenseMatcher.Test.SPDX
{
    public class LicenseTextHelperTest
    {
        [Test]
        public async Task TokenizeLicenseText_Should_Split_Words_And_Punctuation_With_Locations()
        {
            string test = "Now is the.time,for? \"all\" good men.";
            Dictionary<int, LineColumn> tokenToLocation = new();
            IReadOnlyList<string> result = LicenseTextHelper.tokenizeLicenseText(test, tokenToLocation);

            await Assert.That(result.Count).IsEqualTo(14);
            await Assert.That(result[0]).IsEqualTo("now");
            await Assert.That(result[1]).IsEqualTo("is");
            await Assert.That(result[2]).IsEqualTo("the");
            await Assert.That(result[3]).IsEqualTo(".");
            await Assert.That(result[4]).IsEqualTo("time");
            await Assert.That(result[5]).IsEqualTo(",");
            await Assert.That(result[6]).IsEqualTo("for");
            await Assert.That(result[7]).IsEqualTo("?");
            await Assert.That(result[8]).IsEqualTo("\"");
            await Assert.That(result[9]).IsEqualTo("all");
            await Assert.That(result[10]).IsEqualTo("\"");
            await Assert.That(result[11]).IsEqualTo("good");
            await Assert.That(result[12]).IsEqualTo("men");
            await Assert.That(result[13]).IsEqualTo(".");
            await Assert.That(tokenToLocation[0].Column).IsEqualTo(0);
            await Assert.That(tokenToLocation[1].Column).IsEqualTo(4);
            await Assert.That(tokenToLocation[2].Column).IsEqualTo(7);
            await Assert.That(tokenToLocation[3].Column).IsEqualTo(10);
            await Assert.That(tokenToLocation[4].Column).IsEqualTo(11);
            await Assert.That(tokenToLocation[5].Column).IsEqualTo(15);
            await Assert.That(tokenToLocation[6].Column).IsEqualTo(16);
            await Assert.That(tokenToLocation[7].Column).IsEqualTo(19);
            await Assert.That(tokenToLocation[8].Column).IsEqualTo(21);
            await Assert.That(tokenToLocation[9].Column).IsEqualTo(22);
            await Assert.That(tokenToLocation[10].Column).IsEqualTo(25);
            await Assert.That(tokenToLocation[11].Column).IsEqualTo(27);
            await Assert.That(tokenToLocation[12].Column).IsEqualTo(32);
            await Assert.That(tokenToLocation[13].Column).IsEqualTo(35);
        }

        [Test]
        public async Task RegressionTokenString_Should_Normalize_MultiWord_CopyrightHolder()
        {
            string test = "THIS SOFTWARE IS PROVIDED BY COPYRIGHT HOLDER \"AS IS\" AND";
            Dictionary<int, LineColumn> tokenToLocation = new();
            IReadOnlyList<string> result = LicenseTextHelper.tokenizeLicenseText(test, tokenToLocation);

            await Assert.That(result.Count).IsEqualTo(11);
            await Assert.That(result[0]).IsEqualTo("this");
            await Assert.That(result[1]).IsEqualTo("software");
            await Assert.That(result[2]).IsEqualTo("is");
            await Assert.That(result[3]).IsEqualTo("provided");
            await Assert.That(result[4]).IsEqualTo("by");
            await Assert.That(result[5]).IsEqualTo("copyright-holder");
            await Assert.That(result[6]).IsEqualTo("\"");
            await Assert.That(result[7]).IsEqualTo("as");
            await Assert.That(result[8]).IsEqualTo("is");
            await Assert.That(result[9]).IsEqualTo("\"");
            await Assert.That(result[10]).IsEqualTo("and");
            await Assert.That(tokenToLocation[0].Column).IsEqualTo(0);
            await Assert.That(tokenToLocation[1].Column).IsEqualTo(5);
            await Assert.That(tokenToLocation[2].Column).IsEqualTo(14);
            await Assert.That(tokenToLocation[3].Column).IsEqualTo(17);
            await Assert.That(tokenToLocation[4].Column).IsEqualTo(26);
            await Assert.That(tokenToLocation[5].Column).IsEqualTo(29);
            await Assert.That(tokenToLocation[6].Column).IsEqualTo(46);
            await Assert.That(tokenToLocation[7].Column).IsEqualTo(47);
            await Assert.That(tokenToLocation[8].Column).IsEqualTo(50);
            await Assert.That(tokenToLocation[9].Column).IsEqualTo(52);
            await Assert.That(tokenToLocation[10].Column).IsEqualTo(54);
        }

        [Test]
        public async Task TokenizeLicenseText_Should_Handle_Odd_Whitespace_Characters()
        {
            string test = "COPYRIGHT \u00A0\u00A0I B M \u00A0\u00A0CORPORATION 2002";
            Dictionary<int, LineColumn> tokenToLocation = new();
            IReadOnlyList<string> result = LicenseTextHelper.tokenizeLicenseText(test, tokenToLocation);

            await Assert.That(result.Count).IsEqualTo(6);
            await Assert.That(result[0]).IsEqualTo("copyright");
            await Assert.That(result[1]).IsEqualTo("i");
            await Assert.That(result[2]).IsEqualTo("b");
            await Assert.That(result[3]).IsEqualTo("m");
            await Assert.That(result[4]).IsEqualTo("corporation");
            await Assert.That(result[5]).IsEqualTo("2002");

            test = "Claims     If";
            result = LicenseTextHelper.tokenizeLicenseText(test, tokenToLocation);
            await Assert.That(result.Count).IsEqualTo(2);
            await Assert.That(result[0]).IsEqualTo("claims");
            await Assert.That(result[1]).IsEqualTo("if");
        }
    }
}

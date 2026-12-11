// Licensed to the project contributors.
// The license conditions are provided in the LICENSE file located in the project root

using FileLicenseMatcher.SPDX.JavaCore;
using FileLicenseMatcher.SPDX.JavaLibrary;
using RuleType = FileLicenseMatcher.SPDX.JavaCore.LicenseTemplateRule.RuleType;

namespace FileLicenseMatcher.Test.SPDX
{
    public class CompareTemplateOutputHandlerTest
    {
        private const string TestFilesPrefix = "FileLicenseMatcher.Test.SPDX.TestFiles.";
        private const string TemplateSuffix = ".template.txt";

        public static IEnumerable<string> GetMatchingLicenseIds()
        {
            System.Reflection.Assembly assembly = System.Reflection.Assembly.GetExecutingAssembly();
            HashSet<string> resourceNames = new(assembly.GetManifestResourceNames(), StringComparer.Ordinal);

            foreach (string name in resourceNames
                .Where(n => n.StartsWith(TestFilesPrefix, StringComparison.Ordinal)
                    && n.EndsWith(TemplateSuffix, StringComparison.Ordinal))
                .OrderBy(n => n, StringComparer.Ordinal))
            {
                string licenseId = name.Substring(
                    TestFilesPrefix.Length,
                    name.Length - TestFilesPrefix.Length - TemplateSuffix.Length);
                string licenseTextResource = $"{TestFilesPrefix}{licenseId}.txt";
                if (!resourceNames.Contains(licenseTextResource))
                {
                    throw new FileNotFoundException($"Embedded license text file not found for template '{name}': {licenseTextResource}");
                }

                yield return licenseId;
            }
        }

        private static string ReadTestFile(string fileName)
        {
            System.Reflection.Assembly assembly = System.Reflection.Assembly.GetExecutingAssembly();
            using Stream? stream = assembly.GetManifestResourceStream(TestFilesPrefix + fileName);
            if (stream is null)
            {
                throw new FileNotFoundException($"Embedded test file not found: {TestFilesPrefix + fileName}");
            }
            using StreamReader reader = new(stream);
            List<string> lines = [];
            while (reader.ReadLine() is { } line)
            {
                lines.Add(line);
            }
            return string.Join("\n", lines);
        }

        [Test]
        public async Task CompareTemplateOutputHandler_Should_Match_Empty_Template()
        {
            CompareTemplateOutputHandler ctoh = new("test");
            ctoh.completeParsing();
            await Assert.That(ctoh.matches()).IsTrue();
        }

        [Test]
        public async Task OptionalText_Should_Match_In_All_Positions()
        {
            string l1 = "Line 1\n";
            string l2 = "Line 2\n";
            string l3 = "Line 3\n";
            string l4 = "Line 4";

            // optional in middle
            string compareText = l1 + l4;
            CompareTemplateOutputHandler ctoh = new(compareText);
            ctoh.text(l1);
            ctoh.beginOptional(new LicenseTemplateRule("OptionalRule", RuleType.BEGIN_OPTIONAL));
            ctoh.text(l2);
            ctoh.text(l3);
            ctoh.endOptional(new LicenseTemplateRule("EndOptional", RuleType.END_OPTIONAL));
            ctoh.text(l4);
            ctoh.completeParsing();
            await Assert.That(ctoh.matches()).IsTrue();

            // optional at beginning
            compareText = l3 + l4;
            ctoh = new CompareTemplateOutputHandler(compareText);
            ctoh.beginOptional(new LicenseTemplateRule("OptionalRule", RuleType.BEGIN_OPTIONAL));
            ctoh.text(l1);
            ctoh.text(l2);
            ctoh.endOptional(new LicenseTemplateRule("EndOptional", RuleType.END_OPTIONAL));
            ctoh.text(l3);
            ctoh.text(l4);
            ctoh.completeParsing();
            await Assert.That(ctoh.matches()).IsTrue();

            // optional at end
            compareText = l1 + l2 + l3;
            ctoh = new CompareTemplateOutputHandler(compareText);
            ctoh.text(l1);
            ctoh.text(l2);
            ctoh.text(l3);
            ctoh.beginOptional(new LicenseTemplateRule("OptionalRule", RuleType.BEGIN_OPTIONAL));
            ctoh.text(l4);
            ctoh.endOptional(new LicenseTemplateRule("EndOptional", RuleType.END_OPTIONAL));
            ctoh.completeParsing();
            await Assert.That(ctoh.matches()).IsTrue();

            // optional code present
            compareText = l1 + l2 + l3 + l4;
            ctoh = new CompareTemplateOutputHandler(compareText);
            ctoh.text(l1);
            ctoh.beginOptional(new LicenseTemplateRule("OptionalRule", RuleType.BEGIN_OPTIONAL));
            ctoh.text(l2);
            ctoh.text(l3);
            ctoh.endOptional(new LicenseTemplateRule("EndOptional", RuleType.END_OPTIONAL));
            ctoh.text(l4);
            ctoh.completeParsing();
            await Assert.That(ctoh.matches()).IsTrue();
        }

        [Test]
        public async Task NormalText_Should_Match_And_Detect_Mismatches()
        {
            string line1 = "this is line one\n";
            string line2 = "this line 2 is another line\n";
            string line3 = "yet another third line\n";
            string compareText = line1 + line2 + line3;

            // success scenario
            CompareTemplateOutputHandler ctoh = new(compareText);
            ctoh.text(line1);
            ctoh.text(line2);
            ctoh.text(line3);
            ctoh.completeParsing();
            await Assert.That(ctoh.matches()).IsTrue();

            // mismatched line
            ctoh = new CompareTemplateOutputHandler(compareText);
            ctoh.text(line1);
            ctoh.text("wait - this doesn't match");
            ctoh.text(line3);
            ctoh.completeParsing();
            await Assert.That(ctoh.matches()).IsFalse();

            // off the end of the compare text
            ctoh = new CompareTemplateOutputHandler(compareText);
            ctoh.text(line1);
            ctoh.text(line2);
            ctoh.text(line3);
            ctoh.text("more off the end");
            ctoh.completeParsing();
            await Assert.That(ctoh.matches()).IsFalse();
        }

        [Test]
        public async Task VariableRule_Should_Match_And_Detect_Mismatches()
        {
            string line1 = "this is line one\n";
            string line2 = "this line 2 is another line\n";
            string line2Match = "this\\sline\\s.+another\\sline";
            string line2MissMatch = "this\\sline\\s.+oops\\sline";
            string line2PartialMatch = "this\\sline\\s.+another";
            string line3 = "yet another third line\n";
            string compareText = line1 + line2 + line3;

            // success scenario
            CompareTemplateOutputHandler ctoh = new(compareText);
            ctoh.text(line1);
            LicenseTemplateRule variableRule = new("Variable Rule", RuleType.VARIABLE, line2, line2Match, "Example: " + line2);
            ctoh.variableRule(variableRule);
            ctoh.text(line3);
            ctoh.completeParsing();
            await Assert.That(ctoh.matches()).IsTrue();

            // success scenario - match at end
            string partialCompareText = line1 + line2;
            ctoh = new CompareTemplateOutputHandler(partialCompareText);
            ctoh.text(line1);
            variableRule = new LicenseTemplateRule("Variable Rule", RuleType.VARIABLE, line2, line2Match, "Example: " + line2);
            ctoh.variableRule(variableRule);
            ctoh.completeParsing();
            await Assert.That(ctoh.matches()).IsTrue();

            // non-matching
            ctoh = new CompareTemplateOutputHandler(compareText);
            ctoh.text(line1);
            variableRule = new LicenseTemplateRule("Variable Rule", RuleType.VARIABLE, line2, line2MissMatch, "Example: " + line2);
            ctoh.variableRule(variableRule);
            ctoh.text(line3);
            ctoh.completeParsing();
            await Assert.That(ctoh.matches()).IsFalse();

            // extra word
            ctoh = new CompareTemplateOutputHandler(compareText);
            ctoh.text(line1);
            variableRule = new LicenseTemplateRule("Variable Rule", RuleType.VARIABLE, line2, line2PartialMatch, "Example: " + line2);
            ctoh.variableRule(variableRule);
            ctoh.text(line3);
            ctoh.completeParsing();
            await Assert.That(ctoh.matches()).IsFalse();
        }

        [Test]
        [MethodDataSource(nameof(GetMatchingLicenseIds))]
        public async Task Regression_Template_Should_Match_License_Text(string licenseName)
        {
            string compareText = ReadTestFile($"{licenseName}.txt");
            string templateText = ReadTestFile($"{licenseName}.template.txt");
            CompareTemplateOutputHandler templateOutputHandler = new(compareText);
            SpdxLicenseTemplateHelper.parseTemplate(templateText, templateOutputHandler);

            await Assert.That(templateOutputHandler.matches())
                .IsTrue()
                .Because(templateOutputHandler.Differences.DifferenceMessage);
        }

        [Test]
        public async Task CompareAlphabetDiffMessage_Should_Report_Mismatch_Location()
        {
            string templateText = "a b c d e f g h i j k l m n o p q r s t u v w x y z";
            string compareText = "a b\tc d e f g h i j k l m n o p\nq r s t u v w x y zebra";
            CompareTemplateOutputHandler templateOutputHandler = new(compareText);
            SpdxLicenseTemplateHelper.parseTemplate(templateText, templateOutputHandler);

            await Assert.That(templateOutputHandler.matches()).IsFalse();
            await Assert.That(templateOutputHandler.Differences.DifferenceMessage)
                .IsEqualTo($"Normal text of license does not match starting at line #2 column #18 \"zebra\" when comparing to template text \"{templateText}\"");
            await Assert.That(templateOutputHandler.Differences.Differences.Count).IsEqualTo(1);

            LineColumn lineColumn = templateOutputHandler.Differences.Differences[0];
            await Assert.That(lineColumn.Line).IsEqualTo(2);
            await Assert.That(lineColumn.Column).IsEqualTo(18);
            await Assert.That(lineColumn.Len).IsEqualTo(5);

            string line = compareText.Split('\n')[lineColumn.Line - 1];
            string failedToken = line.Substring(lineColumn.Column, lineColumn.Len);
            await Assert.That(failedToken).IsEqualTo("zebra");
        }

        [Test]
        public async Task CompareAlphabetVarDiffMessage_Should_Report_Additional_Trailing_Text()
        {
            string templateText = "a<<var;name=\"more\";original=\"\";match=\"[b-y\\s]*\">><<beginOptional>>z<<endOptional>>";
            string compareText = "a b\tc d e f g h i j k l m n o p\nq r s t u v w x y z end";
            CompareTemplateOutputHandler templateOutputHandler = new(compareText);
            SpdxLicenseTemplateHelper.parseTemplate(templateText, templateOutputHandler);

            await Assert.That(templateOutputHandler.matches()).IsFalse();
            await Assert.That(templateOutputHandler.Differences.DifferenceMessage)
                .IsEqualTo("Additional text found after the end of the expected license text starting at line #2 column #20 \"end\"");
            await Assert.That(templateOutputHandler.Differences.Differences.Count).IsEqualTo(1);

            LineColumn lineColumn = templateOutputHandler.Differences.Differences[0];
            await Assert.That(lineColumn.Line).IsEqualTo(2);
            await Assert.That(lineColumn.Column).IsEqualTo(20);
            await Assert.That(lineColumn.Len).IsEqualTo(3);

            string line = compareText.Split('\n')[lineColumn.Line - 1];
            string failedToken = line.Substring(lineColumn.Column, lineColumn.Len);
            await Assert.That(failedToken).IsEqualTo("end");
        }
    }
}

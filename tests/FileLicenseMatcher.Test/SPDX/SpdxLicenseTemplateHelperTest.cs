// Licensed to the project contributors.
// The license conditions are provided in the LICENSE file located in the project root

using FileLicenseMatcher.SPDX.JavaCore;
using RuleType = FileLicenseMatcher.SPDX.JavaCore.LicenseTemplateRule.RuleType;

namespace FileLicenseMatcher.Test.SPDX
{
    public class SpdxLicenseTemplateHelperTest
    {
        private const string PARSE_OPTIONAL_RULE_NAME = "OptionalRuleName";
        private const string PARSE_VARIABLE_RULE_NAME = "VariableRuleName";
        private const string PARSE_OPTIONAL_TEXT = "Optional Text";
        private const string PARSE_NORMAL_TEXT = "Normal Text";
        private const string PARSE_TEXT_STRING = PARSE_NORMAL_TEXT + "<<var;name=" + PARSE_VARIABLE_RULE_NAME +
            ";original=original;match=.+this>>" +
            "<<beginOptional;name=" + PARSE_OPTIONAL_RULE_NAME +
            ">>" + PARSE_OPTIONAL_TEXT + "<<endOptional>>";

        private sealed class RecordingTemplateOutputHandler : ILicenseTemplateOutputHandler
        {
            private int _optionalNestLevel;

            public string? OptionalTextString { get; private set; }
            public string? NormalTextString { get; private set; }
            public LicenseTemplateRule? VariableRule { get; private set; }
            public LicenseTemplateRule? OptionalRule { get; private set; }
            public LicenseTemplateRule? EndOptionalRule { get; private set; }

            public void text(string text)
            {
                if (_optionalNestLevel > 0)
                {
                    OptionalTextString = text;
                }
                else
                {
                    NormalTextString = text;
                }
            }

            public void variableRule(LicenseTemplateRule rule)
            {
                VariableRule = rule;
            }

            public void beginOptional(LicenseTemplateRule rule)
            {
                OptionalRule = rule;
                _optionalNestLevel++;
            }

            public void endOptional(LicenseTemplateRule rule)
            {
                EndOptionalRule = rule;
                _optionalNestLevel--;
            }

            public void completeParsing()
            {
            }
        }

        [Test]
        public async Task ParseTemplate_Should_Handle_Empty_And_Populated_Templates()
        {
            string noText = "";
            RecordingTemplateOutputHandler handler = new();
            SpdxLicenseTemplateHelper.parseTemplate(noText, handler);

            await Assert.That(handler.OptionalTextString).IsNull();
            await Assert.That(handler.NormalTextString).IsNull();
            await Assert.That(handler.VariableRule).IsNull();
            await Assert.That(handler.OptionalRule).IsNull();
            await Assert.That(handler.EndOptionalRule).IsNull();

            handler = new RecordingTemplateOutputHandler();
            SpdxLicenseTemplateHelper.parseTemplate(PARSE_TEXT_STRING, handler);

            await Assert.That(handler.NormalTextString).IsEqualTo(PARSE_NORMAL_TEXT);
            await Assert.That(handler.OptionalTextString).IsEqualTo(PARSE_OPTIONAL_TEXT);
            await Assert.That(handler.VariableRule).IsNotNull();
            await Assert.That(handler.VariableRule?.Name).IsEqualTo(PARSE_VARIABLE_RULE_NAME);
            await Assert.That(handler.VariableRule?.Type).IsEqualTo(RuleType.VARIABLE);
            await Assert.That(handler.OptionalRule).IsNotNull();
            await Assert.That(handler.OptionalRule?.Name).IsEqualTo(PARSE_OPTIONAL_RULE_NAME);
            await Assert.That(handler.OptionalRule?.Type).IsEqualTo(RuleType.BEGIN_OPTIONAL);
            await Assert.That(handler.EndOptionalRule).IsNotNull();
            await Assert.That(handler.EndOptionalRule?.Type).IsEqualTo(RuleType.END_OPTIONAL);
        }
    }
}

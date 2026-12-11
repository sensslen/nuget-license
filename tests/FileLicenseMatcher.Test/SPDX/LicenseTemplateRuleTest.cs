// Licensed to the project contributors.
// The license conditions are provided in the LICENSE file located in the project root

using FileLicenseMatcher.SPDX.JavaCore;
using RuleType = FileLicenseMatcher.SPDX.JavaCore.LicenseTemplateRule.RuleType;

namespace FileLicenseMatcher.Test.SPDX
{
    public class LicenseTemplateRuleTest
    {
        private const string PARSEABLE_RULE = "var;original=Copyright (c) <year> <owner>\\nAll rights reserved.;match=Copyright \\(c\\) .+All rights reserved.;name=copyright;example=Copyright (C) 2013 John Doe\\nAll rights reserved.\n";
        private const string RULE_NAME = "copyright";
        private const RuleType RULE_TYPE = RuleType.VARIABLE;
        private const string RULE_ORIGINAL = "Copyright (c) <year> <owner>\nAll rights reserved.";
        private const string RULE_MATCH = "Copyright \\(c\\) .+All rights reserved.";
        private const string RULE_EXAMPLE = "Copyright (C) 2013 John Doe\nAll rights reserved.";

        [Test]
        public async Task ParseLicenseTemplateRule_Should_Populate_All_Properties()
        {
            LicenseTemplateRule rule = new("Name", RuleType.BEGIN_OPTIONAL, "original", "match", "example");
            rule.parseLicenseTemplateRule(PARSEABLE_RULE);

            await Assert.That(rule.Example).IsEqualTo(RULE_EXAMPLE);
            await Assert.That(rule.Name).IsEqualTo(RULE_NAME);
            await Assert.That(rule.Original).IsEqualTo(RULE_ORIGINAL);
            await Assert.That(rule.Type).IsEqualTo(RULE_TYPE);
            await Assert.That(rule.Match).IsEqualTo(RULE_MATCH);
        }

        [Test]
        public async Task BeginOptionalRule_Should_Parse_Type_And_Name()
        {
            string ruleName = "optionalName";
            string ruleStr = "beginOptional;name=" + ruleName;
            LicenseTemplateRule rule = new(ruleStr);

            await Assert.That(rule.Type).IsEqualTo(RuleType.BEGIN_OPTIONAL);
            await Assert.That(rule.Name).IsEqualTo(ruleName);
        }

        [Test]
        public async Task EndOptionalRule_Should_Parse_Type()
        {
            string ruleStr = "endOptional";
            LicenseTemplateRule rule = new(ruleStr);

            await Assert.That(rule.Type).IsEqualTo(RuleType.END_OPTIONAL);
        }
    }
}

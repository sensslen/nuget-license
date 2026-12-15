// Licensed to the project contributors.
// The license conditions are provided in the LICENSE file located in the project root

using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Text.RegularExpressions;

/**
 * SPDX-FileCopyrightText: Copyright (c) 2013 Source Auditor Inc.
 * SPDX-FileType: SOURCE
 * SPDX-License-Identifier: Apache-2.0
 */
namespace FileLicenseMatcher.SPDX.JavaCore;

/**
 * Implements common conversion methods for processing SPDX license templates
 * 
 * @author Gary O'Neall
 */
public static partial class SpdxLicenseTemplateHelper
{
    private const string START_RULE = "<<";
    private const string END_RULE = ">>";
#if NET
    [GeneratedRegex(START_RULE + "\\s*(beginOptional|endOptional|var)", RegexOptions.None, RegexTimeout.Milliseconds)]
    public static partial Regex RulePattern { get; }
    [GeneratedRegex(END_RULE, RegexOptions.None, RegexTimeout.Milliseconds)]
    public static partial Regex EndRulePattern { get; }
#else
    public static Regex RulePattern { get; } = new(START_RULE + "\\s*(beginOptional|endOptional|var)", RegexOptions.Compiled, RegexTimeout.Duration);
    public static Regex EndRulePattern { get; } = new(END_RULE, RegexOptions.Compiled, RegexTimeout.Duration);
#endif

    /**
	 * Parses the license template calling the templateOutputHandler for any text
	 * and rules found
	 * 
	 * @param licenseTemplate       License template to be parsed
	 * @param templateOutputHandler Handles the text, optional text, and variable
	 *                              rules text found
	 * @throws LicenseTemplateRuleException if the rule can not be parsed
	 * @throws LicenseParserException if the license can not be parsed
	 */
    [SuppressMessage("Performance", "CA1859:Use concrete types when possible for improved performance", Justification = "The tests pass their own ILicenseTemplateOutputHandler implementation.")]
    public static void parseTemplate(string licenseTemplate, ILicenseTemplateOutputHandler templateOutputHandler)
    {
        using IEnumerator<Match> ruleMatcher = RulePattern.Matches(licenseTemplate).Cast<Match>().GetEnumerator();
        int end = 0;
        int optionalNestLevel = 0;
        while (ruleMatcher.MoveNext())
        {
            // copy everything up to the start of the find
            string upToTheFind = licenseTemplate.Substring(end, ruleMatcher.Current.Index - end);
            if (!string.IsNullOrWhiteSpace(upToTheFind))
            {
                templateOutputHandler.text(upToTheFind);
            }
            Match endMatch = EndRulePattern.Match(licenseTemplate, ruleMatcher.Current.Index + ruleMatcher.Current.Length);
            if (!endMatch.Success)
            {
                throw (new LicenseTemplateRuleException("Missing end of rule '>>' after text '" + upToTheFind + "'"));
            }
            end = endMatch.Index + endMatch.Length;
            string ruleString = licenseTemplate.Substring(ruleMatcher.Current.Index + START_RULE.Length, end - END_RULE.Length - ruleMatcher.Current.Index - START_RULE.Length);

            LicenseTemplateRule rule = new(ruleString);
            if (rule.Type == LicenseTemplateRule.RuleType.VARIABLE)
            {
                templateOutputHandler.variableRule(rule);
            }
            else if (rule.Type == LicenseTemplateRule.RuleType.BEGIN_OPTIONAL)
            {
                templateOutputHandler.beginOptional(rule);
                optionalNestLevel++;
            }
            else if (rule.Type == LicenseTemplateRule.RuleType.END_OPTIONAL)
            {
                optionalNestLevel--;
                if (optionalNestLevel < 0)
                {
                    throw new LicenseTemplateRuleException(
                            "End optional rule found without a matching begin optional rule after text '" + upToTheFind + "'");
                }
                templateOutputHandler.endOptional(rule);
            }
            else
            {
                throw new LicenseTemplateRuleException(
                        "Unrecognized rule: " + rule.Type + " after text '" + upToTheFind + "'");
            }
        }
        if (optionalNestLevel > 0)
        {
            throw new LicenseTemplateRuleException("Missing EndOptional rule and end of text");
        }
        // copy the rest of the template to the end
        string restOfTemplate = licenseTemplate.Substring(end);
        if (!string.IsNullOrEmpty(restOfTemplate))
        {
            templateOutputHandler.text(restOfTemplate);
        }
        templateOutputHandler.completeParsing();
    }
}

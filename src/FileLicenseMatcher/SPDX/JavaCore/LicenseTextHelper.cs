// Licensed to the project contributors.
// The license conditions are provided in the LICENSE file located in the project root

using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

/**
 * SPDX-FileCopyrightText: Copyright (c) 2024 Source Auditor Inc.
 * SPDX-FileType: SOURCE
 * SPDX-License-Identifier: Apache-2.0
 */
namespace FileLicenseMatcher.SPDX.JavaCore;

/**
 * Static helper class for comparing license text
 * 
 * @author Gary O'Neall
 *
 */
public static partial class LicenseTextHelper
{

    private const string TOKEN_SPLIT_REGEX = "(^|[^\\s.,?'();:\"/\\[\\]<>]{1,100})((\\s|\\.|,|\\?|'|\"|\\(|\\)|;|:|/|\\[|]|<|>|$){1,100})";
#if NET
    [GeneratedRegex(TOKEN_SPLIT_REGEX, RegexOptions.None, RegexTimeout.Milliseconds)]
    public static partial Regex TokenSplitPattern { get; }
#else
    public static Regex TokenSplitPattern { get; } = new(TOKEN_SPLIT_REGEX, RegexOptions.Compiled, RegexTimeout.Duration);
#endif
    private static readonly ImmutableHashSet<string> PUNCTUATION = [".", ",", "?", "\"", "'", "(", ")", ";", ":", "/", "[", "]", "<", ">"];
    // most of these are comments for common programming languages (C style, Java, Ruby, Python)
    private static readonly ImmutableHashSet<string> SKIPPABLE_TOKENS = ["//", "/*", "*/", "/**", "#", "##", "*", "**", "\"\"\"", "/", "=begin", "=end"];
#if NET
    [GeneratedRegex("[\\u2010\\u2011\\u2012\\u2013\\u2014\\u2015\\uFE58\\uFF0D\\-]{1,2}", RegexOptions.None, RegexTimeout.Milliseconds)]
    private static partial Regex DashesRegex { get; }
    [GeneratedRegex("[\\u202F\\u2007\\u2060\\u2009]", RegexOptions.None, RegexTimeout.Milliseconds)]
    private static partial Regex SpacePattern { get; }
    [GeneratedRegex("[\\uFF0C\\uFE10\\uFE50]", RegexOptions.None, RegexTimeout.Milliseconds)]
    private static partial Regex CommaPattern { get; }
    [GeneratedRegex("per cent", RegexOptions.IgnoreCase, RegexTimeout.Milliseconds)]
    private static partial Regex PerCentPattern { get; }
    [GeneratedRegex("copyright holder", RegexOptions.IgnoreCase, RegexTimeout.Milliseconds)]
    private static partial Regex CopyrightHolderPattern { get; }
    [GeneratedRegex("copyright holders", RegexOptions.IgnoreCase, RegexTimeout.Milliseconds)]
    private static partial Regex CopyrightHoldersPattern { get; }
    [GeneratedRegex("copyright owners", RegexOptions.IgnoreCase, RegexTimeout.Milliseconds)]
    private static partial Regex CopyrightOwnersPattern { get; }
    [GeneratedRegex("copyright owner", RegexOptions.IgnoreCase, RegexTimeout.Milliseconds)]
    private static partial Regex CopyrightOwnerPattern { get; }
    [GeneratedRegex("per\\s{0,100}\\n{1,10}\\s{0,100}cent", RegexOptions.IgnoreCase, RegexTimeout.Milliseconds)]
    private static partial Regex PerCentPatternLf { get; }
    [GeneratedRegex("copyright\\s{0,100}\\n{1,10}\\s{0,100}holders", RegexOptions.IgnoreCase, RegexTimeout.Milliseconds)]
    private static partial Regex CopyrightHoldersPatternLf { get; }
    [GeneratedRegex("copyright\\s{0,100}\\n{1,10}\\s{0,100}holder", RegexOptions.IgnoreCase, RegexTimeout.Milliseconds)]
    private static partial Regex CopyrightHolderPatternLf { get; }
    [GeneratedRegex("copyright\\s{0,100}\\n{1,10}\\s{0,100}owners", RegexOptions.IgnoreCase, RegexTimeout.Milliseconds)]
    private static partial Regex CopyrightOwnersPatternLf { get; }
    [GeneratedRegex("copyright\\s{0,100}\\n{1,10}\\s{0,100}owner", RegexOptions.IgnoreCase, RegexTimeout.Milliseconds)]
    private static partial Regex CopyrightOwnerPatternLf { get; }
    [GeneratedRegex("\\(c\\)", RegexOptions.IgnoreCase, RegexTimeout.Milliseconds)]
    private static partial Regex CopyrightSymbolPattern { get; }
#else
    private static Regex DashesRegex { get; } = new("[\\u2010\\u2011\\u2012\\u2013\\u2014\\u2015\\uFE58\\uFF0D\\-]{1,2}", RegexOptions.Compiled, RegexTimeout.Duration);
    private static Regex SpacePattern { get; } = new("[\\u202F\\u2007\\u2060\\u2009]", RegexOptions.Compiled, RegexTimeout.Duration);
    private static Regex CommaPattern { get; } = new("[\\uFF0C\\uFE10\\uFE50]", RegexOptions.None, RegexTimeout.Duration);
    private static Regex PerCentPattern { get; } = new("per cent", RegexOptions.IgnoreCase | RegexOptions.Compiled, RegexTimeout.Duration);
    private static Regex CopyrightHolderPattern { get; } = new("copyright holder", RegexOptions.IgnoreCase | RegexOptions.Compiled, RegexTimeout.Duration);
    private static Regex CopyrightHoldersPattern { get; } = new("copyright holders", RegexOptions.IgnoreCase | RegexOptions.Compiled, RegexTimeout.Duration);
    private static Regex CopyrightOwnersPattern { get; } = new("copyright owners", RegexOptions.IgnoreCase | RegexOptions.Compiled, RegexTimeout.Duration);
    private static Regex CopyrightOwnerPattern { get; } = new("copyright owner", RegexOptions.IgnoreCase | RegexOptions.Compiled, RegexTimeout.Duration);
    private static Regex PerCentPatternLf { get; } = new("per\\s{0,100}\\n{1,10}\\s{0,100}cent", RegexOptions.IgnoreCase | RegexOptions.Compiled, RegexTimeout.Duration);
    private static Regex CopyrightHoldersPatternLf { get; } = new("copyright\\s{0,100}\\n{1,10}\\s{0,100}holders", RegexOptions.IgnoreCase | RegexOptions.Compiled, RegexTimeout.Duration);
    private static Regex CopyrightHolderPatternLf { get; } = new("copyright\\s{0,100}\\n{1,10}\\s{0,100}holder", RegexOptions.IgnoreCase | RegexOptions.Compiled, RegexTimeout.Duration);
    private static Regex CopyrightOwnersPatternLf { get; } = new("copyright\\s{0,100}\\n{1,10}\\s{0,100}owners", RegexOptions.IgnoreCase | RegexOptions.Compiled, RegexTimeout.Duration);
    private static Regex CopyrightOwnerPatternLf { get; } = new("copyright\\s{0,100}\\n{1,10}\\s{0,100}owner", RegexOptions.IgnoreCase | RegexOptions.Compiled, RegexTimeout.Duration);
    private static Regex CopyrightSymbolPattern { get; } = new("\\(c\\)", RegexOptions.IgnoreCase | RegexOptions.Compiled, RegexTimeout.Duration);
#endif
    public static readonly ImmutableDictionary<string, string> NORMALIZE_TOKENS = ImmutableDictionary.CreateRange(
        [
        new KeyValuePair<string,string>("&","and"),
        new KeyValuePair<string,string>("acknowledgment","acknowledgement"),
        new KeyValuePair<string,string>("analogue","analog"),
        new KeyValuePair<string,string>("analyse","analyze"),
        new KeyValuePair<string,string>("artefact","artifact"),
        new KeyValuePair<string,string>("authorisation","authorization"),
        new KeyValuePair<string,string>("authorised","authorized"),
        new KeyValuePair<string,string>("calibre","caliber"),
        new KeyValuePair<string,string>("cancelled","canceled"),
        new KeyValuePair<string,string>("capitalisations","capitalizations"),
        new KeyValuePair<string,string>("catalogue","catalog"),
        new KeyValuePair<string,string>("categorise","categorize"),
        new KeyValuePair<string,string>("centre","center"),
        new KeyValuePair<string,string>("emphasised","emphasized"),
        new KeyValuePair<string,string>("favour","favor"),
        new KeyValuePair<string,string>("favourite","favorite"),
        new KeyValuePair<string,string>("fulfil","fulfill"),
        new KeyValuePair<string,string>("fulfilment","fulfillment"),
        new KeyValuePair<string,string>("initialise","initialize"),
        new KeyValuePair<string,string>("judgment","judgement"),
        new KeyValuePair<string,string>("labelling","labeling"),
        new KeyValuePair<string,string>("labour","labor"),
        new KeyValuePair<string,string>("licence","license"),
        new KeyValuePair<string,string>("maximise","maximize"),
        new KeyValuePair<string,string>("modelled","modeled"),
        new KeyValuePair<string,string>("modelling","modeling"),
        new KeyValuePair<string,string>("offence","offense"),
        new KeyValuePair<string,string>("optimise","optimize"),
        new KeyValuePair<string,string>("organisation","organization"),
        new KeyValuePair<string,string>("organise","organize"),
        new KeyValuePair<string,string>("practise","practice"),
        new KeyValuePair<string,string>("programme","program"),
        new KeyValuePair<string,string>("realise","realize"),
        new KeyValuePair<string,string>("recognise","recognize"),
        new KeyValuePair<string,string>("signalling","signaling"),
        new KeyValuePair<string,string>("utilisation","utilization"),
        new KeyValuePair<string,string>("whilst","while"),
        new KeyValuePair<string,string>("wilful","willful"),
        new KeyValuePair<string,string>("non-commercial","noncommercial"),
        new KeyValuePair<string,string>("copyright-owner", "copyright-holder"),
        new KeyValuePair<string,string>("sublicense", "sub-license"),
        new KeyValuePair<string,string>("non-infringement", "noninfringement"),
        new KeyValuePair<string,string>("(c)", "-c-"),
        new KeyValuePair<string,string>("©", "-c-"),
        new KeyValuePair<string,string>("copyright", "-c-"),
        new KeyValuePair<string,string>("\"", "'"),
        new KeyValuePair<string,string>("merchantability", "merchantability"),
        ]
    );

    /**
     * Tokenizes the license text, normalizes quotes, lowercases and converts
     * multi-words for better equiv. comparisons
     * 
     * @param tokenToLocation location for all of the tokens
     * @param licenseText text to tokenize
     * @return tokens array of tokens from the licenseText
     */
    public static List<string> tokenizeLicenseText(string licenseText, IDictionary<int, LineColumn> tokenToLocation)
    {
        string textToTokenize = normalizeText(replaceMultWord(replaceSpaceComma(licenseText))).ToLower();
        List<string> tokens = [];
        using var reader = new StringReader(textToTokenize);
        try
        {
            int currentLine = 1;
            int currentToken = 0;
            string? line = reader.ReadLine();
            while (line != null)
            {
                line = removeLineSeparators(line);
                MatchCollection lineMatcher = TokenSplitPattern.Matches(line);
                foreach (Match match in lineMatcher)
                {
                    string token = match.Groups[1].Value.Trim();
                    if (!string.IsNullOrEmpty(token))
                    {
                        tokens.Add(token);
                        tokenToLocation[currentToken] = new LineColumn(currentLine, match.Index, token.Length);
                        currentToken++;
                    }
                    string fullMatch = match.Groups[0].Value;
                    for (int i = match.Groups[1].Value.Length; i < fullMatch.Length; i++)
                    {
                        string possiblePunctuation = fullMatch.Substring(i, 1);
                        if (PUNCTUATION.Contains(possiblePunctuation))
                        {
                            tokens.Add(possiblePunctuation);
                            tokenToLocation[currentToken] = new LineColumn(currentLine, match.Index + i, 1);
                            currentToken++;
                        }
                    }
                }
                currentLine++;
                line = reader.ReadLine();
            }
        }
        catch (IOException)
        {
            // Don't fill in the lines, take a simpler approach
            MatchCollection m = TokenSplitPattern.Matches(textToTokenize);
            foreach (GroupCollection groups in m.Cast<Match>().Select(match => match.Groups))
            {
                string word = groups[1].Value.Trim();
                string separator = groups[2].Value.Trim();
                tokens.Add(word);
                if (PUNCTUATION.Contains(separator))
                {
                    tokens.Add(separator);
                }
            }
        }
        // ignore
        return tokens;
    }

    /**
     * Just fetches the string at the index checking for range.  Returns null if index is out of range.
     * @param tokens array of tokens
     * @param tokenIndex index of token to retrieve
     * @return the token at the index or null if the token does not exist
     */
    public static string? getTokenAt(IReadOnlyList<string> tokens, int tokenIndex)
    {
        if (tokenIndex >= tokens.Count)
        {
            return null;
        }
        else
        {
            return tokens[tokenIndex];
        }
    }

    /**
     * Returns true if the token can be ignored per the rules
     * @param token token to check
     * @return true if the token can be ignored per the rules
     */
    public static bool canSkip(string? token)
    {
        if (token == null)
        {
            return false;
        }
        if (string.IsNullOrWhiteSpace(token))
        {
            return true;
        }
        return SKIPPABLE_TOKENS.Contains(token.Trim().ToLower());
    }

    /**
     * Returns true if the two tokens can be considered equivalent per the SPDX license matching rules
     * @param tokenA token to compare
     * @param tokenB token to compare
     * @return true if tokenA is equivalent to tokenB
     */
    public static bool tokensEquivalent(string? tokenA, string? tokenB)
    {
        if (tokenA == null)
        {
            return tokenB == null;
        }
        else if (tokenB == null)
        {
            return false;
        }
        else
        {
            string s1 = DashesRegex.Replace(tokenA.Trim().ToLower(), "-");
            string s2 = DashesRegex.Replace(tokenB.Trim().ToLower(), "-");
            if (s1.Equals(s2))
            {
                return true;
            }
            else
            {
                // check for equivalent tokens by normalizing the tokens
                if (!NORMALIZE_TOKENS.TryGetValue(s1, out string? ns1))
                {
                    ns1 = s1;
                }
                if (!NORMALIZE_TOKENS.TryGetValue(s2, out string? ns2))
                {
                    ns2 = s2;
                }
                return ns1.Equals(ns2);
            }
        }
    }

    /**
     * Replace different forms of space with a normalized space and different forms of commas with a normalized comma
     * @param s input string
     * @return input string replacing all UTF-8 spaces with " " and all UTF-8 commas with ","
     */
    public static string replaceSpaceComma(string s)
    {
        return CommaPattern.Replace(SpacePattern.Replace(s, " "), ",");
    }

    /**
     * replaces all multi-words with a single token using a dash to separate
     * @param s input string
     * @return input string with all multi-words with a single token using a dash to separate
     */
    public static string replaceMultWord(string s)
    {
        string tmp = CopyrightHoldersPattern.Replace(s, "copyright-holders");
        tmp = CopyrightHoldersPatternLf.Replace(tmp, "copyright-holders\n");
        tmp = CopyrightOwnersPattern.Replace(tmp, "copyright-owners");
        tmp = CopyrightOwnersPatternLf.Replace(tmp, "copyright-owners\n");
        tmp = CopyrightHolderPattern.Replace(tmp, "copyright-holder");
        tmp = CopyrightHolderPatternLf.Replace(tmp, "copyright-holder\n");
        tmp = CopyrightOwnerPattern.Replace(tmp, "copyright-owner");
        tmp = CopyrightOwnerPatternLf.Replace(tmp, "copyright-owner\n");
        tmp = PerCentPattern.Replace(tmp, "percent");
        tmp = PerCentPatternLf.Replace(tmp, "percent\n");
        return CopyrightSymbolPattern.Replace(tmp, "-c-");   // replace the parenthesis with a dash so that it results in a single token rather than 3
    }

    /**
     * Normalize quotes and no-break spaces
     * @param s String to normalize
     * @return String normalized for comparison
     */
#if NET
    [GeneratedRegex("[‘’‛‚`]", RegexOptions.None, RegexTimeout.Milliseconds)]
    private static partial Regex SingleQuotePattern { get; }
    [GeneratedRegex("[“”‟„]", RegexOptions.None, RegexTimeout.Milliseconds)]
    private static partial Regex DoubleQuotePattern { get; }
    [GeneratedRegex("[—–]", RegexOptions.None, RegexTimeout.Milliseconds)]
    private static partial Regex DashPattern { get; }
#else
    private static Regex SingleQuotePattern { get; } = new("[‘’‛‚`]", RegexOptions.Compiled, RegexTimeout.Duration);
    private static Regex DoubleQuotePattern { get; } = new("[“”‟„]", RegexOptions.Compiled, RegexTimeout.Duration);
    private static Regex DashPattern { get; } = new("[—–]", RegexOptions.Compiled, RegexTimeout.Duration);
#endif
    public static string normalizeText(string s)
    {
        // First normalize single quotes, then normalize two single quotes to a double quote, normalize double quotes 
        // then normalize non-breaking spaces to spaces
        string tmp = SingleQuotePattern.Replace(s, "'");   // Take care of single quotes first
        tmp = tmp.Replace("http://", "https://");         // Normalize the http protocol scheme
        tmp = tmp.Replace("''", "\"");            // This way, we can change double single quotes to a single double quote
        tmp = DoubleQuotePattern.Replace(tmp, "\"");        // Now we can normalize the double quotes
        tmp = tmp.Replace('\u00A0', ' ');        // replace non-breaking spaces with spaces since Java does not handle the former well
        tmp = DashPattern.Replace(tmp, "-");           // replace em dash, en dash with simple dash
        return tmp.Replace('\u2028', '\n');      // replace line separator with newline since Java does not handle the former well
    }

    /**
     * @param s Input string
     * @return s without any line separators (---, ***, ===)
     */
#if NET
    [GeneratedRegex("[-=*]{3,}\\s*$", RegexOptions.None, RegexTimeout.Milliseconds)]
    private static partial Regex RemoveLineSeparatorsRegex { get; }
#else
    private static Regex RemoveLineSeparatorsRegex { get; } = new("[-=*]{3,}\\s*$", RegexOptions.Compiled, RegexTimeout.Duration);
#endif
    public static string removeLineSeparators(string s)
    {
        return RemoveLineSeparatorsRegex.Replace(s, "");  // Remove ----, ***,  and ====
    }
}

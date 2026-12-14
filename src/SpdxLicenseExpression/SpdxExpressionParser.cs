// Licensed to the project contributors.
// The license conditions are provided in the LICENSE file located in the project root

using System.Text.RegularExpressions;

// SPDX-FileCopyrightText: Copyright (c) 2019 Source Auditor Inc.
// SPDX-License-Identifier: Apache-2.0
// Adapted from the SPDX Java Library v2.0.5 SPDX 2 parser to produce syntax nodes without model resolution.
// https://github.com/spdx/Spdx-Java-Library/blob/5300fdec2df003a86165b96daa56690a0b2afff1/src/main/java/org/spdx/utility/license/LicenseExpressionParser.java#L310
namespace SpdxLicenseExpression
{
    public static class SpdxExpressionParser
    {
        private const string Id = @"(?!(?i:LicenseRef-|AdditionRef-|DocumentRef-))[A-Za-z0-9.-]+";
        private const string Unlicensed = "UNLICENSED";

        private static readonly Regex s_tokens = new(@"[^\s()]+|[()]");
        private static readonly Regex s_license = new(@"\A" + Id + @"\+?\z", RegexOptions.CultureInvariant);
        private static readonly Regex s_exception = new(@"\A" + Id + @"\z", RegexOptions.CultureInvariant);

        private enum Operator
        {
            And,
            Or,
            OpenParenthesis
        }

        /// <summary>Reads the NuGet manifest grammar without resolving identifiers against a catalog.</summary>
        /// <returns>The syntax tree, or null if the expression is malformed.</returns>
        public static SpdxExpression? Parse(string? expression)
        {
            if (expression is null)
            {
                return null;
            }
            if (expression.Trim() == Unlicensed)
            {
                return new SpdxExpression.Term(Unlicensed, null);
            }

            var operands = new Stack<SpdxExpression>();
            var operators = new Stack<Operator>();
            bool expectsOperand = true;
            for (Match token = s_tokens.Match(expression); token.Success; token = token.NextMatch())
            {
                if (expectsOperand)
                {
                    if (token.Value == "(")
                    {
                        operators.Push(Operator.OpenParenthesis);
                        continue;
                    }

                    string license = token.Value;
                    if (IsKeyword(license.TrimEnd('+')) || !s_license.IsMatch(license))
                    {
                        return null;
                    }

                    string? exception = null;
                    Match next = token.NextMatch();
                    if (next.Value == "WITH")
                    {
                        token = next.NextMatch();
                        exception = token.Value;
                        if (IsKeyword(exception) || !s_exception.IsMatch(exception))
                        {
                            return null;
                        }
                    }

                    operands.Push(new SpdxExpression.Term(license, exception));
                    expectsOperand = false;
                }
                else if (token.Value == ")")
                {
                    while (operators.Count > 0 && operators.Peek() != Operator.OpenParenthesis)
                    {
                        Apply(operators.Pop(), operands);
                    }
                    if (operators.Count == 0)
                    {
                        return null;
                    }
                    operators.Pop();
                }
                else if (GetBinaryOperator(token.Value) is { } nextOperator)
                {
                    while (operators.Count > 0 && operators.Peek() <= nextOperator)
                    {
                        Apply(operators.Pop(), operands);
                    }
                    operators.Push(nextOperator);
                    expectsOperand = true;
                }
                else
                {
                    return null;
                }
            }

            if (expectsOperand)
            {
                return null;
            }
            while (operators.Count > 0)
            {
                Operator pending = operators.Pop();
                if (pending == Operator.OpenParenthesis)
                {
                    return null;
                }
                Apply(pending, operands);
            }
            return operands.Pop();
        }

        private static Operator? GetBinaryOperator(string token) => token switch
        {
            "AND" => Operator.And,
            "OR" => Operator.Or,
            _ => null
        };

        private static bool IsKeyword(string token) => token is "AND" or "and" or "OR" or "or" or "WITH" or "with" or Unlicensed;

        private static void Apply(Operator op, Stack<SpdxExpression> operands)
        {
            SpdxExpression right = operands.Pop();
            SpdxExpression left = operands.Pop();
            operands.Push(op == Operator.And ? new SpdxExpression.And(left, right) : new SpdxExpression.Or(left, right));
        }
    }
}

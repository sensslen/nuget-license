// Licensed to the project contributors.
// The license conditions are provided in the LICENSE file located in the project root

using System.Collections.Generic;
using org.spdx.library;
using org.spdx.utility.compare;

namespace FileLicenseMatcher.SPDX
{
    public class LicenseMatcher : IFileLicenseMatcher
    {
        static LicenseMatcher()
        {
            java.lang.System.setProperty("org.spdx.useJARLicenseInfoOnly", "true");
            // Pre-initialize the offline listed license store before concurrent Match calls.
            _ = ListedLicenses.getListedLicenses();
        }

        public string Match(string licenseText) => string.Join(" OR ", FindMatchingLicenses(licenseText));

        public IEnumerable<string> FindMatchingLicenses(string licenseText)
        {
            java.util.List matches = LicenseCompareHelper.listAllListedLicenseIdsMatched(licenseText);
            int count = matches.size();
            var result = new List<string>(count);
            for (int i = 0; i < count; i++)
            {
                if (matches.get(i) is string licenseId)
                {
                    result.Add(licenseId);
                }
            }
            return result;
        }
    }
}

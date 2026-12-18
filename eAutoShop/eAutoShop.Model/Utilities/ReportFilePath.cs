using System;
using System.Globalization;
using System.IO;

namespace eAutoShop.Model.Utilities
{
    public static class ReportFilePath
    {
        public static string Build(string root,int userId, Guid reportId, string fileName)
        {
            if (userId <= 0 || reportId == Guid.Empty)
            {
                throw new ArgumentException("Invalid report identity.");
            }

            return Path.Combine(root, userId.ToString(CultureInfo.InvariantCulture), reportId.ToString("N"), fileName);
        }
    }
}
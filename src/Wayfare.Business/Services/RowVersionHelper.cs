using System;
using System.Collections.Generic;
using System.Text;
using Wayfare.Business.Exceptions;

namespace Wayfare.Business.Services
{
    internal static class RowVersionHelper
    {
        public static byte[] Decode(string value)
        {
            try { return Convert.FromBase64String(value); }
            catch (FormatException) { throw new BusinessRuleException("RowVersion is not valid. Reload and try again."); }
        }
    }
}

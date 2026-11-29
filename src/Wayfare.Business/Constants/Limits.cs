using System;
using System.Collections.Generic;
using System.Text;

namespace Wayfare.Business.Constants
{
    public static class Limits
    {
        public const int DefaultPageSize = 10;
        public const int MaxPageSize = 50;
        public const int MaxSegmentsPerRequest = 20;

        public const int ApprovalStepDueHours = 48;
        public const string BaseCurrency = "INR";

        public const int EscalationJobIntervalMinutes = 5;
        public const int EscalationJobStartDelaySeconds = 30;
        public const string EscalationMarker = "Auto-escalated";

        public const int MaxItemsPerClaim = 50;
        public const int ExpenseDateLookbackDays = 30;
        public const decimal ReceiptRequiredAboveBase = 500m;
        public const int MaxReceiptBytes = 5 * 1024 * 1024;

        public const int DefaultReportRows = 100;
        public const int MaxReportRows = 500;
        public const int DefaultAuditPageSize = 50;
        public const int MaxAuditPageSize = 100;
    }
}

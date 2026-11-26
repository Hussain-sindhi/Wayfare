using System;
using System.Collections.Generic;
using System.Text;

namespace Wayfare.Business.Interfaces
{
    public interface IEscalationService
    {
        // Returns how many steps were escalated in this run.
        Task<int> EscalateOverdueStepsAsync(CancellationToken ct = default);
    }
}

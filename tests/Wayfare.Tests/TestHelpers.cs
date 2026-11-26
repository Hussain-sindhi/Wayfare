using System;
using System.Collections.Generic;
using System.Text;

namespace Wayfare.Tests
{
    // Fixed clock so lead-time and due-date rules are deterministic.
    internal sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}

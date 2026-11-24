using System;
using System.Collections.Generic;
using System.Text;

namespace Wayfare.Data
{
    public interface ICurrentUser
    {
        string? UserId { get; }
    }
}

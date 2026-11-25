using System;
using System.Collections.Generic;
using System.Text;

namespace Wayfare.Business.Exceptions;

public class ForbiddenException(string message) : Exception(message);


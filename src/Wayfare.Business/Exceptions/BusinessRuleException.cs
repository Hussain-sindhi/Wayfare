using System;
using System.Collections.Generic;
using System.Text;

namespace Wayfare.Business.Exceptions;

public class BusinessRuleException(string message) : Exception(message);

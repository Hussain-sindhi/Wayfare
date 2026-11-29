using System;
using System.Collections.Generic;
using System.Text;

namespace Wayfare.Business.Dtos
{
    public class BookingRecordDto
    {
        public string BookingReference { get; set; } = string.Empty;   // PNR, hotel confirmation number, or "N/A"
    }
}

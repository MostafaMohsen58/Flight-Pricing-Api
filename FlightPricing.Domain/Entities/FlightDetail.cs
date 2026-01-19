using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FlightPricing.Domain.Entities
{
    public class FlightDetail
    {
        public string FlightNumber { get; set; }
        public string OriginCode { get; set; }
        public string DestinationCode { get; set; }
        public DateTime DepartureDateTime { get; set; }
        public DateTime ArrivalDateTime { get; set; }
        public string FlightDurationFormatted { get; set; }
        public string OriginTerminal { get; set; }
        public string DestinationTerminal { get; set; }
    }
}

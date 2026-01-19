using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FlightPricing.Domain.Entities
{
    public class FlightLeg
    {
        public List<FlightDetail> FlightDetails { get; set; } = new();
        public List<string> WaitingAirports { get; set; } = new();
        public string Carrier { get; set; }
        public int NoOfStops { get; set; }
        public string TotalWaitingDuration { get; set; }
        public string DurationFormatted { get; set; }
        public int GroupNumber { get; set; }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FlightPricing.Domain.Entities
{
    public class FlightSearchResult
    {
        public string FlightRequestSessionId { get; set; }
        public string FlightSearchSessionId { get; set; }
        public List<RecommendedFlight> RecommendedFlights { get; set; } = new();
        public List<string> AllAirlines { get; set; } = new();
        public List<string> AllWaitingAirports { get; set; } = new();
        public bool IsMultiCity { get; set; }
    }
}

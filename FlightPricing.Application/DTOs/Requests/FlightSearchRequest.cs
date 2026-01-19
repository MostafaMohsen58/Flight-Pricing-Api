using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FlightPricing.Application.DTOs.Requests
{
    public class FlightSearchRequest
    {
        public string ClassType { get; set; }
        public string FlightDate { get; set; }
        public string ReturnDate { get; set; }
        public string OriginAirportCode { get; set; }
        public string DestinationAirportCode { get; set; }
        public int AdultsCount { get; set; }
        public int ChildrenCount { get; set; }
        public int InfantsCount { get; set; }
        public bool IsRoundTrip { get; set; }
        public bool IsMultiCity { get; set; }
        public bool IsOriginCity { get; set; }
        public bool IsDestinationCity { get; set; }
        public bool IncludedBaggage { get; set; }
    }
}

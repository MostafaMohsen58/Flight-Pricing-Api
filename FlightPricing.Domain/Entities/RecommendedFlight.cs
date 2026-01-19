using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FlightPricing.Domain.Entities
{
    public class RecommendedFlight
    {
        public string Id { get; set; }
        public bool IsNdc { get; set; }
        public decimal AdultPrice { get; set; }
        public decimal TotalCost { get; set; }
        public string FareBaseClass { get; set; }
        public FlightLeg OutboundFlight { get; set; }
        public FlightLeg InboundFlight { get; set; }
        public BaggagePolicy OutboundBaggagePolicy { get; set; }
        public BaggagePolicy InboundBaggagePolicy { get; set; }
        public bool IsThereAFlashSale { get; set; }
        public bool IsBreakingPolicy { get; set; }
    }
}

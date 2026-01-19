using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FlightPricing.Infrastructure.Configurations
{
    public class ExternalApiSettings
    {
        public const string SectionName = "ExternalApis";
        public string FlightSearchBaseUrl { get; set; }
        public string OfferPriceBaseUrl { get; set; }
        public int TimeoutSeconds { get; set; } = 30;
    }
}

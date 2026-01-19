using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FlightPricing.Infrastructure.Configurations
{
    public class CacheSettings
    {
        public const string SectionName = "Cache";
        public int SearchResultExpirationMinutes { get; set; } = 15;
    }
}

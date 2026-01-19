using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FlightPricing.Infrastructure.Configurations
{
    public class HmacSettings
    {
        public const string SectionName = "HmacAuthentication";
        public string AppId { get; set; }
        public string ApiKey { get; set; }  
    }
}

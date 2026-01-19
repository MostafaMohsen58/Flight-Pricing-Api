using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FlightPricing.Application.DTOs.Requests
{
    public class OfferPriceResponse
    {
        public decimal TotalCost { get; set; }
        public decimal AdultPrice { get; set; }
        public string ValidatingCarrier { get; set; }
        public bool IsInvalid { get; set; }
        public bool IsVerified { get; set; }
        public string CheckRules { get; set; }
        public decimal TotalApiCostSAR { get; set; }
        public List<OfferInfo> Offers { get; set; } = new();
    }

    public class OfferInfo
    {
        public int OfferIndex { get; set; }
        public decimal PriceDifference { get; set; }
        public List<FareFamilyDescription> FareFamilyDescription { get; set; } = new();
    }

    public class FareFamilyDescription
    {
        public string Title { get; set; }
        public List<FareFamilyItem> Items { get; set; } = new();
    }

    public class FareFamilyItem
    {
        public string Text { get; set; }
        public string Icon { get; set; }
    }
}

using FlightPricing.Application.Common;
using FlightPricing.Application.DTOs.Requests;
using FlightPricing.Domain.Common;
using FlightPricing.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace FlightPricing.Application.Mappers
{
    public static class OfferPriceMapper
    {
        private static readonly XNamespace Ns = "http://xml.amadeus.com/2010/06/Travel_OfferPriceRS_v1";

        public static ResultOfT<OfferPriceResponse> MapFromXml(
            string xmlContent,
            RecommendedFlight cachedFlight)
        {
            try
            {
                var doc = XDocument.Parse(xmlContent);

                var error = doc.Descendants(Ns + "Error").FirstOrDefault();
                if (error != null)
                {
                    var errorCode = error.Element(Ns + "Code")?.Value ?? "UNKNOWN";
                    var errorDesc = error.Element(Ns + "DescText")?.Value ?? "Unknown error";
                    return ResultOfT<OfferPriceResponse>.Failure(
                        Errors.OfferPrice.ApiError(errorCode, errorDesc));
                }


                var allOffers = new List<XElement>();
                

                var pricedOffers = doc.Descendants(Ns + "PricedOffer")
                    .Elements(Ns + "Offer");
                allOffers.AddRange(pricedOffers);


                var otherOffers = doc.Descendants(Ns + "OtherOffers")
                    .Elements(Ns + "Offer");
                allOffers.AddRange(otherOffers);

                if (!allOffers.Any())
                {
                    return ResultOfT<OfferPriceResponse>.Failure(
                        Errors.OfferPrice.NoOfferFound);
                }

                var firstOffer = allOffers.First();
                var validatingCarrier = firstOffer.Element(Ns + "OwnerCode")?.Value 
                    ?? cachedFlight?.OutboundFlight?.Carrier 
                    ?? "UNKNOWN";


                var totalPriceElement = firstOffer.Element(Ns + "TotalPrice");
                var totalApiCostSAR = ParseDecimal(totalPriceElement?.Element(Ns + "TotalAmount")?.Value);


                var offers = new List<OfferInfo>();
                for (int i = 0; i < allOffers.Count; i++)
                {
                    var offer = allOffers[i];
                    var offerInfo = MapOffer(offer, i);
                    offers.Add(offerInfo);
                }

                // Calculate price difference for each offer (relative to first offer)
                var firstOfferPrice = ParseDecimal(
                    firstOffer.Element(Ns + "TotalPrice")?.Element(Ns + "TotalAmount")?.Value);
                
                foreach (var offerInfo in offers)
                {
                    var offerPrice = ParseDecimal(
                        allOffers[offerInfo.OfferIndex]
                            .Element(Ns + "TotalPrice")?.Element(Ns + "TotalAmount")?.Value);
                    offerInfo.PriceDifference = offerPrice - firstOfferPrice;
                }

                var response = new OfferPriceResponse
                {
                    TotalCost = cachedFlight?.TotalCost ?? totalApiCostSAR,
                    AdultPrice = cachedFlight?.AdultPrice ?? totalApiCostSAR,
                    ValidatingCarrier = validatingCarrier,
                    IsInvalid = false,
                    IsVerified = true,
                    CheckRules = BuildCheckRules(allOffers),
                    TotalApiCostSAR = totalApiCostSAR,
                    Offers = offers
                };

                return ResultOfT<OfferPriceResponse>.Success(response);
            }
            catch (Exception ex)
            {
                return ResultOfT<OfferPriceResponse>.Failure(
                    Errors.OfferPrice.XmlParsingFailed(ex.Message));
            }
        }

        private static OfferInfo MapOffer(XElement offerElement, int index)
        {
            var offerInfo = new OfferInfo
            {
                OfferIndex = index,
                FareFamilyDescription = MapFareFamilyDescription(offerElement)
            };

            return offerInfo;
        }

        
        private static List<FareFamilyDescription> MapFareFamilyDescription(XElement offerElement)
        {
            var descriptions = new List<FareFamilyDescription>();

            // Extract baggage information
            var baggageAllowances = offerElement.Elements(Ns + "BaggageAllowance");
            var baggageItems = new List<FareFamilyItem>();
            
            foreach (var baggage in baggageAllowances)
            {
                var allowanceRefId = baggage.Element(Ns + "BaggageAllowanceRefID")?.Value;
                baggageItems.Add(new FareFamilyItem
                {
                    Text = $"Baggage: {allowanceRefId ?? "Standard"}",
                    Icon = "CabinBaggage"
                });
            }

            if (baggageItems.Any())
            {
                descriptions.Add(new FareFamilyDescription
                {
                    Title = "Baggage Allowance",
                    Items = baggageItems
                });
            }

            var offerItem = offerElement.Elements(Ns + "OfferItem").FirstOrDefault();
            var fareDetail = offerItem?.Element(Ns + "FareDetail");
            var fareComponent = fareDetail?.Element(Ns + "FareComponent");
            
            var refundItems = new List<FareFamilyItem>();

            refundItems.Add(new FareFamilyItem
            {
                Text = "Non-refundable",
                Icon = "NoRefund"
            });
            refundItems.Add(new FareFamilyItem
            {
                Text = "Not changeable",
                Icon = "Cancel"
            });

            if (refundItems.Any())
            {
                descriptions.Add(new FareFamilyDescription
                {
                    Title = "Refund & Date Change",
                    Items = refundItems
                });
            }

            var seatItems = new List<FareFamilyItem>
            {
                new FareFamilyItem
                {
                    Text = "Seat selection not available",
                    Icon = "Cancel"
                }
            };

            descriptions.Add(new FareFamilyDescription
            {
                Title = "Seat Selection",
                Items = seatItems
            });

            return descriptions;
        }

        private static string BuildCheckRules(List<XElement> offers)
        {
            var rules = new List<string>();
            
            foreach (var offer in offers)
            {
                var fareDetail = offer.Elements(Ns + "OfferItem")
                    .FirstOrDefault()?
                    .Element(Ns + "FareDetail");
                
                var fareFamilyName = fareDetail?.Element(Ns + "FareComponent")?
                    .Element(Ns + "FareBasis")?.Value 
                    ?? "Standard";
                
                rules.Add($"Fare Family: {fareFamilyName}");
            }

            return string.Join("\n", rules);
        }

        private static decimal ParseDecimal(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return 0;

            // XML amounts are in minor units (311000 = 3110.00 SAR)
            if (decimal.TryParse(value, out var result))
                return result / 100;

            return 0;
        }
    }
}

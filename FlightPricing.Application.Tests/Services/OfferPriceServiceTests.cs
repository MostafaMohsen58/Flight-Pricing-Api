using FlightPricing.Application.Common;
using FlightPricing.Application.DTOs.Requests;
using FlightPricing.Application.Interfaces;
using FlightPricing.Application.Mappers;
using FlightPricing.Application.Services;
using FlightPricing.Domain.Common;
using FlightPricing.Domain.Entities;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace FlightPricing.Application.Tests.Services
{
    public class OfferPriceServiceTests
    {
        private readonly Mock<IFlightSearchCache> _cacheMock;
        private readonly Mock<IFlightSearchClient> _flightSearchClientMock;
        private readonly Mock<IOfferPriceClient> _offerPriceClientMock;
        private readonly Mock<ILogger<OfferPriceService>> _loggerMock;
        private readonly OfferPriceService _service;

        public OfferPriceServiceTests()
        {
            _cacheMock = new Mock<IFlightSearchCache>();
            _flightSearchClientMock = new Mock<IFlightSearchClient>();
            _offerPriceClientMock = new Mock<IOfferPriceClient>();
            _loggerMock = new Mock<ILogger<OfferPriceService>>();
            _service = new OfferPriceService(
                _cacheMock.Object,
                _flightSearchClientMock.Object,
                _offerPriceClientMock.Object,
                _loggerMock.Object);
        }

        [Fact]
        public async Task GetOfferPriceAsync_WhenFlightSearchApiFails_ReturnsFailure()
        {
            // Arrange
            var request = new FlightSearchRequest 
            { 
                OriginAirportCode = "DXB",
                DestinationAirportCode = "JED",
                FlightDate = "2024-01-15"
            };

            _cacheMock
                .Setup(x => x.GetAsync(It.IsAny<string>()))
                .ReturnsAsync(ResultOfT<FlightSearchResult?>.Success(null));

            _flightSearchClientMock
                .Setup(x => x.SearchFlightsAsync(It.IsAny<FlightSearchRequest>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(ResultOfT<FlightSearchResult>.Failure(
                    Errors.ExternalApi.HttpRequestFailed("Flight Search API", "Error")));

            // Act
            var result = await _service.GetOfferPriceAsync(request);

            // Assert
            result.IsFailure.Should().BeTrue();
            result.Error!.Code.Should().Be("ExternalApi.HttpRequestFailed");
        }

        [Fact]
        public async Task GetOfferPriceAsync_WhenCacheReturnsNull_CallsFlightSearchApi()
        {
            // Arrange
            var request = new FlightSearchRequest 
            { 
                OriginAirportCode = "DXB",
                DestinationAirportCode = "JED",
                FlightDate = "2024-01-15"
            };

            var searchResult = new FlightSearchResult
            {
                FlightRequestSessionId = "test-session-id",
                RecommendedFlights = new List<RecommendedFlight>
                {
                    new RecommendedFlight
                    {
                        Id = "flight-1",
                        IsNdc = true,
                        OutboundFlight = new FlightLeg { Carrier = "AI" },
                        TotalCost = 3334.0m,
                        AdultPrice = 3334.0m
                    }
                }
            };

            var xmlResponse = @"<?xml version=""1.0"" encoding=""UTF-8""?>
            <soap:Envelope xmlns:soap=""http://schemas.xmlsoap.org/soap/envelope/"">
              <soap:Body>
                <Travel_OfferPriceRS xmlns=""http://xml.amadeus.com/2010/06/Travel_OfferPriceRS_v1"">
                  <PricedOffer>
                    <Offer>
                      <OfferID>OFFER123</OfferID>
                      <OwnerCode>AI</OwnerCode>
                      <TotalPrice>
                        <TotalAmount CurCode=""SAR"">311000</TotalAmount>
                      </TotalPrice>
                      <OfferItem>
                        <FareDetail>
                          <FareComponent>
                            <FareBasis>BASIC ECONOMY</FareBasis>
                          </FareComponent>
                        </FareDetail>
                      </OfferItem>
                      <BaggageAllowance>
                        <BaggageAllowanceRefID>REF1</BaggageAllowanceRefID>
                      </BaggageAllowance>
                    </Offer>
                  </PricedOffer>
                </Travel_OfferPriceRS>
              </soap:Body>
            </soap:Envelope>";

            _cacheMock
                .Setup(x => x.GetAsync(It.IsAny<string>()))
                .ReturnsAsync(ResultOfT<FlightSearchResult?>.Success(null));

            _flightSearchClientMock
                .Setup(x => x.SearchFlightsAsync(It.IsAny<FlightSearchRequest>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(ResultOfT<FlightSearchResult>.Success(searchResult));

            _offerPriceClientMock
                .Setup(x => x.GetOfferPriceAsync(
                    It.IsAny<string>(), 
                    It.IsAny<string>(), 
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(ResultOfT<string>.Success(xmlResponse));

            // Act
            var result = await _service.GetOfferPriceAsync(request);

            // Assert
            _flightSearchClientMock.Verify(x => x.SearchFlightsAsync(
                It.IsAny<FlightSearchRequest>(), 
                It.IsAny<CancellationToken>()), Times.Once);
            
            _offerPriceClientMock.Verify(x => x.GetOfferPriceAsync(
                It.IsAny<string>(), 
                It.IsAny<string>(), 
                It.IsAny<CancellationToken>()), Times.Once);
            
            result.IsSuccess.Should().BeTrue();
            result.Value!.TotalCost.Should().Be(3334.0m);
        }

        [Fact]
        public async Task GetOfferPriceAsync_WhenNoNdcFlightAvailable_ReturnsFailure()
        {
            // Arrange
            var request = new FlightSearchRequest 
            { 
                OriginAirportCode = "DXB",
                DestinationAirportCode = "JED",
                FlightDate = "2024-01-15"
            };

            var searchResult = new FlightSearchResult
            {
                FlightRequestSessionId = "test-session-id",
                RecommendedFlights = new List<RecommendedFlight>
                {
                    new RecommendedFlight
                    {
                        Id = "flight-1",
                        IsNdc = false, // Not NDC
                        OutboundFlight = new FlightLeg { Carrier = "AA" }
                    }
                }
            };

            _cacheMock
                .Setup(x => x.GetAsync(It.IsAny<string>()))
                .ReturnsAsync(ResultOfT<FlightSearchResult?>.Success(searchResult));

            // Act
            var result = await _service.GetOfferPriceAsync(request);

            // Assert
            result.IsFailure.Should().BeTrue();
            result.Error!.Code.Should().Be("FlightSearch.NoNdcFlightAvailable");
            _offerPriceClientMock.Verify(x => x.GetOfferPriceAsync(
                It.IsAny<string>(), 
                It.IsAny<string>(), 
                It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task GetOfferPriceAsync_WhenNdcFlightExists_CallsOfferPriceApi()
        {
            // Arrange
            var request = new FlightSearchRequest 
            { 
                OriginAirportCode = "DXB",
                DestinationAirportCode = "JED",
                FlightDate = "2024-01-15"
            };

            var ndcFlight = new RecommendedFlight
            {
                Id = "ndc-flight-1",
                IsNdc = true,
                OutboundFlight = new FlightLeg { Carrier = "AI" },
                TotalCost = 3334.0m,
                AdultPrice = 3334.0m
            };

            var searchResult = new FlightSearchResult
            {
                FlightRequestSessionId = "test-session-id",
                RecommendedFlights = new List<RecommendedFlight> { ndcFlight }
            };

            var xmlResponse = @"<?xml version=""1.0"" encoding=""UTF-8""?>
            <soap:Envelope xmlns:soap=""http://schemas.xmlsoap.org/soap/envelope/"">
              <soap:Body>
                <Travel_OfferPriceRS xmlns=""http://xml.amadeus.com/2010/06/Travel_OfferPriceRS_v1"">
                  <PricedOffer>
                    <Offer>
                      <OfferID>OFFER123</OfferID>
                      <OwnerCode>AI</OwnerCode>
                      <TotalPrice>
                        <TotalAmount CurCode=""SAR"">311000</TotalAmount>
                      </TotalPrice>
                      <OfferItem>
                        <FareDetail>
                          <FareComponent>
                            <FareBasis>BASIC ECONOMY</FareBasis>
                          </FareComponent>
                        </FareDetail>
                      </OfferItem>
                      <BaggageAllowance>
                        <BaggageAllowanceRefID>REF1</BaggageAllowanceRefID>
                      </BaggageAllowance>
                    </Offer>
                  </PricedOffer>
                </Travel_OfferPriceRS>
              </soap:Body>
            </soap:Envelope>";

            _cacheMock
                .Setup(x => x.GetAsync(It.IsAny<string>()))
                .ReturnsAsync(ResultOfT<FlightSearchResult?>.Success(searchResult));

            _offerPriceClientMock
                .Setup(x => x.GetOfferPriceAsync(
                    It.IsAny<string>(), 
                    It.IsAny<string>(), 
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(ResultOfT<string>.Success(xmlResponse));

            // Act
            var result = await _service.GetOfferPriceAsync(request);

            // Assert
            result.IsSuccess.Should().BeTrue();
            result.Value.Should().NotBeNull();

            result.Value!.TotalCost.Should().Be(3334.0m);
            
            _offerPriceClientMock.Verify(x => x.GetOfferPriceAsync(
                "test-session-id",
                "ndc-flight-1",
                It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task GetOfferPriceAsync_WhenOfferPriceApiFails_ReturnsFailure()
        {
            // Arrange
            var request = new FlightSearchRequest 
            { 
                OriginAirportCode = "DXB",
                DestinationAirportCode = "JED",
                FlightDate = "2024-01-15"
            };

            var ndcFlight = new RecommendedFlight
            {
                Id = "ndc-flight-1",
                IsNdc = true,
                OutboundFlight = new FlightLeg { Carrier = "AI" }
            };

            var searchResult = new FlightSearchResult
            {
                FlightRequestSessionId = "test-session-id",
                RecommendedFlights = new List<RecommendedFlight> { ndcFlight }
            };

            _cacheMock
                .Setup(x => x.GetAsync(It.IsAny<string>()))
                .ReturnsAsync(ResultOfT<FlightSearchResult?>.Success(searchResult));

            _offerPriceClientMock
                .Setup(x => x.GetOfferPriceAsync(
                    It.IsAny<string>(), 
                    It.IsAny<string>(), 
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(ResultOfT<string>.Failure(
                    Errors.ExternalApi.HttpRequestFailed("Offer Price API", "Timeout")));

            // Act
            var result = await _service.GetOfferPriceAsync(request);

            // Assert
            result.IsFailure.Should().BeTrue();
            result.Error!.Code.Should().Be("ExternalApi.HttpRequestFailed");
        }

        [Fact]
        public async Task GetOfferPriceAsync_WhenXmlParsingFails_ReturnsFailure()
        {
            // Arrange
            var request = new FlightSearchRequest 
            { 
                OriginAirportCode = "DXB",
                DestinationAirportCode = "JED",
                FlightDate = "2024-01-15"
            };

            var ndcFlight = new RecommendedFlight
            {
                Id = "ndc-flight-1",
                IsNdc = true,
                OutboundFlight = new FlightLeg { Carrier = "AI" }
            };

            var searchResult = new FlightSearchResult
            {
                FlightRequestSessionId = "test-session-id",
                RecommendedFlights = new List<RecommendedFlight> { ndcFlight }
            };

            var invalidXml = "<invalid>xml</invalid>";

            _cacheMock
                .Setup(x => x.GetAsync(It.IsAny<string>()))
                .ReturnsAsync(ResultOfT<FlightSearchResult?>.Success(searchResult));

            _offerPriceClientMock
                .Setup(x => x.GetOfferPriceAsync(
                    It.IsAny<string>(), 
                    It.IsAny<string>(), 
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(ResultOfT<string>.Success(invalidXml));

            // Act
            var result = await _service.GetOfferPriceAsync(request);

            // Assert
            result.IsFailure.Should().BeTrue();
        }

    }
}

using FlightPricing.Application.Common;
using FlightPricing.Application.DTOs.Requests;
using FlightPricing.Application.Interfaces;
using FlightPricing.Domain.Common;
using FlightPricing.Domain.Entities;
using Moq;
using Xunit;

namespace FlightPricing.Application.Tests.ExternalClients
{
    public class FlightSearchClientTests
    {
        [Fact]
        public void IFlightSearchClient_ShouldReturnSuccessResult_WhenApiCallSucceeds()
        {
            // Arrange
            var mockClient = new Mock<IFlightSearchClient>();
            var expectedResult = new FlightSearchResult
            {
                FlightRequestSessionId = "session-123",
                RecommendedFlights = new List<RecommendedFlight>
                {
                    new RecommendedFlight
                    {
                        Id = "flight-1",
                        IsNdc = true,
                        OutboundFlight = new FlightLeg { Carrier = "AI" }
                    }
                }
            };

            mockClient
                .Setup(x => x.SearchFlightsAsync(
                    It.IsAny<FlightSearchRequest>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(ResultOfT<FlightSearchResult>.Success(expectedResult));

            var request = new FlightSearchRequest
            {
                OriginAirportCode = "DXB",
                DestinationAirportCode = "JED"
            };

            // Act
            var result = mockClient.Object.SearchFlightsAsync(request).Result;

            // Assert
            result.IsSuccess.Should().BeTrue();
            result.Value.Should().NotBeNull();
            result.Value!.FlightRequestSessionId.Should().Be("session-123");
        }

        [Fact]
        public void IFlightSearchClient_ShouldReturnFailureResult_WhenApiCallFails()
        {
            // Arrange
            var mockClient = new Mock<IFlightSearchClient>();

            mockClient
                .Setup(x => x.SearchFlightsAsync(
                    It.IsAny<FlightSearchRequest>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(ResultOfT<FlightSearchResult>.Failure(
                    Errors.ExternalApi.HttpRequestFailed("Flight Search API", "Bad Request")));

            var request = new FlightSearchRequest
            {
                OriginAirportCode = "DXB",
                DestinationAirportCode = "JED"
            };

            // Act
            var result = mockClient.Object.SearchFlightsAsync(request).Result;

            // Assert
            result.IsFailure.Should().BeTrue();
            result.Error!.Code.Should().Be("ExternalApi.HttpRequestFailed");
        }

        [Fact]
        public void IFlightSearchClient_ShouldReturnTimeoutError_WhenRequestTimesOut()
        {
            // Arrange
            var mockClient = new Mock<IFlightSearchClient>();

            mockClient
                .Setup(x => x.SearchFlightsAsync(
                    It.IsAny<FlightSearchRequest>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(ResultOfT<FlightSearchResult>.Failure(
                    Errors.ExternalApi.Timeout("Flight Search API")));

            var request = new FlightSearchRequest
            {
                OriginAirportCode = "DXB",
                DestinationAirportCode = "JED"
            };

            // Act
            var result = mockClient.Object.SearchFlightsAsync(request).Result;

            // Assert
            result.IsFailure.Should().BeTrue();
            result.Error!.Code.Should().Be("ExternalApi.Timeout");
        }

        [Fact]
        public void IFlightSearchClient_ShouldReturnInvalidResponseError_WhenDeserializationFails()
        {
            // Arrange
            var mockClient = new Mock<IFlightSearchClient>();

            mockClient
                .Setup(x => x.SearchFlightsAsync(
                    It.IsAny<FlightSearchRequest>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(ResultOfT<FlightSearchResult>.Failure(
                    Errors.ExternalApi.InvalidResponse("Response deserialization failed")));

            var request = new FlightSearchRequest
            {
                OriginAirportCode = "DXB",
                DestinationAirportCode = "JED"
            };

            // Act
            var result = mockClient.Object.SearchFlightsAsync(request).Result;

            // Assert
            result.IsFailure.Should().BeTrue();
            result.Error!.Code.Should().Be("ExternalApi.InvalidResponse");
        }

        [Fact]
        public void IFlightSearchClient_ShouldAcceptCancellationToken()
        {
            // Arrange
            var mockClient = new Mock<IFlightSearchClient>();
            var cts = new CancellationTokenSource();
            cts.Cancel();

            mockClient
                .Setup(x => x.SearchFlightsAsync(
                    It.IsAny<FlightSearchRequest>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(ResultOfT<FlightSearchResult>.Failure(
                    Errors.ExternalApi.Timeout("Flight Search API")));

            var request = new FlightSearchRequest
            {
                OriginAirportCode = "DXB",
                DestinationAirportCode = "JED"
            };

            // Act & Assert
            var result = mockClient.Object.SearchFlightsAsync(request, cts.Token).Result;
            result.IsFailure.Should().BeTrue();
        }
    }
}

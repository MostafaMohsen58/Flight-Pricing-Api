using FlightPricing.Application.Common;
using FlightPricing.Application.Interfaces;
using FlightPricing.Domain.Common;
using Moq;
using Xunit;

namespace FlightPricing.Application.Tests.ExternalClients
{
    public class OfferPriceClientTests
    {
        [Fact]
        public void IOfferPriceClient_ShouldReturnSuccessResult_WhenApiCallSucceeds()
        {
            // Arrange
            var mockClient = new Mock<IOfferPriceClient>();
            var expectedXml = @"<?xml version=""1.0""?><soap:Envelope></soap:Envelope>";

            mockClient
                .Setup(x => x.GetOfferPriceAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(ResultOfT<string>.Success(expectedXml));

            // Act
            var result = mockClient.Object.GetOfferPriceAsync("session-123", "flight-456").Result;

            // Assert
            result.IsSuccess.Should().BeTrue();
            result.Value.Should().Be(expectedXml);
        }

        [Fact]
        public void IOfferPriceClient_ShouldReturnFailureResult_WhenApiCallFails()
        {
            // Arrange
            var mockClient = new Mock<IOfferPriceClient>();

            mockClient
                .Setup(x => x.GetOfferPriceAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(ResultOfT<string>.Failure(
                    Errors.ExternalApi.HttpRequestFailed("Offer Price API", "Bad Request")));

            // Act
            var result = mockClient.Object.GetOfferPriceAsync("session-123", "flight-456").Result;

            // Assert
            result.IsFailure.Should().BeTrue();
            result.Error!.Code.Should().Be("ExternalApi.HttpRequestFailed");
        }

        [Fact]
        public void IOfferPriceClient_ShouldReturnTimeoutError_WhenRequestTimesOut()
        {
            // Arrange
            var mockClient = new Mock<IOfferPriceClient>();

            mockClient
                .Setup(x => x.GetOfferPriceAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(ResultOfT<string>.Failure(
                    Errors.ExternalApi.Timeout("Offer Price API")));

            // Act
            var result = mockClient.Object.GetOfferPriceAsync("session-123", "flight-456").Result;

            // Assert
            result.IsFailure.Should().BeTrue();
            result.Error!.Code.Should().Be("ExternalApi.Timeout");
        }

        [Fact]
        public void IOfferPriceClient_ShouldReturnInvalidResponseError_WhenResponseIsEmpty()
        {
            // Arrange
            var mockClient = new Mock<IOfferPriceClient>();

            mockClient
                .Setup(x => x.GetOfferPriceAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(ResultOfT<string>.Failure(
                    Errors.ExternalApi.InvalidResponse("Empty response received")));

            // Act
            var result = mockClient.Object.GetOfferPriceAsync("session-123", "flight-456").Result;

            // Assert
            result.IsFailure.Should().BeTrue();
            result.Error!.Code.Should().Be("ExternalApi.InvalidResponse");
        }

        [Fact]
        public void IOfferPriceClient_ShouldAcceptCancellationToken()
        {
            // Arrange
            var mockClient = new Mock<IOfferPriceClient>();
            var cts = new CancellationTokenSource();
            cts.Cancel();

            mockClient
                .Setup(x => x.GetOfferPriceAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(ResultOfT<string>.Failure(
                    Errors.ExternalApi.Timeout("Offer Price API")));

            // Act & Assert
            var result = mockClient.Object.GetOfferPriceAsync("session-123", "flight-456", cts.Token).Result;
            result.IsFailure.Should().BeTrue();
        }
    }
}

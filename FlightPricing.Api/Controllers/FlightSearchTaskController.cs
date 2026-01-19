using FlightPricing.Api.Helper;
using FlightPricing.Application.DTOs.Requests;
using FlightPricing.Application.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace FlightPricing.Api.Controllers
{
    [ApiController]
    [Route("api/en/[controller]")]
    public class FlightSearchTaskController : ControllerBase
    {
        private readonly IOfferPriceService _offerPriceService;
        private readonly ILogger<FlightSearchTaskController> _logger;

        public FlightSearchTaskController(
            IOfferPriceService offerPriceService,
            ILogger<FlightSearchTaskController> logger)
        {
            _offerPriceService = offerPriceService;
            _logger = logger;
        }

        /// <summary>
        /// Gets offer price for flights matching search criteria
        /// Executes complete workflow: Flight Search -> Cache -> Find NDC -> Offer Price -> Transform
        /// </summary>
        /// <param name="request">Flight search request parameters</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>Offer price response with pricing and offers</returns>
        /// <response code="200">Successfully retrieved offer price</response>
        /// <response code="400">Invalid request</response>
        /// <response code="404">No NDC flight available</response>
        /// <response code="500">Internal server error or external API failure</response>
        [HttpPost("offer-price")]
        [ProducesResponseType(typeof(OfferPriceResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetOfferPrice(
            [FromBody] FlightSearchRequest request,
            CancellationToken cancellationToken)
        {
            _logger.LogInformation(
                "Received offer price request: {Origin} -> {Destination} on {Date}",
                request.OriginAirportCode,
                request.DestinationAirportCode,
                request.FlightDate);

            var result = await _offerPriceService.GetOfferPriceAsync(request, cancellationToken);

            if (result.IsFailure)
            {
                return MapErrorToHttpResponse(result.Error!);
            }

            _logger.LogInformation(
                "Successfully processed offer price request: {Origin} -> {Destination}",
                request.OriginAirportCode,
                request.DestinationAirportCode);

            return Ok(result.Value);
        }

        private IActionResult MapErrorToHttpResponse(Domain.Common.Error error)
        {
            var errorResponse = new ErrorResponse
            {
                Error = error.Code,
                Message = error.Message,
                Timestamp = DateTime.UtcNow
            };

            _logger.LogWarning(
                "Request failed with error: {ErrorCode} - {ErrorMessage}",
                error.Code,
                error.Message);

            return error.Code switch
            {
                "FlightSearch.InvalidSessionId" => BadRequest(errorResponse),
                "FlightSearch.InvalidFlightId" => BadRequest(errorResponse),
                "FlightSearch.InvalidRequest" => BadRequest(errorResponse),

                var code when code.StartsWith("OfferPrice.ApiError") => StatusCode(StatusCodes.Status410Gone, errorResponse),

                "FlightSearch.NotFoundInCache" => NotFound(errorResponse),
                "FlightSearch.NoNdcFlightAvailable" => NotFound(errorResponse),

                var code when code.StartsWith("ExternalApi.") =>
                    StatusCode(StatusCodes.Status502BadGateway, errorResponse),

                _ => StatusCode(StatusCodes.Status500InternalServerError, errorResponse)
            };
        }
        
    }

}

using eAutoShop.Api.SignalR;
using eAutoShop.Model.Exceptions;
using eAutoShop.Model.Model;
using eAutoShop.Model.Request;
using eAutoShop.Services.Helpers;
using eAutoShop.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace eAutoShop.Api.Controllers
{
    [Authorize(Roles = UserRoles.Customer)]
    [ApiController]
    [Route("[controller]")]
    public class PaymentController : ControllerBase
    {
        private readonly IStripeService _stripeService;
        private readonly NotificationService _notificationService;
        private readonly ILogger<PaymentController> _logger;

        public PaymentController(IStripeService stripeService,NotificationService notificationService, ILogger<PaymentController> logger)
        {
            _stripeService = stripeService;
            _notificationService = notificationService;
            _logger = logger;
        }

        [HttpPost("CreatePaymentIntent")]
        public async Task<PaymentIntentResponse> CreatePaymentIntent(PaymentCreateRequest request)
        {
            var customerId = GetCustomerId();

            return await _stripeService.CreatePaymentIntent(request.OrderId, customerId);
        }

        [HttpPost("VerifyPayment/{orderId:int}")]
        public async Task<OrderModel> VerifyPayment(int orderId)
        {
            var customerId = GetCustomerId();

            var (order, paymentJustConfirmed) = await _stripeService.VerifyPayment(orderId, customerId);

            if (paymentJustConfirmed)
            {
                try
                {
                    await _notificationService.SendUserNotification(customerId,$"Plaćanje za narudžbu #{order.Id} je uspješno izvršeno.", "orderstatuschanged");
                }
                catch (Exception exception)
                {
                    _logger.LogError(exception, "Slanje notifikacije o uspješnom plaćanju narudžbe {OrderId} korisniku {CustomerId} nije uspjelo.",order.Id,customerId);
                }
            }

            return order;
        }

        private int GetCustomerId()
        {
            var value = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (!int.TryParse(value, out var customerId) || customerId <= 0)
            {
                throw new UserException("Unauthorized.");
            }

            return customerId;
        }
    }
}
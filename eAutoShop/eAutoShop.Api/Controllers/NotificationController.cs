using System.Security.Claims;
using eAutoShop.Model.Exceptions;
using eAutoShop.Model.Model;
using eAutoShop.Services.Helpers;
using eAutoShop.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace eAutoShop.Api.Controllers
{
    [ApiController]
    [Route("[controller]")]
    [Authorize(Roles = UserRoles.Customer)]
    public class NotificationController : ControllerBase
    {
        private readonly INotificationService _notificationService;

        public NotificationController(INotificationService notificationService)
        {
            _notificationService = notificationService;
        }

        [HttpGet]
        public async Task<PageResult<NotificationModel>> Get([FromQuery] int page = 1, [FromQuery] int pageSize = 20)
        {
            return await _notificationService.GetByUser(GetRequiredUserId(),page, pageSize);
        }

        [HttpGet("UnreadCount")]
        public async Task<int> GetUnreadCount()
        {
            return await _notificationService.GetUnreadCount(GetRequiredUserId());
        }

        [HttpPut("MarkAsRead/{id}")]
        public async Task<NotificationModel> MarkAsRead(int id)
        {
            return await _notificationService.MarkAsRead(id, GetRequiredUserId());
        }

        private int GetRequiredUserId()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (!int.TryParse(userIdClaim, out var userId) || userId <= 0)
            {
                throw new UserException("Prijavljeni korisnik nije pronađen.");
            }

            return userId;
        }
    }
}

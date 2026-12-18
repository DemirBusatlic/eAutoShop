using eAutoShop.Model.Exceptions;
using eAutoShop.Model.Model;
using eAutoShop.Services.Database;
using eAutoShop.Services.Interfaces;
using MapsterMapper;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace eAutoShop.Services.Services
{
    public class UserNotificationService : INotificationService
    {
        private readonly AutoShopContext _context;
        private readonly IMapper _mapper;

        private const int MaxPageSize = 100;
        private const int DefaultPage = 1;
        private const int DefaultPageSize = 20;

        public UserNotificationService(AutoShopContext context, IMapper mapper)
        {
            _context = context;
            _mapper = mapper;
        }

        public async Task<PageResult<NotificationModel>> GetByUser(int userId, int page = DefaultPage, int pageSize = DefaultPageSize)
        {
            if (page < 1)
                page = DefaultPage;

            if (pageSize < 1)
                pageSize = DefaultPageSize;

            else if (pageSize > MaxPageSize)
                pageSize = MaxPageSize;

            var query = _context.Notifications.AsNoTracking().Where(x => x.UserId == userId);

            var count = await query.CountAsync();

            var offset = (long)(page - 1) * pageSize;

            if (offset >= count)
            {
                return new PageResult<NotificationModel>
                {
                    Count = count,
                    Result = new List<NotificationModel>()
                };
            }

            var notifications = await query
                .OrderByDescending(x => x.CreatedAt)
                .ThenByDescending(x => x.Id)
                .Skip((int)offset)
                .Take(pageSize)
                .ToListAsync();

            return new PageResult<NotificationModel>
            {
                Count = count,
                Result = _mapper.Map<List<NotificationModel>>(notifications)
            };
        }

        public async Task<int> GetUnreadCount(int userId)
        {
            return await _context.Notifications.CountAsync(x => x.UserId == userId && !x.IsRead);
        }

        public async Task<NotificationModel> MarkAsRead(int id, int userId)
        {
            var notification = await _context.Notifications.FirstOrDefaultAsync(x => x.Id == id && x.UserId == userId);

            if (notification == null)
            {
                throw new UserException("Notifikacija nije pronađena.");
            }

            if (!notification.IsRead)
            {
                notification.IsRead = true;
                await _context.SaveChangesAsync();
            }

            return _mapper.Map<NotificationModel>(notification);
        }
    }
}

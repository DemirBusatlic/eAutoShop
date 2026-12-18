using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using eAutoShop.Model.Model;

namespace eAutoShop.Services.Interfaces
{
    public interface INotificationService
    {
        Task<PageResult<NotificationModel>> GetByUser(int userId, int page = 1, int pageSize = 20);

        Task<int> GetUnreadCount(int userId);

        Task<NotificationModel> MarkAsRead(int id, int userId);
    }
}

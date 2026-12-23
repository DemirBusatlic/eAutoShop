using eAutoShop.Model.Exceptions;
using eAutoShop.Model.Model;
using eAutoShop.Model.SearchObjects;
using eAutoShop.Services.Database;
using eAutoShop.Services.Helpers;
using eAutoShop.Services.Interfaces;
using MapsterMapper;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;

namespace eAutoShop.Services.Services
{
    public class AppointmentDetailService : BaseService<AppointmentDetailModel, AppointmentDetail, AppointmentDetailSearchObject>, IAppointmentDetailService
    {
        private readonly IHttpContextAccessor _httpContextAccessor;

        public AppointmentDetailService(AutoShopContext context, IMapper mapper, IHttpContextAccessor httpContextAccessor) : base(context, mapper)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        public override IQueryable<AppointmentDetail> AddFilter(IQueryable<AppointmentDetail> query, AppointmentDetailSearchObject? search = null)
        {
            var user = _httpContextAccessor.HttpContext?.User;

            if (user?.Identity?.IsAuthenticated != true || !int.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
            {
                throw new UserException("Unauthorized.");
            }

            var role = user.FindFirstValue(ClaimTypes.Role)?.Trim().ToLowerInvariant();

            query = role switch
            {
                UserRoles.Manager => query,
                UserRoles.Customer => query.Where(x => x.Appointment.CustomerId == userId && !x.Appointment.DeletedByCustomer),
                UserRoles.Technician => query.Where(x => x.Appointment.EmployeeId == userId && !x.Appointment.DeletedByShop),
                _ => query.Where(x => false)
            };

            if (search?.AppointmentId is int appointmentId)
            {
                query = query.Where(x => x.AppointmentId == appointmentId);
            }

            return base.AddFilter(query.OrderBy(x => x.Id), search);
        }

        public override IQueryable<AppointmentDetail> AddFilterById(IQueryable<AppointmentDetail> query, int id)
        {
            return base.AddFilterById(AddFilter(query), id);
        }
    }
}

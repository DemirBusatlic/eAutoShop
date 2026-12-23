using Microsoft.AspNetCore.Http;
using System.Security.Claims;
using eAutoShop.Model.Exceptions;
using eAutoShop.Model.Model;
using eAutoShop.Model.Request;
using eAutoShop.Model.SearchObjects;
using eAutoShop.Services.Database;
using eAutoShop.Services.Helpers;
using eAutoShop.Services.Interfaces;
using eAutoShop.Services.StateMachineService.AutoShopServiceStateMachine;
using Mapster;
using MapsterMapper;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace eAutoShop.Services.Services
{
    public class AutoShopServiceService : BaseCRUDService<AutoShopServiceModel, AutoShopService, AutoShopServiceSearchObject, AutoShopServiceInsertRequest, AutoShopServiceUpdateRequest>, IAutoShopServiceService
    {
        private readonly BaseAutoShopServiceState _baseAutoShopServiceState;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public AutoShopServiceService(AutoShopContext context, IMapper mapper, BaseAutoShopServiceState baseAutoShopServiceState, IHttpContextAccessor httpContextAccessor) : base(context, mapper)
        {
            _baseAutoShopServiceState = baseAutoShopServiceState;
            _httpContextAccessor = httpContextAccessor;
        }

        public override IQueryable<AutoShopService> AddInclude(IQueryable<AutoShopService> query, AutoShopServiceSearchObject? search = null)
        {
            query = query.Include(x => x.ServiceType);

            return base.AddInclude(query, search);
        }

        public override IQueryable<AutoShopService> AddFilter(IQueryable<AutoShopService> query, AutoShopServiceSearchObject? search = null)
        {
            query = ApplyVisibilityFilter(query);

            if (search != null)
            {
                if (search.ServiceTypeId.HasValue)
                {
                    query = query.Where(x => x.ServiceTypeId == search.ServiceTypeId.Value);
                }

                if (!string.IsNullOrWhiteSpace(search.ServiceType))
                {
                    query = query.Where(x => x.ServiceType.Name.Contains(search.ServiceType));
                }

                if (!string.IsNullOrWhiteSpace(search.Name))
                {
                    query = query.Where(x => x.Name.Contains(search.Name));
                }

                if (!string.IsNullOrWhiteSpace(search.State))
                {
                    query = query.Where(x => x.State == search.State);
                }

                if (search.WithDiscount.HasValue)
                {
                    query = search.WithDiscount.Value ? query.Where(x => x.Discount > 0) : query.Where(x => x.Discount == 0);
                }
            }

            query = query.OrderBy(x => x.Name).ThenBy(x => x.Id);

            return base.AddFilter(query, search);
        }
        public override IQueryable<AutoShopService> AddFilterById(IQueryable<AutoShopService> query, int id)
        {
            return base.AddFilterById(ApplyVisibilityFilter(query), id);
        }

        private IQueryable<AutoShopService> ApplyVisibilityFilter(IQueryable<AutoShopService> query)
        {
            var user = _httpContextAccessor.HttpContext?.User
                ?? throw new UserException("Unauthorized.");

            var role = user.FindFirst(ClaimTypes.Role)?.Value?.Trim().ToLowerInvariant();

            if (role == UserRoles.Customer)
            {
                return query.Where(x => x.State == AutoShopServiceStates.Active);
            }

            if (role == UserRoles.Manager || role == UserRoles.Salesperson || role == UserRoles.Technician)
            {
                return query;
            }

            throw new UserException("Unauthorized.");
        }
        public override async Task<AutoShopServiceModel> Insert(AutoShopServiceInsertRequest request)
        {
            if (request.ServiceTypeId <= 0 || string.IsNullOrWhiteSpace(request.Name) || request.Price <= 0 || string.IsNullOrWhiteSpace(request.Duration))
            {
                throw new UserException("Please insert all required service properties.");
            }

            var state = _baseAutoShopServiceState.CreateState(AutoShopServiceStates.Initial);

            return await state.Insert(request);
        }

        public override async Task<AutoShopServiceModel> Update(int id, AutoShopServiceUpdateRequest request)
        {
            var entity = await _context.AutoShopServices.FindAsync(id);

            if (entity == null)
            {
                throw new UserException($"Auto shop service ({id}) doesn't exist.");
            }

            var state = _baseAutoShopServiceState.CreateState(entity.State);

            return await state.Update(entity, request);
        }

        public override async Task<bool> Delete(int id)
        {
            var entity = await _context.AutoShopServices.FindAsync(id);

            if (entity == null)
            {
                throw new UserException($"Auto shop service ({id}) doesn't exist.");
            }

            var state = _baseAutoShopServiceState.CreateState(entity.State);

            await state.Delete(entity);

            return true;
        }

        public async Task<AutoShopServiceModel> Activate(int id)
        {
            var entity = await _context.AutoShopServices.Include(x => x.ServiceType).FirstOrDefaultAsync(x => x.Id == id);

            if (entity == null)
            {
                throw new UserException($"Auto shop service ({id}) doesn't exist.");
            }

            var state = _baseAutoShopServiceState.CreateState(entity.State);

            return await state.Activate(entity);
        }

        public async Task<AutoShopServiceModel> Hide(int id)
        {
            var entity = await _context.AutoShopServices.FindAsync(id);

            if (entity == null)
            {
                throw new UserException($"Auto shop service ({id}) doesn't exist.");
            }

            var state = _baseAutoShopServiceState.CreateState(entity.State);

            return await state.Hide(entity);
        }

        public async Task<List<string>> AllowedActions(int id)
        {
            var entity = await _context.AutoShopServices.FindAsync(id);

            var state = _baseAutoShopServiceState.CreateState(entity?.State ?? AutoShopServiceStates.Initial);

            return await state.AllowedActions();
        }
        protected override List<AutoShopServiceModel> MapList(List<AutoShopService> entities)
        {
            var config = _mapper.Config.Fork(settings =>
            {
                settings.ForType<AutoShopService, AutoShopServiceModel>().Ignore(destination => destination.ImageData!);
            });

            var models = entities.Adapt<List<AutoShopServiceModel>>(config);

            for (var i = 0; i < entities.Count; i++)
            {
                models[i].ImageData = ThumbnailHelper.Create(entities[i].Image);
            }

            return models;
        }
    }
}
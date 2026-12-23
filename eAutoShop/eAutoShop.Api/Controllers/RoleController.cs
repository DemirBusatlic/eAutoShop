using eAutoShop.Model.Model;
using eAutoShop.Model.SearchObjects;
using eAutoShop.Services.Helpers;
using eAutoShop.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace eAutoShop.Api.Controllers
{
    [ApiController]
    [Authorize(Roles = UserRoles.Manager)]
    public class RoleController : BaseController<RoleModel, RoleSearchObject>
    {
        public RoleController(IRoleService service, ILogger<BaseController<RoleModel, RoleSearchObject>> logger): base(logger, service)
        {
        }
    }
}
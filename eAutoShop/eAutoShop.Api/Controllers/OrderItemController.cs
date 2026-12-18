using eAutoShop.Model.Model;
using eAutoShop.Model.Request;
using eAutoShop.Model.SearchObjects;
using eAutoShop.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace eAutoShop.Api.Controllers
{
    [ApiController]
    public class OrderItemController: BaseController<OrderItemModel, OrderItemSearchObject>
    {
        public OrderItemController(IOrderItemService service,ILogger<BaseController<OrderItemModel, OrderItemSearchObject>> logger) : base(logger, service)
        {
        }
    }
}

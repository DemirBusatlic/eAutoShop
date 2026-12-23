using eAutoShop.Api.SignalR;
using eAutoShop.Model.Model;
using eAutoShop.Model.Request;
using eAutoShop.Model.SearchObjects;
using eAutoShop.Services.Helpers;
using eAutoShop.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace eAutoShop.Api.Controllers
{
    [ApiController]
    public class ProductController : BaseCRUDController<ProductModel, ProductSearchObject,ProductInsertRequest, ProductUpdateRequest>
    {
        private readonly NotificationService _notificationService;

        private readonly ILogger<BaseCRUDController<ProductModel,ProductSearchObject,ProductInsertRequest, ProductUpdateRequest>> _productLogger;

        public ProductController(IProductService service, ILogger<BaseCRUDController<ProductModel, ProductSearchObject, ProductInsertRequest, ProductUpdateRequest>> logger, NotificationService notificationService): base(logger, service)
        {
            _notificationService = notificationService;
            _productLogger = logger;
        }

        [Authorize(Roles =UserRoles.Manager + "," + UserRoles.Salesperson)]
        [HttpPut("{id}/activate")]
        public async Task<ProductModel> Activate(int id)
        {
            var activatedProduct =await (_service as IProductService)!.Activate(id);

            try
            {
                var price =activatedProduct.DiscountedPrice > 0? activatedProduct.DiscountedPrice : activatedProduct.Price;

                var message = $"Product activated: " + $"{activatedProduct.Name} " + $"({activatedProduct.Category}) - " + $"{price:0.00}";

                await _notificationService.SendServiceNotification(message, "product_activated");
            }
            catch (Exception exception)
            {
                _productLogger.LogError(exception, "Proizvod {ProductId} je aktiviran, " + "ali slanje notifikacije nije uspjelo.", activatedProduct.Id);
            }

            return activatedProduct;
        }

        [Authorize(Roles =UserRoles.Manager + "," + UserRoles.Salesperson)]
        [HttpPut("{id}/hide")]
        public virtual async Task<ProductModel> Hide(int id)
        {
            return await (_service as IProductService)!.Hide(id);
        }

        [Authorize(Roles = UserRoles.Manager + "," + UserRoles.Salesperson)]
        [HttpGet("{id}/allowed-actions")]
        public virtual async Task<List<string>> AllowedActions(int id)
        {
            return await (_service as IProductService)!.AllowedActions(id);
        }

        [Authorize(Roles =UserRoles.Manager + "," + UserRoles.Salesperson)]
        [HttpPost]
        public override async Task<ProductModel> Insert(ProductInsertRequest request)
        {
            return await (_service as IProductService)!.Insert(request);
        }

        [Authorize(Roles = UserRoles.Manager + "," + UserRoles.Salesperson)]
        [HttpPut("{id}")]
        public override Task<ProductModel> Update(int id, [FromBody] ProductUpdateRequest update)
        {
            return base.Update(id, update);
        }

        [Authorize(Roles = UserRoles.Manager + "," + UserRoles.Salesperson)]
        [HttpDelete("{id}")]
        public override Task<IActionResult> Delete(int id)
        {
            return base.Delete(id);
        }

        [Authorize(Roles =UserRoles.Manager + "," + UserRoles.Salesperson + "," + UserRoles.Technician + "," + UserRoles.Customer)]
        [HttpGet("active")]
        public async Task<PageResult<ProductModel>> GetActive([FromQuery] ProductSearchObject? search = null)
        {
            search ??= new ProductSearchObject();

            search.State = ProductStates.Active;

            return await (_service as IProductService)!.Get(search);
        }
    }
}
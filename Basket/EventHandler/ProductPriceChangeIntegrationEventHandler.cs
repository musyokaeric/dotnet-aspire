using MassTransit;
using ServiceDefaults.Messaging.Events;

namespace Basket.EventHandler;

public class ProductPriceChangedIntegrationEventHandler(BasketService service)
    : IConsumer<ProductPriceChangedIntegrationEvent>
{
    public async Task Consume(ConsumeContext<ProductPriceChangedIntegrationEvent> context)
    {
        // find products on basket and update price
        await service.UpdateBasketItemProductPrice(context.Message.ProductId, context.Message.Price);
    }
}

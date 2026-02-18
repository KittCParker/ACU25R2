using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace PX.Commerce.Amazon.API.Rest
{
    public interface IOrderDataProvider
    {
        Task<Order> GetHeaderById(string orderId, CancellationToken cancellationToken);
        Task<Order> GetById(string orderId);
        IAsyncEnumerable<OrderItem> GetOrderItems(string orderId);
        IAsyncEnumerable<Order> GetAll(Filter filter, CancellationToken cancellationToken);
    }
}

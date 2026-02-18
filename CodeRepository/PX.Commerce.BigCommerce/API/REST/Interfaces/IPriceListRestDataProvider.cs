using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace PX.Commerce.BigCommerce.API.REST
{
	/// <summary>
	/// 
	/// </summary>
	public interface IPriceListRestDataProvider
	{
		/// <summary>
		/// Creates a price list in the external system
		/// </summary>
		/// <param name="priceList"></param>
		/// <returns></returns>
		Task<PriceList> Create(PriceList priceList);
		/// <summary>
		/// Deletes a price list in the external system
		/// </summary>
		/// <param name="priceListId"></param>
		/// <returns></returns>
		Task<bool> DeletePriceList(string priceListId);
		/// <summary>
		/// Get all the price lists that exist in the external system.
		/// </summary>
		/// <param name="cancellationToken"></param>
		/// <returns></returns>
		IAsyncEnumerable<PriceList> GetAll(CancellationToken cancellationToken = default);
	}

	/// <summary>
	/// 
	/// </summary>
	public interface IPriceListRecordRestDataProvider : IPriceListRestDataProvider
	{
		/// <summary>
		/// Deletes a record in a price list id
		/// </summary>
		/// <param name="priceListId">Price list id in the external system.</param>
		/// <param name="id">product / variant id</param>
		/// <param name="currency">the currency of the price.</param>
		/// <returns></returns>
		Task<bool> DeleteRecords(string priceListId, string id, string currency);
		/// <summary>
		/// Gets all the prices that belong to the price list.
		/// </summary>
		/// <param name="priceListId"></param>
		/// <param name="filter"></param>
		/// <param name="cancellationToken"></param>
		/// <returns></returns>
		IAsyncEnumerable<PriceListRecord> GetAllRecords(string priceListId, IFilter filter = null, CancellationToken cancellationToken = default);
		/// <summary>
		/// Bulk insert of a price list.
		/// </summary>
		/// <param name="priceListRecords"></param>
		/// <param name="priceListId"></param>
		/// <param name="callback"></param>
		Task Upsert(List<PriceListRecord> priceListRecords, string priceListId, Func<ItemProcessCallback<PriceListRecord>,Task> callback);
	}
}

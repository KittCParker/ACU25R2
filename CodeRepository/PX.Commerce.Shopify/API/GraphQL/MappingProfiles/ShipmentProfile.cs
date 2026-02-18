#nullable enable

using AutoMapper;
using System.Collections.Generic;
using System.Linq;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Defines the AutoMapper profile for the <see cref="FulfillmentGQL"/>
/// </summary>
public class ShipmentProfile : Profile
{
	/// <summary>
	/// Initializes a new instance of the <see cref="ShipmentProfile"/>.
	/// </summary>
	public ShipmentProfile()
	{
		AllowNullCollections = true;

		#region FulfillmentInput
		CreateMap<FulfillmentLineItemGQL, FulfillmentOrderLineItemInput>();
		CreateMap<FulfillmentTrackingInfoGQL, FulfillmentTrackingInput>();
		CreateMap<FulfillmentOriginAddressGQL, FulfillmentOriginAddressInput>();

		CreateMap<FulfillmentGQL, FulfillmentOrderLineItemsInput>()
			.ForMember(d => d.FulfillmentOrderId, o => o.MapFrom(src => src.ParentFulfillmentOrderId))
			.ForMember(d => d.FulfillmentOrderLineItems, o => o.MapFrom(src => src.FulfillmentLineItemsList))
			.ForAllMembers(opts => opts.Condition((source, destination, context) => source != null)); // avoid unnecessary initialization

		CreateMap<FulfillmentGQL, FulfillmentInput>()
			.ForMember(d => d.LineItemsByFulfillmentOrder, o =>
				o.MapFrom((src, dest, destMember, context) =>
					new List<FulfillmentOrderLineItemsInput>() { context.Mapper.Map<FulfillmentOrderLineItemsInput>(src) }))
			.ForMember(d => d.TrackingInfo, o => o.MapFrom(src => src.TrackingInfo.FirstOrDefault()))
			.ForMember(d => d.OriginAddress, o => o.MapFrom(src => src.OriginAddress))
			.ForAllMembers(opts => opts.Condition((source, destination, context) => source != null)); // avoid unnecessary initialization
		#endregion

		#region Fulfillment Order
		CreateMap<FulfillmentOrderGQL, FulfillmentOrderHoldInput>()
			.ForMember(d => d.Reason, o=> o.MapFrom(src => src.FulfillmentHoldReason));

		CreateMap<FulfillmentOrderLineItemGQL, FulfillmentOrderLineItemInput>()
			.ForMember(d => d.Quantity, o => o.MapFrom(src => src.TotalQuantity));
		#endregion
	}
}

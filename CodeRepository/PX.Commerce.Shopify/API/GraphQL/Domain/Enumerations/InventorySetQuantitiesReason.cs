#nullable enable

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// https://shopify.dev/docs/apps/build/orders-fulfillment/inventory-management-apps/manage-quantities-states#set-inventory-quantities-on-hand
/// </summary>
public static class InventorySetQuantitiesReason
{
	/// <summary>
	/// Used to correct an inventory error or as a general adjustment reason.
	/// </summary>
	public const string Correction = "correction";

	/// <summary>
	/// Used to specify an adjusted inventory count due to a discrepancy between the actual inventory quantity and previously recorded inventory quantity.
	/// </summary>
	public const string CycleCountAvailable = "cycle_count_available";

	/// <summary>
	/// Used to remove units from inventory count due to damage.
	/// </summary>
	public const string Damaged = "damaged";

	/// <summary>
	/// Used to specify that an inventory transfer or a purchase order has been created.
	/// </summary>
	public const string MovementCreated = "movement_created";

	/// <summary>
	/// Used to specify that an inventory transfer or a purchase order has been updated.
	/// </summary>
	public const string MovementUpdated = "movement_updated";

	/// <summary>
	/// Used to specify that an inventory transfer or a purchase order has been received.
	/// </summary>
	public const string MovementReceived = "movement_received";

	/// <summary>
	/// Used to specify that an inventory transfer or a purchase order has been canceled.
	/// </summary>
	public const string MovementCanceled = "movement_canceled";

	/// <summary>
	/// Used to specify an alternate reason for the inventory adjustment.
	/// </summary>
	public const string Other = "other";

	/// <summary>
	/// Used to remove units from inventory count due to a promotion or donation.
	/// </summary>
	public const string Promotion = "promotion";

	/// <summary>
	/// Used to specify that on-hand units that aren't sellable because they're currently in inspection for quality purposes.
	/// </summary>
	public const string QualityControl = "quality_control";

	/// <summary>
	/// Used to specify inventory that the merchant received.
	/// </summary>
	public const string Received = "received";

	/// <summary>
	/// Used to reserve, or temporarily set aside unavailable units.
	/// </summary>
	public const string ReservationCreated = "reservation_created";

	/// <summary>
	/// Used to remove the number of unavailable units that have been reserved.
	/// </summary>
	public const string ReservationDeleted = "reservation_deleted";

	/// <summary>
	/// Used to update the number of unavailable units that have been reserved.
	/// </summary>
	public const string ReservationUpdated = "reservation_updated";

	/// <summary>
	/// Used to add a returned unit back to available inventory so the unit can be resold.
	/// </summary>
	public const string Restock = "restock";

	/// <summary>
	/// Used to specify that on-hand units are being set aside to help guard against overselling.
	/// </summary>
	public const string SafetyStock = "safety_stock";

	/// <summary>
	/// Used when actual inventory levels are less than recorded due to theft or loss.
	/// </summary>
	public const string Shrinkage = "shrinkage";
}


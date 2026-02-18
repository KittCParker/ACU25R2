namespace PX.Objects.IN
{
	public interface ILotSerialAttributesHeader
	{
		public int? InventoryID { get; set; }
		public string LotSerialNbr { get; set; }
		public string MfgLotSerialNbr { get; set; }
	}
}

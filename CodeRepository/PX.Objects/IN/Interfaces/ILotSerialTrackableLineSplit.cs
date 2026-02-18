namespace PX.Objects.IN
{
	public interface ILotSerialTrackableLineSplit
	{
		public int? InventoryID { get; set; }
		public string LotSerialNbr { get; set; }
		public string AssignedNbr { get; set; }
		public string MfgLotSerialNbr { get; set; }
	}
}

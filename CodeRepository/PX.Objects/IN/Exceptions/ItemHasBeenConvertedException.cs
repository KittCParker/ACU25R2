using PX.Common;
using PX.Data;
using System.Runtime.Serialization;

namespace PX.Objects.IN.Exceptions
{
	public class ItemHasBeenConvertedException : PXException
	{
		public string InventoryCD { get; set; }

		public ItemHasBeenConvertedException(string inventoryCD)
			: base(Messages.ItemHasBeenConverted, inventoryCD?.Trim())
		{
		}

		public ItemHasBeenConvertedException(SerializationInfo info, StreamingContext context)
			: base(info, context)
		{
			PXReflectionSerializer.RestoreObjectProps(this, info);
		}

		public override void GetObjectData(SerializationInfo info, StreamingContext context)
		{
			ReflectionSerializer.GetObjectData(this, info);
			base.GetObjectData(info, context);
		}
	}
}

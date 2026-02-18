using PX.Data;

namespace PX.Objects.AM.Attributes
{
	/// <summary>
	/// This attributes holds which Action button is pressed on Inventory Planning screen to differentiate AMOrderCrossRef object(s)
	/// 1. Purchase button
	/// 2. Manufacture button
	/// 3. Transfer button
	/// 4. Assemble Kit button
	/// </summary>
	public class OrderCrossRefAction
	{
        public const string Purchase = "P";
        public const string Manufacture = "M";
        public const string Transfer = "T";
        public const string KitAssemble = "A";

        public class ListAttribute : PXStringListAttribute
        {
            public ListAttribute()
                : base(new string[]
			{
				Purchase, 
                Manufacture, 
                Transfer,
				KitAssemble
			},
                new string[]
			{
                Messages.Purchase,
                Messages.Manufacture,
				PX.Objects.IN.Messages.Transfer,
				PX.Objects.IN.Messages.KitAssembly
			})
            {
            }
        }
    }
}

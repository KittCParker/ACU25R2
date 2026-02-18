using PX.Data;
using System;
using System.Runtime.Serialization;

namespace PX.Objects.IN
{
	[Serializable]
	public class AlternatieIDNotUniqueException : PXSetPropertyException
	{
		public AlternatieIDNotUniqueException(string newAltID) : base(Messages.AlternatieIDNotUnique, PXErrorLevel.Error, newAltID)
		{
		}

		public AlternatieIDNotUniqueException(SerializationInfo info, StreamingContext context) : base(info, context)
		{
		}

		public AlternatieIDNotUniqueException(string alternateID, string inventoryCD, string uom) : base(Messages.AlternateIDExistsUOMIsDifferent, PXErrorLevel.Error, alternateID, inventoryCD, uom)
		{
		}
	}
}

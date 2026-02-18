using System;
using System.Collections.Generic;
using PX.Data;
using PX.Objects.Common.GraphExtensions;

namespace PX.Objects.AM.GraphExtensions
{
	public class BomMatlCurySettingsBOMMaint : BomMatlCurySettingsBase<BOMMaint> { public static bool IsActive() => true; }
	public class BomMatlCurySettingsEngineeringWorkbenchMaint : BomMatlCurySettingsBase<EngineeringWorkbenchMaint> { public static bool IsActive() => true; }
	public class BomMatlCurySettingsBOMMassChange : BomMatlCurySettingsBase<BOMMassChange> { public static bool IsActive() => true; }

	public abstract class BomMatlCurySettingsBase<TGraph> : CurySettingsExtension<TGraph, AMBomMatl, AMBomMatlCury>
		where TGraph : PXGraph
	{
		protected override List<Type> ComposeCommand()
		{
			List<Type> list = new List<Type>(15)
				{
					typeof(Select<,>),
					typeof(AMBomMatlCury),
					typeof(Where<,,>),
					typeof(AMBomMatlCury.bOMID),
					typeof(Equal<>),
					typeof(Current<>),
					typeof(AMBomMatl.bOMID),
					typeof(And<,,>),
					typeof(AMBomMatlCury.revisionID),
					typeof(Equal<>),
					typeof(Current<>),
					typeof(AMBomMatl.revisionID),
					typeof(And<,,>),
					typeof(AMBomMatlCury.operationID),
					typeof(Equal<>),
					typeof(Current<>),
					typeof(AMBomMatl.operationID),
					typeof(And<,,>),
					typeof(AMBomMatlCury.lineID),
					typeof(Equal<>),
					typeof(Current<>),
					typeof(AMBomMatl.lineID),
					typeof(And<,>),
					typeof(AMBomMatlCury.curyID),
					typeof(Equal<>),
					typeof(Optional<>),
					typeof(AccessInfo.baseCuryID)
				};

			return list;
		}
	}
}

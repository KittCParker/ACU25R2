namespace PX.Objects.PR
{
	public class OvertimeDistribution
	{
		/// <summary>
		/// An existing Earning Detail record that should be updated by reducing the overtime hours (above the overtime threshold).
		/// </summary>
		public PREarningDetail BaseEarningDetail { get; private set; }
		/// <summary>
		/// A new Earning Detail record that should be added with overtime earning type and overtime hours taken from <see cref="BaseEarningDetail"/>.
		/// </summary>
		public PREarningDetail OvertimeEarningDetail { get; private set; }

		public OvertimeDistribution(PREarningDetail baseEarningDetail, PREarningDetail overtimeEarningDetail)
		{
			BaseEarningDetail = baseEarningDetail;
			OvertimeEarningDetail = overtimeEarningDetail;
		}
	}
}

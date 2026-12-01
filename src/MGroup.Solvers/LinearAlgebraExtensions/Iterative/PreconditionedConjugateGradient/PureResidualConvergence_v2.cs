namespace MGroup.Solvers.LinearAlgebraExtensions.Iterative.PreconditionedConjugateGradient
{
	using System;
	using System.Collections.Generic;
	using System.Text;

	using MGroup.LinearAlgebra.Iterative.PreconditionedConjugateGradient;

	public class PureResidualConvergence_v2 : IPcgResidualConvergence
	{
		public double Denominator { get; private set; } = double.NaN;

		public double ResidualNorm { get; private set; } = double.NaN;

		public IPcgResidualConvergence CopyWithInitialSettings()
		{
			var clone = new PureResidualConvergence_v2();
			return clone;
		}

		public double EstimateResidualNormRatio(PcgAlgorithmBase pcg)
		{
			ResidualNorm = pcg.Residual.Norm2();
			return ResidualNorm / Denominator;
		}

		public void Initialize(PcgAlgorithmBase pcg)
		{
			Denominator = pcg.Rhs.Norm2();
			ResidualNorm = Denominator;
		}
	}
}

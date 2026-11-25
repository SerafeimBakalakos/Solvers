namespace MGroup.Solvers.Multigrid.Tests.Geometric.Solvers
{
	using System;
	using System.Collections.Generic;
	using System.Linq;
	using System.Text;
	using System.Threading.Tasks;

	using MGroup.Constitutive.Structural;
	using MGroup.LinearAlgebra.Implementations.Managed;
	using MGroup.LinearAlgebra.Iterative.PreconditionedConjugateGradient;
	using MGroup.LinearAlgebra.Iterative.PreconditionedConjugateGradient.Logging;
	using MGroup.LinearAlgebra.Matrices;
	using MGroup.LinearAlgebra.Vectors;
	using MGroup.MSolve.Discretization.Dofs;
	using MGroup.MSolve.Discretization.Entities;
	using MGroup.MSolve.Solution;
	using MGroup.MSolve.Solution.AlgebraicModel;
	using MGroup.NumericalAnalyzers;
	using MGroup.Solvers.Direct;
	using MGroup.Solvers.Iterative;
	using MGroup.Solvers.LinearAlgebraExtensions.Iterative.PreconditionedConjugateGradient.Logging;
	using MGroup.Solvers.LinearAlgebraExtensions.Iterative.Stationary;
	using MGroup.Solvers.LinearAlgebraExtensions.Iterative.Stationary.CSR;
	using MGroup.Solvers.LinearAlgebraExtensions.Reordering;
	using MGroup.Solvers.LinearSystem;
	using MGroup.Solvers.Logging;
	using MGroup.Solvers.Multigrid.CoarseSystemSolvers;
	using MGroup.Solvers.Multigrid.CycleSchedules;
	using MGroup.Solvers.Multigrid.Geometric;
	using MGroup.Solvers.Multigrid.Geometric.Grids;
	using MGroup.Solvers.Multigrid.Geometric.Prolongations;
	using MGroup.Solvers.Multigrid.Smoothing;
	using MGroup.Solvers.Multigrid.Tests.Examples;
	using MGroup.Solvers.Multigrid.Tests.LinearAlgebraExtensions.Unchanged;
	using MGroup.Solvers.Multigrid.Tests.TestOptions;
	using MGroup.Solvers.Multigrid.Tests.Utilities;

	using Xunit;

	public static class PcgSolverWithGmgPreconditionerTests
	{
		[Fact]
		private static void TestCantilever2D()
		{
			// Setup model
			int[] numElements = [64, 128];
			var grid = new UniformGrid2D(numElements[0] + 1, numElements[1] + 1);
			grid.SetMajorAxis(0);

			var example = new CantileverQuad4ElasticExample();
			example.LengthX = 1.0;
			example.LengthY = 2.0;
			example.Thickness = 1.0;
			example.YoungModulus = 9E5;
			example.PoissonRatio = 0.3;
			example.EndPointLoad = 6000;
			example.ParallelToX = true;
			Model model = example.CreateFemModel(grid);

			// Setup multigrid algorithm
			IDofType[] dofsPerNode = [StructuralDof.TranslationX, StructuralDof.TranslationY];
			var prolongation = new Prolongation2DStrategy(numDofsPerNode: 2);
			var mgBuilder = new GmgAlgorithm.Builder(prolongation, grid, numLevelsRequested: 4, maxCycles: 100);
			mgBuilder.SetSmoothers(new StationaryIterationSmoother(new SgsIterationCsr(), numSteps: 1));
			mgBuilder.CoarsestSystemSolver = new CholeskyCscCoarseSolver(mgBuilder.LinearAlgebraProvider, new AmdSymmetricOrdering());
			mgBuilder.CycleSchedule = new VCycleSchedule();
			mgBuilder.DiscardIntermediateHierarchyData = true;

			// Setup PCG
			var pcgBuilder = new PcgAlgorithm.Factory();
			pcgBuilder.ResidualTolerance = 1E-8;
			//pcgBuilder.Convergence = new PureResidualConvergence();
			//pcgBuilder.Logger = new ResidualNormLogger();
			//PcgAlgorithm pcg = pcgBuilder.Build();

			// Setup multigrid solver
			var solverBuilder = new GmgSolverBuilder(mgBuilder);
			solverBuilder.DropToleranceForSmallEntriesOfSystemMatrix = 1E-10;
			IterativeSolverWithMultigridPreconditioner solver = solverBuilder.BuildPcgMultigridSolver(model, dofsPerNode, pcgBuilder);

			// Run analysis
			IVector solution = LinearStaticAnalysisUtilities.RunAnalysis(model, solver.AlgebraicModel, solver);
			
			// Print
			//PrintUtilities.PrintResidualHistory(solver, pcg);
			//PrintUtilities.SolveWithDiagonalPcgAndPrint(example.CreateFemModel(grid));

			// Check correctness
			Model refModel = example.CreateFemModel(grid);
			LinearStaticAnalysisUtilities.AssertEqualResultsAsDirectSolver(solution, refModel, 1E-8, 1E-7);

			// Check convergence
			LinearStaticAnalysisUtilities.AssertConvergence(solver, mgBuilder.ResidualTolerance, numCyclesExpected: 8);
			double[] residualNormsExpected =
			[
				5.282705437953742e+02, 54.740991078488811, 4.870345725986247, 0.417615856188791, 0.026527456472579, 0.002267843647538, 1.514704561176667e-04, 1.067542375148410e-05, 7.422300198865206e-07
			];
			ResidualNormHistory residualHistory = ((SolverLogger)solver.Logger).GetResidualHistory(analysisStep: 0);
			AssertUtilities.AssertEqualResidualHistories(residualNormsExpected, residualHistory, tolerance: 1E-5);
		}

		[Fact]
		private static void TestCantilever3D()
		{
			int numElementsY = 16;
			Model model = Cantilever3DElasticityProblem.CreateModel(numElementsY);
			UniformGrid3D grid = Cantilever3DElasticityProblem.CreateGridFinest(numElementsY);
			IDofType[] dofsPerNode = [StructuralDof.TranslationX, StructuralDof.TranslationY, StructuralDof.TranslationZ];

			// Setup multigrid algorithm
			var prolongation = new Prolongation3DStrategy(numDofsPerNode: 3);
			var mgBuilder = new GmgAlgorithm.Builder(prolongation, grid, numLevelsRequested: 3, maxCycles: 100);
			mgBuilder.SetSmoothers(new StationaryIterationSmoother(new SgsIterationCsr(), numSteps: 1));
			mgBuilder.CoarsestSystemSolver = new CholeskyCscCoarseSolver(mgBuilder.LinearAlgebraProvider, new AmdSymmetricOrdering());
			mgBuilder.CycleSchedule = new VCycleSchedule();
			mgBuilder.DiscardIntermediateHierarchyData = true;
			mgBuilder.ResidualTolerance = 1E-8;

			// Setup PCG
			var pcgBuilder = new PcgAlgorithm.Factory();
			pcgBuilder.ResidualTolerance = 1E-8;

			// Setup multigrid solver
			var solverBuilder = new GmgSolverBuilder(mgBuilder);
			solverBuilder.DropToleranceForSmallEntriesOfSystemMatrix = 1E-10;
			IterativeSolverWithMultigridPreconditioner solver = solverBuilder.BuildPcgMultigridSolver(model, dofsPerNode, pcgBuilder);

			// Run analysis
			IVector solution = LinearStaticAnalysisUtilities.RunAnalysis(model, solver.AlgebraicModel, solver);

			// Checks
			Model refModel = Cantilever2DElasticityProblem.CreateModel(numElementsY);
			LinearStaticAnalysisUtilities.AssertEqualResultsAsDirectSolver(solution, refModel, 1E-8, 1E-7);
			LinearStaticAnalysisUtilities.AssertConvergence(solver, mgBuilder.ResidualTolerance, numCyclesExpected: 1);
		}

		[Theory]
		[InlineData(4, Cycles.V, Smoothers.GS, 1.0, 2, 11)]
		[InlineData(4, Cycles.V, Smoothers.SGS, 1.0, 2, 8)]
		private static void Test_Cantilever2D_32x160(int numLevels, Cycles cycle, Smoothers smoother, double relaxFactor, int smoothingSteps, int numCyclesExpected)
		{
			int[] numElements = [32, 160];
			(Model model, UniformGrid2D grid) = GmgStandaloneSolverTests.CreateModelForCantilever2D_CaseB(numElements);
			IDofType[] dofsPerNode = [StructuralDof.TranslationX, StructuralDof.TranslationY];

			// Setup multigrid algorithm
			var prolongation = new Prolongation2DStrategy(numDofsPerNode: 2);
			var mgBuilder = new GmgAlgorithm.Builder(prolongation, grid, numLevels, maxCycles: 100);
			mgBuilder.LinearAlgebraProvider = new ManagedSequentialImplementationProvider();
			mgBuilder.CycleSchedule = cycle.Translate();
			IStationaryIteration stationaryIteration = smoother.Translate(relaxFactor);
			mgBuilder.SetSmoothers(new StationaryIterationSmoother(stationaryIteration, smoothingSteps));
			mgBuilder.CoarsestSystemSolver = new CholeskyCscCoarseSolver(mgBuilder.LinearAlgebraProvider, new AmdSymmetricOrdering());

			// Setup PCG
			var pcgBuilder = new PcgAlgorithm.Factory();
			pcgBuilder.ResidualTolerance = 1E-10;

			// Setup multigrid solver
			var solverBuilder = new GmgSolverBuilder(mgBuilder);
			solverBuilder.DropToleranceForSmallEntriesOfSystemMatrix = 1E-10;
			IterativeSolverWithMultigridPreconditioner solver = solverBuilder.BuildPcgMultigridSolver(model, dofsPerNode, pcgBuilder);

			// Run analysis
			IVector solution = LinearStaticAnalysisUtilities.RunAnalysis(model, solver.AlgebraicModel, solver);

			// Checks
			(Model refModel, _) = GmgStandaloneSolverTests.CreateModelForCantilever2D_CaseB(numElements);
			LinearStaticAnalysisUtilities.AssertEqualResultsAsDirectSolver(solution, refModel, 1E-10, 1E-7);
			LinearStaticAnalysisUtilities.AssertConvergence(solver, mgBuilder.ResidualTolerance, numCyclesExpected);
		}
	}
}

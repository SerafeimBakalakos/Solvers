namespace MGroup.Solvers.Multigrid.Tests.Geometric.Solvers
{
	using System;
	using System.Collections.Generic;
	using System.Linq;
	using System.Text;
	using System.Threading.Tasks;

	using MGroup.Constitutive.Structural;
	using MGroup.LinearAlgebra.Implementations.Managed;
	using MGroup.LinearAlgebra.Matrices;
	using MGroup.LinearAlgebra.Vectors;
	using MGroup.MSolve.Discretization.Dofs;
	using MGroup.MSolve.Discretization.Entities;
	using MGroup.MSolve.Solution;
	using MGroup.MSolve.Solution.AlgebraicModel;
	using MGroup.NumericalAnalyzers;
	using MGroup.Solvers.Direct;
	using MGroup.Solvers.Iterative;
	using MGroup.Solvers.LinearAlgebraExtensions.Iterative.Stationary;
	using MGroup.Solvers.LinearAlgebraExtensions.Iterative.Stationary.CSR;
	using MGroup.Solvers.LinearAlgebraExtensions.Reordering;
	using MGroup.Solvers.LinearSystem;
	using MGroup.Solvers.Logging;
	using MGroup.Solvers.Multigrid.CoarseSystemSolvers;
	using MGroup.Solvers.Multigrid.CycleSchedules;
	using MGroup.Solvers.Multigrid.Geometric;
	using MGroup.Solvers.Multigrid.Geometric.Grids;
	using MGroup.Solvers.Multigrid.Geometric.OperatorHierarchy;
	using MGroup.Solvers.Multigrid.Geometric.Prolongations;
	using MGroup.Solvers.Multigrid.Restriction;
	using MGroup.Solvers.Multigrid.Smoothing;
	using MGroup.Solvers.Multigrid.Tests.Examples;
	using MGroup.Solvers.Multigrid.Tests.LinearAlgebraExtensions.Unchanged;
	using MGroup.Solvers.Multigrid.Tests.TestOptions;
	using MGroup.Solvers.Multigrid.Tests.Utilities;

	using Xunit;

	public static class GmgStandaloneSolverTests
	{
		[Fact]
		private static void TestCantilever2D()
		{
			int numElementsY = 64;
			Model model = Cantilever2DElasticityProblem.CreateModel(numElementsY);
			UniformGrid2D grid = Cantilever2DElasticityProblem.CreateGridFinest(numElementsY);
			IDofType[] dofsPerNode = [StructuralDof.TranslationX, StructuralDof.TranslationY];

			// Setup multigrid algorithm
			var prolongation = new Prolongation2DStrategy(numDofsPerNode: 2);
			var mgBuilder = new GmgAlgorithm.Builder(prolongation, grid, numLevelsRequested: 4, maxCycles: 100);
			mgBuilder.SetSmoothers(new StationaryIterationSmoother(new SgsIterationCsr(), numSteps: 1));
			mgBuilder.CoarsestSystemSolver = new CholeskyCscCoarseSolver(mgBuilder.LinearAlgebraProvider, new AmdSymmetricOrdering());
			mgBuilder.CycleSchedule = new VCycleSchedule();
			mgBuilder.DiscardIntermediateHierarchyData = true;
			mgBuilder.ResidualTolerance = 1E-7;

			// Setup multigrid solver
			var solverBuilder = new GmgSolverBuilder(mgBuilder);
			solverBuilder.DropToleranceForSmallEntriesOfSystemMatrix = 1E-10;
			StandaloneMultigridSolver solver = solverBuilder.BuildStandaloneSolver(model, dofsPerNode);

			// Run analysis
			IVector solution = LinearStaticAnalysisUtilities.RunAnalysis(model, solver.AlgebraicModel, solver);
			PrintUtilities.PrintResidualHistory(solver);

			// Print task durations
			((SolverLogger)(solver.Logger)).WriteAggregatesToConsole();

			// Checks
			Model refModel = Cantilever2DElasticityProblem.CreateModel(numElementsY);
			LinearStaticAnalysisUtilities.AssertEqualResultsAsDirectSolver(solution, refModel, 1E-8, 1E-7);
			LinearStaticAnalysisUtilities.AssertConvergence(solver, mgBuilder.ResidualTolerance, numCyclesExpected: 1);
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
			mgBuilder.ResidualTolerance = 1E-7;

			// Setup multigrid solver
			var solverBuilder = new GmgSolverBuilder(mgBuilder);
			solverBuilder.DropToleranceForSmallEntriesOfSystemMatrix = 1E-10;
			StandaloneMultigridSolver solver = solverBuilder.BuildStandaloneSolver(model, dofsPerNode);

			// Run analysis
			IVector solution = LinearStaticAnalysisUtilities.RunAnalysis(model, solver.AlgebraicModel, solver);
			//PrintUtilities.PrintResidualHistory(solver);

			// Checks
			Model refModel = Cantilever2DElasticityProblem.CreateModel(numElementsY);
			LinearStaticAnalysisUtilities.AssertEqualResultsAsDirectSolver(solution, refModel, 1E-8, 1E-7);
			LinearStaticAnalysisUtilities.AssertConvergence(solver, mgBuilder.ResidualTolerance, numCyclesExpected: 1);
		}

		[Theory]
		[InlineData(4, Cycles.V, Smoothers.GS, 1.0, 2, 13)]
		[InlineData(4, Cycles.V, Smoothers.GS, 1.0, 3, 11)]
		[InlineData(4, Cycles.V, Smoothers.SGS, 1.0, 1, 15)]
		[InlineData(4, Cycles.V, Smoothers.SGS, 1.0, 2, 11)]
		[InlineData(4, Cycles.V, Smoothers.SOR, 1.1, 2, 12)]
		[InlineData(4, Cycles.V, Smoothers.SSOR, 1.1, 2, 11)]
		[InlineData(4, Cycles.W, Smoothers.GS, 1.0, 2, 10)]
		[InlineData(4, Cycles.F, Smoothers.GS, 1.0, 2, 10)]
		[InlineData(3, Cycles.V, Smoothers.GS, 1.0, 2, 12)]
		[InlineData(2, Cycles.V, Smoothers.GS, 1.0, 2, 10)]
		private static void Test_Cantilever2D_CaseB(int numLevels, Cycles cycle, Smoothers smoother, double relaxFactor, int smoothingSteps, int numCyclesExpected)
		{
			int[] numElements = [32, 160];
			(Model model, UniformGrid2D grid) = CreateModelForCantilever2D_CaseB(numElements);
			IDofType[] dofsPerNode = [StructuralDof.TranslationX, StructuralDof.TranslationY];

			// Setup multigrid algorithm
			var prolongation = new Prolongation2DStrategy(numDofsPerNode: 2);
			var mgBuilder = new GmgAlgorithm.Builder(prolongation, grid, numLevels, maxCycles: 100);
			mgBuilder.LinearAlgebraProvider = new ManagedSequentialImplementationProvider();
			mgBuilder.CycleSchedule = cycle.Translate();
			IStationaryIteration stationaryIteration = smoother.Translate(relaxFactor);
			mgBuilder.SetSmoothers(new StationaryIterationSmoother(stationaryIteration, smoothingSteps));
			mgBuilder.CoarsestSystemSolver = new CholeskyCscCoarseSolver(mgBuilder.LinearAlgebraProvider, new AmdSymmetricOrdering());
			mgBuilder.ResidualTolerance = 1E-10;

			// Setup multigrid solver
			var solverBuilder = new GmgSolverBuilder(mgBuilder);
			solverBuilder.DropToleranceForSmallEntriesOfSystemMatrix = 1E-10;
			StandaloneMultigridSolver solver = solverBuilder.BuildStandaloneSolver(model, dofsPerNode);

			// Run analysis
			IVector solution = LinearStaticAnalysisUtilities.RunAnalysis(model, solver.AlgebraicModel, solver);

			// Checks
			(Model refModel, _) = CreateModelForCantilever2D_CaseB(numElements);
			LinearStaticAnalysisUtilities.AssertEqualResultsAsDirectSolver(solution, refModel, 1E-10, 1E-5);
			LinearStaticAnalysisUtilities.AssertConvergence(solver, mgBuilder.ResidualTolerance, numCyclesExpected);
		}

		internal static (Model, UniformGrid2D) CreateModelForCantilever2D_CaseB(int[] numElements)
		{
			var grid = new UniformGrid2D(numElements[0] + 1, numElements[1] + 1);
			grid.SetMajorAxis(0);

			var example = new CantileverQuad4ElasticExample();
			example.LengthX = 0.4;
			example.LengthY = 2;
			example.Thickness = 0.1;
			example.YoungModulus = 200E6;
			example.PoissonRatio = 0.3;
			example.EndPointLoad = 1000;
			example.ParallelToX = false;
			Model model = example.CreateFemModel(grid);

			return (model, grid);
		}
	}
}

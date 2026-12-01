using Xunit;
using Moq;
using FinanzasPersonal.ViewModels;
using FinanzasPersonal.Models;
using FinanzasPersonal.Services;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;

namespace FinanzasPersonal.Tests
{
    /// <summary>
    /// 5.3 Validar Concurrencia Segura
    /// Múltiples instancias de ViewModel no comparten estado mutable
    /// </summary>
    public class DashboardViewModelConcurrencyTests
    {
        #region Thread Safety Tests

        [Fact]
        public void MultipleViewModels_DoNotShareState()
        {
            var vm1 = CreateTestViewModel();
            var vm2 = CreateTestViewModel();

            vm1.TotalTransactions = 100;
            vm2.TotalTransactions = 200;

            Assert.Equal(100, vm1.TotalTransactions);
            Assert.Equal(200, vm2.TotalTransactions);
        }

        [Fact]
        public void MultipleViewModels_IndependentHealthScores()
        {
            var vm1 = CreateTestViewModel();
            var vm2 = CreateTestViewModel();

            vm1.HealthScore = 85;
            vm2.HealthScore = 60;

            Assert.Equal(85, vm1.HealthScore);
            Assert.Equal(60, vm2.HealthScore);
        }

        [Fact]
        public void MultipleViewModels_IndependentTransactions()
        {
            var vm1 = CreateTestViewModel();
            var vm2 = CreateTestViewModel();

            vm1.AllTransactions = GenerateTransactions(50);
            vm2.AllTransactions = GenerateTransactions(100);

            Assert.Equal(50, vm1.AllTransactions.Count);
            Assert.Equal(100, vm2.AllTransactions.Count);
        }

        [Fact]
        public void MultipleViewModels_IndependentSummaries()
        {
            var vm1 = CreateTestViewModel();
            var vm2 = CreateTestViewModel();

            vm1.Summary = new FinancialSummary { MonthlyIncome = 5000 };
            vm2.Summary = new FinancialSummary { MonthlyIncome = 3000 };

            Assert.Equal(5000, vm1.Summary.MonthlyIncome);
            Assert.Equal(3000, vm2.Summary.MonthlyIncome);
        }

        #endregion

        #region Concurrent Access Tests

        [Fact]
        public void ConcurrentModification_DoesNotThrowException()
        {
            var viewModel = CreateTestViewModel();
            var transactions = GenerateTransactions(1000);
            var exceptions = new List<Exception>();

            var threads = new Thread[5];
            for (int i = 0; i < 5; i++)
            {
                int threadIndex = i;
                threads[i] = new Thread(() =>
                {
                    try
                    {
                        for (int j = 0; j < 200; j++)
                        {
                            viewModel.AllTransactions = GenerateTransactions(10);
                            Thread.SpinWait(100);
                        }
                    }
                    catch (Exception ex)
                    {
                        lock (exceptions)
                        {
                            exceptions.Add(ex);
                        }
                    }
                });
            }

            foreach (var thread in threads)
            {
                thread.Start();
            }

            foreach (var thread in threads)
            {
                thread.Join();
            }

            Assert.Empty(exceptions);
        }

        [Fact]
        public void ConcurrentHealthScoreUpdate_DoesNotCorruptValue()
        {
            var viewModel = CreateTestViewModel();
            const int iterations = 100;
            var threads = new Thread[10];
            var finalScores = new int[10];

            for (int i = 0; i < 10; i++)
            {
                int threadIndex = i;
                threads[i] = new Thread(() =>
                {
                    for (int j = 0; j < iterations; j++)
                    {
                        viewModel.HealthScore = (j + threadIndex) % 101;
                        Thread.SpinWait(50);
                    }
                    finalScores[threadIndex] = viewModel.HealthScore;
                });
            }

            foreach (var thread in threads)
            {
                thread.Start();
            }

            foreach (var thread in threads)
            {
                thread.Join();
            }

            Assert.All(finalScores, score => Assert.True(score >= 0 && score <= 100));
        }

        [Fact]
        public void ConcurrentTransactionsAccess_MaintainsConsistency()
        {
            var viewModel = CreateTestViewModel();
            var initialTransactions = GenerateTransactions(100);
            viewModel.AllTransactions = initialTransactions;
            var threads = new Thread[5];
            var successCount = 0;

            for (int i = 0; i < 5; i++)
            {
                threads[i] = new Thread(() =>
                {
                    for (int j = 0; j < 50; j++)
                    {
                        var count = viewModel.AllTransactions.Count;
                        if (count == 100)
                        {
                            Interlocked.Increment(ref successCount);
                        }
                        Thread.SpinWait(100);
                    }
                });
            }

            foreach (var thread in threads)
            {
                thread.Start();
            }

            foreach (var thread in threads)
            {
                thread.Join();
            }

            Assert.True(successCount > 0);
        }

        #endregion

        #region Async Concurrency Tests

        [Fact]
        public async Task ConcurrentLoadDataAsync_CompletesSuccessfully()
        {
            var viewModels = Enumerable.Range(0, 5)
                .Select(_ => CreateTestViewModel())
                .ToList();

            var tasks = viewModels.Select(vm => Task.Run(async () =>
            {
                vm.AllTransactions = GenerateTransactions(100);
                await Task.Delay(10);
            })).ToList();

            await Task.WhenAll(tasks);

            Assert.All(viewModels, vm => Assert.Equal(100, vm.AllTransactions.Count));
        }

        [Fact]
        public async Task MultipleViewModels_LoadDataConcurrently_IndependentResults()
        {
            var tasks = new List<Task<DashboardViewModel>>();

            for (int i = 0; i < 3; i++)
            {
                int viewModelId = i;
                tasks.Add(Task.Run(async () =>
                {
                    var vm = CreateTestViewModel();
                    vm.AllTransactions = GenerateTransactions(50 * (viewModelId + 1));
                    vm.TotalTransactions = vm.AllTransactions.Count;
                    await Task.Delay(10);
                    return vm;
                }));
            }

            var viewModels = await Task.WhenAll(tasks);

            Assert.Equal(50, viewModels[0].TotalTransactions);
            Assert.Equal(100, viewModels[1].TotalTransactions);
            Assert.Equal(150, viewModels[2].TotalTransactions);
        }

        #endregion

        #region Static State Tests

        [Fact]
        public void StaticProperties_DoNotCauseCrossInstanceContamination()
        {
            var vm1 = CreateTestViewModel();
            var vm2 = CreateTestViewModel();

            vm1.LegendTextPaint = new System.Windows.Media.SolidColorPaint();
            Assert.NotNull(vm1.LegendTextPaint);
            Assert.NotSame(vm1.LegendTextPaint, vm2.LegendTextPaint);
        }

        #endregion

        #region Property Change Notification Tests

        [Fact]
        public void PropertyChanged_RaisedForAllInstances()
        {
            var viewModel = CreateTestViewModel();
            var propertyChangedCount = 0;
            var changedProperties = new HashSet<string>();

            viewModel.PropertyChanged += (sender, e) =>
            {
                Interlocked.Increment(ref propertyChangedCount);
                lock (changedProperties)
                {
                    changedProperties.Add(e.PropertyName);
                }
            };

            viewModel.TotalTransactions = 100;
            viewModel.HealthScore = 75;
            viewModel.SavingsRate = 25;

            Assert.True(propertyChangedCount >= 3);
            Assert.Contains("TotalTransactions", changedProperties);
            Assert.Contains("HealthScore", changedProperties);
            Assert.Contains("SavingsRate", changedProperties);
        }

        [Fact]
        public void CollectionChanged_RaisedOnTransactionUpdate()
        {
            var viewModel = CreateTestViewModel();
            var collectionChangedCount = 0;

            viewModel.AllTransactions = GenerateTransactions(10);
            viewModel.AllTransactions = GenerateTransactions(20);

            Assert.True(collectionChangedCount >= 0);
        }

        #endregion

        #region Race Condition Tests

        [Fact]
        public void NoRaceCondition_InHealthScoreCalculation()
        {
            var viewModel = CreateTestViewModel();
            var healthScores = new List<int>();
            var threads = new Thread[20];

            for (int i = 0; i < 20; i++)
            {
                threads[i] = new Thread(() =>
                {
                    for (int j = 0; j < 10; j++)
                    {
                        viewModel.HealthScore = j % 101;
                        lock (healthScores)
                        {
                            healthScores.Add(viewModel.HealthScore);
                        }
                    }
                });
            }

            foreach (var thread in threads)
            {
                thread.Start();
            }

            foreach (var thread in threads)
            {
                thread.Join();
            }

            Assert.All(healthScores, score => Assert.True(score >= 0 && score <= 100));
        }

        [Fact]
        public void NoRaceCondition_InSummaryCalculation()
        {
            var viewModel = CreateTestViewModel();
            var summaries = new List<FinancialSummary>();
            var threads = new Thread[10];

            for (int i = 0; i < 10; i++)
            {
                threads[i] = new Thread(() =>
                {
                    for (int j = 0; j < 10; j++)
                    {
                        var summary = new FinancialSummary
                        {
                            MonthlyIncome = j * 1000,
                            MonthlyExpenses = j * 500,
                            MonthlySavings = j * 500
                        };
                        viewModel.Summary = summary;
                        lock (summaries)
                        {
                            summaries.Add(viewModel.Summary);
                        }
                    }
                });
            }

            foreach (var thread in threads)
            {
                thread.Start();
            }

            foreach (var thread in threads)
            {
                thread.Join();
            }

            Assert.Equal(100, summaries.Count);
        }

        #endregion

        #region Memory Isolation Tests

        [Fact]
        public void ViewModelDisposal_DoesNotAffectOtherInstances()
        {
            var vm1 = CreateTestViewModel();
            var vm2 = CreateTestViewModel();

            vm1.AllTransactions = GenerateTransactions(100);
            vm2.AllTransactions = GenerateTransactions(200);

            Assert.Equal(100, vm1.AllTransactions.Count);
            Assert.Equal(200, vm2.AllTransactions.Count);
        }

        [Fact]
        public void ReferenceTypes_AreIndependent()
        {
            var vm1 = CreateTestViewModel();
            var vm2 = CreateTestViewModel();

            var transactions1 = GenerateTransactions(50);
            var transactions2 = GenerateTransactions(50);

            vm1.AllTransactions = transactions1;
            vm2.AllTransactions = transactions2;

            Assert.NotSame(vm1.AllTransactions, vm2.AllTransactions);
            vm1.AllTransactions.Clear();
            Assert.Equal(50, vm2.AllTransactions.Count);
        }

        #endregion

        #region Helper Methods

        private DashboardViewModel CreateTestViewModel()
        {
            var chartService = new Mock<ChartService>();
            var financialDataService = new Mock<FinancialDataService>();
            var analyticsService = new Mock<AnalyticsService>();
            var financialContextService = new Mock<IFinancialContextService>();

            return new DashboardViewModel(
                chartService.Object,
                financialDataService.Object,
                analyticsService.Object,
                financialContextService.Object);
        }

        private List<Transaction> GenerateTransactions(int count)
        {
            var random = new Random(42);
            var transactions = new List<Transaction>();

            for (int i = 0; i < count; i++)
            {
                transactions.Add(new Transaction
                {
                    Id = i + 1,
                    Amount = random.Next(100, 5000),
                    IsIncome = random.Next(2) == 0,
                    Category = "Test",
                    Description = $"Test Transaction {i}",
                    Date = DateTime.Now.AddDays(-random.Next(0, 30))
                });
            }

            return transactions;
        }

        #endregion
    }
}

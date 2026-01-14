using System.Collections.Generic;
using CommunityToolkit.Mvvm.ComponentModel;
using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using SkiaSharp;

namespace GemKBHarvester.Core.ViewModels
{
    public partial class DashboardViewModel : ObservableObject
    {
        [ObservableProperty]
        private ISeries[] _series;

        [ObservableProperty]
        private Axis[] _xAxes;

        [ObservableProperty]
        private Axis[] _yAxes;

        public DashboardViewModel()
        {
            _series = new ISeries[]
            {
                new LineSeries<double>
                {
                    Values = new double[] { 2100, 1800, 2500, 1900, 2800, 2200 },
                    Name = "Income",
                    Stroke = new SolidColorPaint(SKColors.SpringGreen) { StrokeThickness = 4 },
                    Fill = new SolidColorPaint(SKColors.SpringGreen.WithAlpha(30))
                },
                new LineSeries<double>
                {
                    Values = new double[] { 1500, 1400, 1700, 1800, 1600, 1900 },
                    Name = "Spending",
                    Stroke = new SolidColorPaint(SKColors.Crimson) { StrokeThickness = 4 },
                    Fill = new SolidColorPaint(SKColors.Crimson.WithAlpha(30))
                }
            };

            _xAxes = new Axis[]
            {
                new Axis
                {
                    Labels = new string[] { "Jul", "Aug", "Sep", "Oct", "Nov", "Dec" },
                    LabelsPaint = new SolidColorPaint(SKColors.SlateGray)
                }
            };

            _yAxes = new Axis[]
            {
                new Axis
                {
                    LabelsPaint = new SolidColorPaint(SKColors.SlateGray),
                    Labeler = value => value.ToString("C0")
                }
            };
        }
    }
}

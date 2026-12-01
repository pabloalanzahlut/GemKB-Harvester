using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Shapes;

namespace FinanzasPersonal.Views.Components
{
    public class Sparkline : FrameworkElement
    {
        public static readonly DependencyProperty ValuesProperty = DependencyProperty.Register(
            nameof(Values), typeof(IEnumerable<double>), typeof(Sparkline),
            new PropertyMetadata(null, OnValuesChanged));

        public static readonly DependencyProperty StrokeProperty = DependencyProperty.Register(
            nameof(Stroke), typeof(Brush), typeof(Sparkline),
            new PropertyMetadata(Brushes.White));

        public static readonly DependencyProperty StrokeThicknessProperty = DependencyProperty.Register(
            nameof(StrokeThickness), typeof(double), typeof(Sparkline),
            new PropertyMetadata(2.0));

        public static readonly DependencyProperty FillProperty = DependencyProperty.Register(
            nameof(Fill), typeof(Brush), typeof(Sparkline),
            new PropertyMetadata(null));

        public static readonly DependencyProperty IsPositiveProperty = DependencyProperty.Register(
            nameof(IsPositive), typeof(bool), typeof(Sparkline),
            new PropertyMetadata(true, OnValuesChanged));

        public IEnumerable<double> Values
        {
            get => (IEnumerable<double>)GetValue(ValuesProperty);
            set => SetValue(ValuesProperty, value);
        }

        public Brush Stroke
        {
            get => (Brush)GetValue(StrokeProperty);
            set => SetValue(StrokeProperty, value);
        }

        public double StrokeThickness
        {
            get => (double)GetValue(StrokeThicknessProperty);
            set => SetValue(StrokeThicknessProperty, value);
        }

        public Brush Fill
        {
            get => (Brush)GetValue(FillProperty);
            set => SetValue(FillProperty, value);
        }

        public bool IsPositive
        {
            get => (bool)GetValue(IsPositiveProperty);
            set => SetValue(IsPositiveProperty, value);
        }

        private static void OnValuesChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((Sparkline)d).InvalidateVisual();
        }

        protected override void OnRender(DrawingContext drawingContext)
        {
            base.OnRender(drawingContext);

            var values = Values as List<double> ?? new List<double>(Values as double[] ?? Array.Empty<double>());
            if (values.Count < 2)
            {
                DrawSimpleIndicator(drawingContext, values.Count == 1 ? values[0] : 0);
                return;
            }

            double width = ActualWidth;
            double height = ActualHeight;
            double padding = 2;

            double min = values.Count > 0 ? values.Min() : 0;
            double max = values.Count > 0 ? values.Max() : 0;
            double range = max - min;

            if (range < 0.01) range = 1;

            var points = new List<Point>();
            for (int i = 0; i < values.Count; i++)
            {
                double x = padding + (i / (double)(values.Count - 1)) * (width - 2 * padding);
                double normalizedValue = (values[i] - min) / range;
                double y = padding + (1 - normalizedValue) * (height - 2 * padding);
                points.Add(new Point(x, y));
            }

            var strokeBrush = IsPositive ? new SolidColorBrush(Color.FromArgb(150, 16, 185, 129)) : new SolidColorBrush(Color.FromArgb(150, 239, 68, 68));
            var fillBrush = IsPositive ? new SolidColorBrush(Color.FromArgb(30, 16, 185, 129)) : new SolidColorBrush(Color.FromArgb(30, 239, 68, 68));

            if (Fill != null)
            {
                var fillPath = new Path();
                var streamGeometry = new StreamGeometry();
                using (var context = streamGeometry.Open())
                {
                    context.BeginFigure(points[0], true, false);
                    context.PolyLineTo(points.Skip(1).ToList(), true, true);
                    context.LineTo(new Point(width - padding, height), false);
                    context.LineTo(new Point(padding, height), true);
                    context.CloseFigure();
                }
                fillPath.Data = streamGeometry;
                fillPath.Fill = Fill;
                drawingContext.DrawGeometry(fillBrush, null, fillPath.Data);
            }

            var polyline = new Polyline();
            var pointCollection = new PointCollection();
            foreach (var point in points)
            {
                pointCollection.Add(point);
            }
            polyline.Points = pointCollection;
            polyline.Stroke = strokeBrush;
            polyline.StrokeThickness = StrokeThickness;
            polyline.Fill = Brushes.Transparent;
            drawingContext.DrawGeometry(Brushes.Transparent, new Pen(strokeBrush, StrokeThickness), polyline.RenderedGeometry);
        }

        private void DrawSimpleIndicator(DrawingContext drawingContext, double value)
        {
            var color = IsPositive ? Color.FromArgb(255, 16, 185, 129) : Color.FromArgb(255, 239, 68, 68);
            var brush = new SolidColorBrush(color);
            var pen = new Pen(brush, StrokeThickness);

            double y = value > 0 ? ActualHeight * 0.2 : ActualHeight * 0.8;
            drawingContext.DrawLine(pen, new Point(5, y), new Point(ActualWidth - 5, y));

            var endY = IsPositive ? ActualHeight * 0.8 : ActualHeight * 0.2;
            drawingContext.DrawLine(pen, new Point(ActualWidth - 10, y), new Point(ActualWidth - 5, (y + endY) / 2));
            drawingContext.DrawLine(pen, new Point(ActualWidth - 10, endY), new Point(ActualWidth - 5, (y + endY) / 2));
        }
    }
}

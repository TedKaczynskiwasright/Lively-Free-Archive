using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using System;
using System.Collections.Generic;
using Windows.UI;

namespace Lively.UI.WinUI.UserControls
{
    public sealed class SnowfallOverlay : Canvas
    {
        private const int FlakeCount = 42;
        private readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromMilliseconds(33) };
        private readonly List<Snowflake> flakes = [];
        private readonly Random random = new();

        public static readonly DependencyProperty IsSnowfallEnabledProperty =
            DependencyProperty.Register(
                nameof(IsSnowfallEnabled),
                typeof(bool),
                typeof(SnowfallOverlay),
                new PropertyMetadata(true, OnSnowfallEnabledChanged));

        public bool IsSnowfallEnabled
        {
            get => (bool)GetValue(IsSnowfallEnabledProperty);
            set => SetValue(IsSnowfallEnabledProperty, value);
        }

        public SnowfallOverlay()
        {
            IsHitTestVisible = false;
            timer.Tick += Timer_Tick;
            Loaded += SnowfallOverlay_Loaded;
            Unloaded += SnowfallOverlay_Unloaded;
            SizeChanged += SnowfallOverlay_SizeChanged;
        }

        private static void OnSnowfallEnabledChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
        {
            var overlay = (SnowfallOverlay)sender;
            if ((bool)args.NewValue)
                overlay.StartSnowfall();
            else
                overlay.timer.Stop();
        }

        private void SnowfallOverlay_Loaded(object sender, RoutedEventArgs e)
        {
            StartSnowfall();
        }

        private void SnowfallOverlay_Unloaded(object sender, RoutedEventArgs e)
        {
            timer.Stop();
        }

        private void SnowfallOverlay_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (flakes.Count == 0 && ActualWidth > 0 && ActualHeight > 0)
                CreateSnowflakes();
        }

        private void StartSnowfall()
        {
            if (!IsSnowfallEnabled || !IsLoaded)
                return;

            if (flakes.Count == 0 && ActualWidth > 0 && ActualHeight > 0)
                CreateSnowflakes();

            timer.Start();
        }

        private void CreateSnowflakes()
        {
            for (int i = 0; i < FlakeCount; i++)
            {
                double size = 2 + random.NextDouble() * 3.5;
                var flake = new Ellipse
                {
                    Width = size,
                    Height = size,
                    Fill = new SolidColorBrush(Color.FromArgb(235, 232, 246, 255)),
                    Opacity = 0.4 + random.NextDouble() * 0.5,
                    IsHitTestVisible = false
                };

                var snowflake = new Snowflake
                {
                    Element = flake,
                    X = random.NextDouble() * ActualWidth,
                    Y = random.NextDouble() * ActualHeight,
                    Speed = 1.2 + random.NextDouble() * 2.0,
                    Drift = (random.NextDouble() - 0.5) * 0.9,
                    Size = size
                };

                flakes.Add(snowflake);
                Children.Add(flake);
                Canvas.SetLeft(flake, snowflake.X);
                Canvas.SetTop(flake, snowflake.Y);
            }
        }

        private void Timer_Tick(object sender, object e)
        {
            double width = ActualWidth;
            double height = ActualHeight;
            if (width <= 0 || height <= 0)
                return;

            foreach (var flake in flakes)
            {
                flake.X += flake.Drift;
                flake.Y += flake.Speed;

                if (flake.X < -flake.Size)
                    flake.X = width;
                else if (flake.X > width)
                    flake.X = -flake.Size;

                if (flake.Y > height)
                {
                    flake.X = random.NextDouble() * width;
                    flake.Y = -flake.Size;
                }

                Canvas.SetLeft(flake.Element, flake.X);
                Canvas.SetTop(flake.Element, flake.Y);
            }
        }

        private sealed class Snowflake
        {
            public Ellipse Element { get; init; }
            public double X { get; set; }
            public double Y { get; set; }
            public double Speed { get; init; }
            public double Drift { get; init; }
            public double Size { get; init; }
        }
    }
}

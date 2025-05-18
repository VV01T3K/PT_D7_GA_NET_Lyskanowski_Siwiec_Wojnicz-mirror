using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace PT_D7_GA_NET_Lyskanowski_Siwiec_Wojnicz.UI;

/// <summary>
/// Interaction logic for MultithreadingPanel.xaml
/// </summary>
public partial class MultithreadingPanel : UserControl, INotifyPropertyChanged
{
    private Collection<ProgressBar> _progressBars = new();
    private DispatcherTimer _timer;
    private Random _random = new Random();

    public Collection<ProgressBar> ProgressBars
    {
        get => _progressBars;
        set
        {
            _progressBars = value;
            OnPropertyChanged();
        }
    }

    public MultithreadingPanel()
    {
        InitializeComponent();
        DataContext = this;

        for (int i = 0; i < 4; i++)
        {
            ProgressBars.Add(
                new ProgressBar
                {
                    Minimum = 0,
                    Maximum = 100,
                    Value = 0,
                }
            );
        }

        // Initialize timer
        _timer = new DispatcherTimer();
        _timer.Interval = TimeSpan.FromMilliseconds(50);
        _timer.Tick += Timer_Tick!;
    }

    private void Timer_Tick(object sender, EventArgs e)
    {
        for (int i = 0; i < ProgressBars.Count; i++)
        {
            double increment = _random.Next(1, 5);
            ProgressBars[i].Value = Math.Min(
                ProgressBars[i].Value + increment,
                ProgressBars[i].Maximum
            );
        }

        bool allCompleted = ProgressBars.All(pb => pb.Value >= pb.Maximum);
        if (allCompleted)
        {
            _timer.Stop();
            MessageBox.Show("All tasks completed!");
        }
    }

    private void StartButton_Click(object sender, RoutedEventArgs e)
    {
        // Reset progress bars
        foreach (var progressBar in ProgressBars)
        {
            progressBar.Value = 0;
        }

        // Start the timer
        _timer.Start();
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    protected void OnPropertyChanged([CallerMemberName] string propertyName = null!)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}

public class ProgressBar : INotifyPropertyChanged
{
    private double _value;
    private double _maximum;
    private double _minimum;

    public double Value
    {
        get => _value;
        set
        {
            _value = value;
            OnPropertyChanged();
        }
    }

    public double Maximum
    {
        get => _maximum;
        set
        {
            _maximum = value;
            OnPropertyChanged();
        }
    }

    public double Minimum
    {
        get => _minimum;
        set
        {
            _minimum = value;
            OnPropertyChanged();
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    protected void OnPropertyChanged([CallerMemberName] string propertyName = null!)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}

using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using PT_D7_GA_NET_Lyskanowski_Siwiec_Wojnicz.UI;
using PT_D7_GA_NET_Lyskanowski_Siwiec_Wojnicz.UI.Common;

namespace PT_D7_GA_NET_Lyskanowski_Siwiec_Wojnicz.UI.ViewModel;

public class MultithreadingViewModel : ViewModelBase
{
    private ObservableCollection<ProgressBarViewModel> _progressBars = new();
    private readonly DispatcherTimer _timer;
    private readonly Random _random = new Random();
    private bool _isRunning;

    public ObservableCollection<ProgressBarViewModel> ProgressBars
    {
        get => _progressBars;
        set
        {
            _progressBars = value;
            OnPropertyChanged();
        }
    }

    public ICommand StartCommand { get; private set; }
    public ICommand ResetCommand { get; private set; }

    public bool IsRunning
    {
        get => _isRunning;
        set
        {
            _isRunning = value;
            OnPropertyChanged();
            (StartCommand as RelayCommand)?.RaiseCanExecuteChanged();
            (ResetCommand as RelayCommand)?.RaiseCanExecuteChanged();
        }
    }

    public MultithreadingViewModel()
    {
        // Initialize progress bars
        for (int i = 0; i < 4; i++)
        {
            ProgressBars.Add(
                new ProgressBarViewModel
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

        // Initialize commands
        StartCommand = new RelayCommand(param => StartSimulation(), param => !IsRunning);

        ResetCommand = new RelayCommand(param => ResetSimulation(), param => !IsRunning);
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
            IsRunning = false;
            MessageBox.Show("All tasks completed!");
        }
    }

    public void StartSimulation()
    {
        foreach (var progressBar in ProgressBars)
        {
            progressBar.Value = 0;
        }

        IsRunning = true;
        _timer.Start();
    }

    public void ResetSimulation()
    {
        _timer.Stop();
        IsRunning = false;

        foreach (var progressBar in ProgressBars)
        {
            progressBar.Value = 0;
        }
    }
}

public class ProgressBarViewModel : ViewModelBase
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
}

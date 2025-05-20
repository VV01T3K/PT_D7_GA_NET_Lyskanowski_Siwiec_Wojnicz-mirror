using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using PT_D7_GA_NET_Lyskanowski_Siwiec_Wojnicz.Query;
using PT_D7_GA_NET_Lyskanowski_Siwiec_Wojnicz.UI.Common;

namespace PT_D7_GA_NET_Lyskanowski_Siwiec_Wojnicz.UI.ViewModel;

public class MultithreadingViewModel : ViewModelBase
{
    private ObservableCollection<ProgressBarViewModel> _progressBars = new();
    private readonly DispatcherTimer _timer;
    private readonly Random _random = new();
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
            OnPropertyChanged(nameof(CanStart));
            OnPropertyChanged(nameof(CanReset));
            (StartCommand as RelayCommand)?.RaiseCanExecuteChanged();
            (ResetCommand as RelayCommand)?.RaiseCanExecuteChanged();
        }
    }

    public bool CanStart => !IsRunning;
    public bool CanReset => !IsRunning;

    public MultithreadingViewModel()
    {
        for (var i = 0; i < 4; i++)
            ProgressBars.Add(
                new ProgressBarViewModel
                {
                    Minimum = 0,
                    Maximum = 100,
                    Value = 0,
                }
            );

        _timer = new DispatcherTimer();
        _timer.Interval = TimeSpan.FromMilliseconds(50);
        _timer.Tick += Timer_Tick!;

        StartCommand = new RelayCommand(param => StartSimulation(param!), param => !IsRunning);
        ResetCommand = new RelayCommand(param => ResetSimulation(), param => !IsRunning);
    }

    private void Timer_Tick(object sender, EventArgs e)
    {
        var allCompleted = ProgressBars.All(p => !p.IsActive);

        if (allCompleted)
        {
            _timer.Stop();
            IsRunning = false;
            MessageBox.Show("All active tasks completed!");
        }
    }

    private void StartTaskRunner(int idx)
    {
        var method = (QueryStarter.ExecutionMethod)idx;

        if (
            // check if using deprecated method
            method == QueryStarter.ExecutionMethod.DELEGATE
            // check if .net version is <=4.8
            && !(Environment.Version.Major <= 4 && Environment.Version.Minor <= 8)
        )
        {
            MessageBox.Show(
                "This method is not supported in .NET 5.0 and higher. Please use different method.",
                "Error",
                MessageBoxButton.OK,
                MessageBoxImage.Error
            );
            IsRunning = false;
            return;
        }

        var progressBar = ProgressBars[idx];
        progressBar.Value = 0;
        progressBar.IsActive = true;

        new QueryStarter(method).scheduleTasks(progressBar.ReportProgress);
    }

    public void StartSimulation(object param)
    {
        var parameter = (param as string)!;

        IsRunning = true;

        if (parameter == "All")
            for (var idx = 0; idx < ProgressBars.Count; idx++)
                StartTaskRunner(idx);
        else if (int.TryParse(parameter, out var index) && index >= 0 && index < ProgressBars.Count)
            StartTaskRunner(index);
        _timer.Start();
    }

    public void ResetSimulation()
    {
        _timer.Stop();
        IsRunning = false;

        foreach (var progressBar in ProgressBars)
        {
            progressBar.Value = 0;
            progressBar.IsActive = false;
        }
    }
}

public class ProgressBarViewModel : ViewModelBase
{
    private double _value;
    private double _maximum;
    private double _minimum;
    private bool _isActive;
    private int _tasksCompleted = 0;
    private readonly object _lock = new();

    public void ReportProgress(int id, int total)
    {
        lock (_lock)
        {
            _tasksCompleted += 1;
            Maximum = total;
            Value = _tasksCompleted;
            if (_tasksCompleted == total)
                IsActive = false;
        }
    }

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

    public bool IsActive
    {
        get => _isActive;
        set
        {
            _isActive = value;
            OnPropertyChanged();
        }
    }
}

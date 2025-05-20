using System.ComponentModel;

namespace PT_D7_GA_NET_Lyskanowski_Siwiec_Wojnicz.Query;

public class QueryStarter
{
    public enum ExecutionMethod
    {
        TASK,
        DELEGATE,
        ASYNC,
        WORKER
    };

    private ExecutionMethod _method;

    public QueryStarter(ExecutionMethod method)
    {
        _method = method;
    }

    public delegate void ReportProgress(int finishedTask, int totalTasks);

    private delegate void TaskExecution();

    private int _totalTasks;

    private void executeDelegate(IConsumerQuery query, ReportProgress progress, int taskId)
    {
        TaskExecution execution = query.Execute;
        execution.BeginInvoke(_ => progress.Invoke(taskId, _totalTasks), null);
    }

    private Task queryTask(IConsumerQuery query, ReportProgress progress, int taskId)
    {
        return Task.Run(() =>
        {
            query.Execute();
            progress.Invoke(taskId, _totalTasks);
        });
    }

    private void executeTask(IConsumerQuery query, ReportProgress progress, int taskId)
    {
        queryTask(query, progress, taskId);
    }

    private async void executeAsync(IConsumerQuery query, ReportProgress progress, int taskId)
    {
        await queryTask(query, progress, taskId);
    }

    private void executeBackgroundWorker(IConsumerQuery query, ReportProgress progress, int taskId)
    {
        var worker = new BackgroundWorker();
        worker.DoWork += new DoWorkEventHandler((sender, args) =>
        {
            query.Execute();
            progress.Invoke(taskId, _totalTasks);
        });
        worker.RunWorkerAsync();
    }

    private void executionFactory(IConsumerQuery query, ReportProgress progress, int taskId)
    {
        switch (_method)
        {
            case ExecutionMethod.DELEGATE:
            {
                executeDelegate(query, progress, taskId);
                break;
            }
            case ExecutionMethod.TASK:
            {
                executeTask(query, progress, taskId);
                break;
            }
            case ExecutionMethod.ASYNC:
            {
                executeAsync(query, progress, taskId);
                break;
            }
            case ExecutionMethod.WORKER:
            {
                executeBackgroundWorker(query, progress, taskId);
                break;
            }
        }
    }

    public void scheduleTasks(ReportProgress reportProgress)
    {
        var queue = new Producer().readQueue();
        _totalTasks = queue.Count;
        for (var i = 0; i < _totalTasks; i++) executionFactory(queue.Dequeue(), reportProgress, i);
    }
}
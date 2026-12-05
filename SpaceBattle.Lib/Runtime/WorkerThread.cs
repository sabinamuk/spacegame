namespace SpaceBattle.Lib.Runtime;

public sealed class WorkerThread
{
    private readonly Thread _thread;
    private readonly MatchWorker _worker;
    private readonly TimeSpan _idleDelay;
    private volatile bool _stopRequested;
    private volatile bool _hardStop;

    public WorkerThread(MatchWorker worker, string name = "match-worker", TimeSpan? idleDelay = null)
    {
        _worker = worker ?? throw new ArgumentNullException(nameof(worker));
        _idleDelay = idleDelay ?? TimeSpan.FromMilliseconds(50);
        _thread = new Thread(Run)
        {
            IsBackground = true,
            Name = name
        };
    }

    public bool IsAlive => _thread.IsAlive;

    public void Start() => _thread.Start();

    public void SoftStop() => _stopRequested = true;

    public void HardStop()
    {
        _hardStop = true;
        _stopRequested = true;
    }

    public bool Join(TimeSpan timeout) => _thread.Join(timeout);

    private void Run()
    {
        while (!_stopRequested)
        {
            _worker.RunIteration(_idleDelay);

            if (_hardStop)
                return;
        }

        if (!_hardStop)
            _worker.Drain();
    }
}

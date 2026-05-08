namespace Zhengyan.PortForward.Core.Services;

public interface IForwardedPortAdapter
{
    bool IsStarted { get; }

    void Start();

    void Stop();
}

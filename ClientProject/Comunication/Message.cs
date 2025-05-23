namespace ClientProject.Comunication;

public enum Response
{
    OK,
    PONG,
    ERROR,
}

public class Message
{
    public enum Command
    {
        SHUTDOWN,
        PING,
        CLEAR_LOGS,
        INCREMENT,
        DECREMENT,
        SHOW_DIFF,
    }

    public Command CommandType { get; set; }
    public object? Payload { get; set; }

    public Message(Command commandType, object? payload = null) =>
        (CommandType, Payload) = (commandType, payload);

    public override string ToString() => Enum.GetName(typeof(Command), CommandType) ?? "Unknown";
}

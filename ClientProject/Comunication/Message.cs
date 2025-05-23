namespace ClientProject.Comunication;

public enum Response
{
    OK,
    PONG,
    ERROR,
    CONNECTION_REFUSED,
    CONNECTION_ACCEPTED,
}

public class Message
{
    public enum Command
    {
        PING,
        INCREMENT,
        DECREMENT,
        SHOW_DIFF,
        NAME,
    }

    public Command CommandType { get; set; }
    public object? Payload { get; set; }

    public Message(Command commandType, object? payload = null) =>
        (CommandType, Payload) = (commandType, payload);

    public override string ToString() => Enum.GetName(typeof(Command), CommandType) ?? "Unknown";
}

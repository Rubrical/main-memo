namespace MainMemo.Core.Knowledge;

public record History(string Notice, long Id, List<VersionInfo> Versions, List<EventInfo> Events);

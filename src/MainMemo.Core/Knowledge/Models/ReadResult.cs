namespace MainMemo.Core.Knowledge;

public record ReadResult(
    string Notice,
    Place Place,
    MemoryView Memory,
    List<Related> Related,
    List<Preview> PartOf,
    Preview? Continues,
    bool Truncated);

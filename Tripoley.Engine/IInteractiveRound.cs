namespace Tripoley.Engine;

public interface IInteractiveRound
{
    bool IsComplete { get; }
    void ReevaluateAfterAbandon();
}

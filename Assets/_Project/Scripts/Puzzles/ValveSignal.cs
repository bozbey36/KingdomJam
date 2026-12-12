// The puzzle output of a Valve (a separate component because Valve is already an Interactable).
public class ValveSignal : PuzzleSignal
{
    public void Set(bool on) => SetActive(on);
}

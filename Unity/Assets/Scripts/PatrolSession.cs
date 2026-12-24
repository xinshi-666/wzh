using System;

public sealed class PatrolSession
{
    public enum Phase { Ready, Driving, Review, Finished }
    public Phase State { get; private set; }
    public int Completed { get; private set; }
    public int Errors { get; private set; }
    public int Count => expected.Length;
    readonly bool[] expected;

    public PatrolSession(params bool[] needsReview)
    {
        if (needsReview == null || needsReview.Length == 0)
            throw new ArgumentException("At least one observation is required");
        expected = (bool[])needsReview.Clone();
    }

    public void Begin()
    {
        Completed = Errors = 0;
        State = Phase.Driving;
    }

    public bool Observe(int index, float distance)
    {
        if (State != Phase.Driving || index != Completed ||
            !(distance >= 0 && distance <= 1.5f)) return false;
        State = Phase.Review;
        return true;
    }

    public bool Submit(bool flagged,bool retry=true)
    {
        if (State != Phase.Review) return false;
        if (expected[Completed] != flagged) { Errors++; if(retry)return false; }
        Completed++;
        State = Completed == Count ? Phase.Finished : Phase.Driving;
        return true;
    }
}

using System;

static class PatrolTests
{
    static int n;
    static void Check(bool ok)
    {
        if (!ok) throw new Exception("Failure at check " + (n+1));
        n++;
    }
    static void Main()
    {
        var s = new PatrolSession(false, true, false);
        Check(!s.Submit(false) && !s.Observe(0, 0));
        s.Begin();
        Check(!s.Observe(1, 0));
        Check(!s.Observe(0, 1.51f));
        Check(!s.Observe(0, float.NaN));
        Check(!s.Observe(0, -1));
        Check(s.Observe(0, 1.5f));
        Check(!s.Observe(0, 1));
        Check(!s.Submit(true) && s.Errors == 1 && s.Completed == 0);
        Check(s.Submit(false) && !s.Submit(false));
        Check(s.Observe(1, 0) && s.Submit(true));
        Check(s.Observe(2, 0) && s.Submit(false));
        Check(s.State == PatrolSession.Phase.Finished && s.Completed == 3);
        Check(!s.Observe(3, 0) && !s.Submit(false));
        s.Begin();
        Check(s.Completed == 0 && s.Errors == 0 && s.State == PatrolSession.Phase.Driving);
        Console.WriteLine(n + " patrol checks passed");
    }
}

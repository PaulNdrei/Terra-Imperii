using System.Numerics;

namespace Terra.Play.Build;

/// <summary>
/// The people on a bridge that they build or take down, and each thing in their hands. The rules only know how much of the
/// work is done, so the screen gives the crew that much time. Nothing moves without a person who holds it.
/// </summary>
public sealed class DeckCrew
{
    private const float Longest = 0.1f;
    private const float Forever = 3_000;

    // The people walk back to this place on the bank before they leave.
    private const float Bank = 0.6f;

    private readonly bool _isDown;
    private readonly float[] _at;
    private readonly bool[] _isDone;
    private readonly int[] _holder;
    private readonly Dictionary<DeckItem, (DeckJob Haul, int HaulIndex, DeckJob? Job, int Index)> _of = [];
    private readonly Dictionary<DeckItem, float> _restsAt = [];
    private readonly SortedDictionary<int, DeckWorker> _people = [];
    private readonly DeckWork _work;

    // For each job, the jobs that wait for it.
    private readonly List<(DeckJob By, DeckWait Wait)>[] _waiting;
    private float? _left;
    private bool _hasPiles;

    /// <param name="work">The parts of the bridge.</param>
    /// <param name="isDown">People take it down.</param>
    /// <param name="bed">The height of the ground below a place of the floor.</param>
    public DeckCrew(DeckWork work, bool isDown, Func<float, float>? bed = null)
        : this(work, isDown, new DeckPlan(work, bed))
    {
    }

    private DeckCrew(DeckWork work, bool isDown, DeckPlan plan)
    {
        (_work, _isDown, Plan) = (work, isDown, plan);
        _at = [.. plan.Jobs.Select(job => isDown ? job.Seconds : 0)];
        _isDone = new bool[plan.Jobs.Count];
        _holder = new int[plan.Jobs.Count];
        _waiting = [.. plan.Jobs.Select(_ => new List<(DeckJob, DeckWait)>())];
        foreach (var job in plan.Jobs)
        {
            foreach (var wait in job.Waits)
            {
                _waiting[wait.Other.Number].Add((job, wait));
            }
            for (var i = 0; i < job.Items.Count; i++)
            {
                _restsAt[job.Items[i]] = job.RestsAt(i);
                _of[job.Items[i]] = job.IsHaul ? (job, i, null, 0) : _of[job.Items[i]] with { Job = job, Index = i };
            }
        }
    }

    public DeckPlan Plan { get; }

    public IReadOnlyList<DeckItem> Items => Plan.Items;

    public IReadOnlyCollection<int> People => _people.Keys;

    /// <summary>Somebody is here and does not leave.</summary>
    public bool HasWorkers => _people.Values.Any(worker => !worker.Leaves);

    public bool IsDone => Array.TrueForAll(_isDone, done => done);

    /// <summary>The far end of the last board that lies, in metres. People can walk up to it.</summary>
    public float FloorTo => _work.FloorTo((span, board) => IsPlaced(new(DeckPart.Floor, span, board)));

    /// <summary>Where a person is and what the hands do.</summary>
    public DeckBody At(int person)
    {
        var worker = _people[person];
        return worker.Body with { Feet = worker.Feet };
    }

    /// <summary>The seconds of the work that is left for the people who are here.</summary>
    public float SecondsLeft()
    {
        if (_left is { } known)
        {
            return known;
        }
        var copy = Copy();
        if (!copy.HasWorkers)
        {
            return Forever;
        }
        var passed = 0f;
        while (!copy.IsDone && passed < Forever)
        {
            copy.Step(Longest, Longest);
            passed += Longest;
        }
        _left = passed;
        return passed;
    }

    /// <summary>Somebody comes to work, from a place on the bank or on the floor.</summary>
    public void Join(int person, Vector2 feet)
    {
        if (_people.TryGetValue(person, out var known))
        {
            _left = known.Leaves ? null : _left;
            known.Leaves = false;
            return;
        }
        _people[person] = new() { Number = person, Feet = feet };
        _left = null;
    }

    /// <summary>Somebody has another task. The person first finishes the own piece, and then walks to the bank.</summary>
    public void Leave(int person)
    {
        if (_people.TryGetValue(person, out var worker) && !worker.Leaves)
        {
            worker.Leaves = true;
            _left = null;
        }
    }

    /// <summary>The player takes the body of this person, so the piece goes back to where it was.</summary>
    public void Drop(int person)
    {
        if (_people.Remove(person, out var worker))
        {
            Release(worker, person);
            _left = null;
        }
    }

    /// <summary>Lets time go by.</summary>
    /// <param name="work">The seconds for the people who work. It follows the work in the rules.</param>
    /// <param name="real">The seconds for the people who only finish something and leave.</param>
    public void Pass(float work, float real = 0)
    {
        while (work > 0 || real > 0)
        {
            var (a, b) = (Math.Min(work, Longest), Math.Min(real, Longest));
            Step(a, b);
            (work, real) = (work - a, real - b);
            _left = _left is { } left ? Math.Max(left - a, 0) : null;
        }
    }

    /// <summary>Does a part of the work that is left, when nobody is there. No thing is in a hand after it.</summary>
    /// <returns>False when the share is too small for a whole job.</returns>
    public bool Skip(float share)
    {
        var before = _isDone.Count(done => done);
        for (var i = 1; i <= 4; i++)
        {
            Join(-i, new(0, -1));
        }
        var all = SecondsLeft();
        while (!IsDone && SecondsLeft() > all * (1 - share))
        {
            Pass(Longest);
        }
        foreach (var person in _people.Keys.Where(person => person < 0).ToArray())
        {
            Drop(person);
        }
        return _isDone.Count(done => done) > before;
    }

    /// <summary>Where a thing is, or null when it is still in the wood on the bank.</summary>
    public DeckPose? PoseOf(DeckItem item)
    {
        var (haul, index, job, own) = _of[item];
        if (job is not null && _at[job.Number] > 0)
        {
            return _at[job.Number] >= job.Seconds ? Plan.Rest(item) : job.PoseAt(own, _at[job.Number]);
        }

        // On the bank, only the last load that came back lies there.
        var isThere = _at[haul.Number] > 0 || (_isDown && (haul.Load == 0 || !_isDone[HaulOf(haul.Load - 1).Number]));
        return isThere ? haul.PoseAt(index, _at[haul.Number]) : null;
    }

    /// <summary>The thing is at its last place, also while somebody still nails it.</summary>
    public bool IsPlaced(DeckItem item) => _of[item].Job is { } job && _at[job.Number] >= _restsAt[item];

    /// <summary>The thing is on its way now.</summary>
    public bool IsMoving(DeckItem item) => HolderOf(item) != 0;

    public bool Holds(int person, DeckItem item) => HolderOf(item) == person;

    /// <summary>The front of the load that somebody pulls now, or null.</summary>
    public (Vector3 Left, Vector3 Right)? RopeOf(int person)
    {
        if (!_people.TryGetValue(person, out var worker) || worker.Job is not { IsHaul: true } job || worker.Body.Hands != DeckHands.Rope)
        {
            return null;
        }
        return job.Ropes(_at[job.Number]);
    }

    private int HolderOf(DeckItem item)
    {
        var (haul, _, job, _) = _of[item];
        return job is not null && _holder[job.Number] != 0 ? _holder[job.Number] : job is null || _at[job.Number] <= 0 ? _holder[haul.Number] : 0;
    }

    private DeckJob HaulOf(int load) => Plan.Jobs.First(job => job.IsHaul && job.Load == load);

    private DeckCrew Copy()
    {
        var copy = new DeckCrew(_work, _isDown, Plan);
        _at.CopyTo(copy._at, 0);
        _isDone.CopyTo(copy._isDone, 0);
        _holder.CopyTo(copy._holder, 0);
        copy._hasPiles = _hasPiles;
        foreach (var (person, worker) in _people)
        {
            copy._people[person] = worker.Copy();
        }
        return copy;
    }

    private void Step(float work, float real)
    {
        var hasPiles = Plan.Jobs.Any(job => _holder[job.Number] != 0 && job.Items[0].Part == DeckPart.Piles && (LimitOf(job) != _at[job.Number] || _at[job.Number] > 0));
        if (hasPiles != _hasPiles)
        {
            _hasPiles = hasPiles;
            foreach (var worker in _people.Values)
            {
                worker.Turn(hasPiles);
            }
        }
        foreach (var (person, worker) in _people.ToArray())
        {
            Move(person, worker, worker.Leaves ? real : work);
        }

        // The player took one of them away, and now each one waits for that piece: somebody must put the own one back.
        var last = _people.Where(pair => !pair.Value.Leaves).OrderByDescending(pair => pair.Value.Job?.Number ?? -1).FirstOrDefault();
        if (work > 0 && last.Value is { Job: not null, IsOnTheWay: false } && _people.Values.All(IsStuck) && !IsDone)
        {
            Release(last.Value, last.Key);
            last.Value.Job = null;
        }
    }

    private void Move(int person, DeckWorker worker, float seconds)
    {
        // Each turn ends a walk or a job, so a few turns are enough for a short time.
        for (var turn = 0; turn < 6 && seconds > 0; turn++)
        {
            if (worker.IsOnTheWay)
            {
                seconds = worker.Walk(seconds, _people.Values);
                continue;
            }
            if (worker.Job is not { } job)
            {
                if (worker.Leaves)
                {
                    if (worker.Feet.Y <= Bank + 0.01f)
                    {
                        _people.Remove(person);
                        return;
                    }
                    worker.Go(new(0, Bank), _hasPiles);
                    continue;
                }
                job = Next(worker);
                if (job is null)
                {
                    var spot = Rest(person, worker);
                    worker.Spot = spot;
                    worker.Body = new(default, new(0, 1), DeckHands.Free, null);
                    if (Vector2.Distance(spot, worker.Feet) < 0.05f)
                    {
                        return;
                    }
                    worker.Go(spot, _hasPiles);
                    continue;
                }
                (worker.Job, worker.Spot, _holder[job.Number]) = (job, null, person);
                worker.Go(job.BodyAt(_at[job.Number]).Feet, _hasPiles);
                continue;
            }
            var left = Work(worker, job, seconds);
            if (left == seconds)
            {
                return;
            }
            seconds = left;
        }
    }

    // Does a part of the job, and gives the seconds that are left.
    private float Work(DeckWorker worker, DeckJob job, float seconds)
    {
        var (at, end) = (_at[job.Number], LimitOf(job));
        var step = Math.Min(seconds, _isDown ? at - end : end - at);
        if (step <= 0)
        {
            (worker.Body, worker.Going) = (worker.Body with { Beat = null }, default);
            if (job.IsHaul)
            {
                // The load can lie on the floor until somebody takes the rope again, so the person does something else.
                (worker.Job, _holder[job.Number]) = (null, 0);
                return seconds - 0.001f;
            }
            return seconds;
        }
        _at[job.Number] = at = _isDown ? at - step : at + step;
        var body = job.BodyAt(at);
        worker.Body = _isDown ? DeckWorker.Backwards(body, job) : body;
        (worker.Going, worker.Feet) = (body.Feet - worker.Feet, body.Feet);
        if (at == GoalOf(job))
        {
            (_isDone[job.Number], worker.Job, _holder[job.Number]) = (true, null, 0);
            worker.Body = worker.Body with { Hands = DeckHands.Free, Beat = null };
        }
        return seconds - step;
    }

    private bool IsStuck(DeckWorker worker) => !worker.IsOnTheWay && worker.Job is { } job && LimitOf(job) == _at[job.Number];

    private float GoalOf(DeckJob job) => _isDown ? 0 : job.Seconds;

    // How far the job can go now. Backwards, a job first needs that the others gave back what they waited for.
    private float LimitOf(DeckJob job) => _isDown
        ? _waiting[job.Number].Where(pair => _at[pair.By.Number] > pair.Wait.From).Select(pair => pair.Wait.Moment).Append(0).Max()
        : job.Waits.Where(wait => _at[wait.Other.Number] < wait.Moment).Select(wait => wait.From).Append(job.Seconds).Min();

    // A place where nobody works now: near the end of the floor, before the load, or on the bank.
    private Vector2 Rest(int person, DeckWorker worker)
    {
        // Nobody waits on boards that somebody takes away.
        var floor = _work.FloorTo((span, board) => new DeckItem(DeckPart.Floor, span, board) is var item
            && IsPlaced(item) && (!_isDown || _holder[_of[item].Job!.Number] == 0));
        var bank = new Vector2(1.9f + (0.5f * _people.Keys.TakeWhile(other => other != person).Count()), -1);
        if (floor < 1.9f)
        {
            return bank;
        }
        var free = Plan.Spots(floor, _hasPiles || _isDown).Where(spot => spot.Y > 0
            && _people.All(pair => pair.Key == person || Vector2.Distance(pair.Value.Spot ?? pair.Value.Feet, spot) > 0.42f)).ToArray();
        return worker.Spot is { } now && free.Contains(now) ? now : free.Length > 0 ? free[0] : bank;
    }

    private DeckJob? Next(DeckWorker worker)
    {
        var jobs = Plan.Jobs;
        for (var i = 0; i < jobs.Count; i++)
        {
            var job = jobs[_isDown ? jobs.Count - 1 - i : i];
            if (!_isDone[job.Number] && _holder[job.Number] == 0 && IsFree(job, worker))
            {
                return job;
            }
        }
        return null;
    }

    // Somebody can go there when the work can begin, or when others already do all that comes first.
    private bool IsFree(DeckJob job, DeckWorker worker)
    {
        if (_isDown)
        {
            // Nobody takes a thing away while others still need it. The walk can begin before that.
            var walk = Vector2.Distance(worker.Feet, job.BodyAt(_at[job.Number]).Feet) / DeckJob.Fast;
            return _waiting[job.Number].All(pair => _at[pair.By.Number] - pair.Wait.From is var rest
                && (rest <= 0 || (_holder[pair.By.Number] != 0 && rest < walk && LimitOf(pair.By) <= pair.Wait.From)));
        }
        if (job.IsHaul)
        {
            return LimitOf(job) != _at[job.Number];
        }
        return job.Waits.All(wait => _at[wait.Other.Number] >= wait.Moment || (_holder[wait.Other.Number] != 0 && _at[wait.Other.Number] >= wait.Other.IsOutAt));
    }

    // The thing goes back to the start of its job. A load only stays where it is.
    private void Release(DeckWorker worker, int person)
    {
        if (worker.Job is { } job && _holder[job.Number] == person)
        {
            _holder[job.Number] = 0;
            _at[job.Number] = job.IsHaul ? _at[job.Number] : _isDown ? job.Seconds : 0;
        }
    }
}

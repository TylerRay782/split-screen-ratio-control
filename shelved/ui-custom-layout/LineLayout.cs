namespace SnapProbe;

readonly record struct LineLayout(bool Even, bool[] Enabled, double[] Ratio)
{
    public const int Count = 11;

    public static LineLayout Default()
    {
        var enabled = new bool[Count];
        var ratio = new double[Count];
        for (var i = 0; i < Count; i++)
        {
            enabled[i] = true;
            ratio[i] = i / (double)NumberRow.LastIndex;
        }

        return new LineLayout(true, enabled, ratio);
    }

    public static LineLayout From(bool even, bool[]? enabled, double[]? ratio)
    {
        if (enabled is null || ratio is null || enabled.Length != Count || ratio.Length != Count)
            return Default();

        return new LineLayout(even, (bool[])enabled.Clone(), (double[])ratio.Clone());
    }

    public bool IsEnabled(int index) => Enabled[index];

    public double RatioOf(int index) => Ratio[index];

    public int Part(int index, int whole)
    {
        var ratio = Ratio[index];
        var part = (int)Math.Round(ratio * whole, MidpointRounding.AwayFromZero);
        if (ratio <= 0)
            part = Math.Max(part, Math.Min(NumberRow.InsetPx, whole - 1));
        if (ratio >= 1)
            part = Math.Min(part, Math.Max(whole - NumberRow.InsetPx, 1));
        return Math.Clamp(part, 1, Math.Max(1, whole - 1));
    }

    public LineLayout Copy() => new(Even, (bool[])Enabled.Clone(), (double[])Ratio.Clone());

    public bool Same(LineLayout other)
    {
        if (Even != other.Even)
            return false;
        for (var i = 0; i < Count; i++)
        {
            if (Enabled[i] != other.Enabled[i] || Math.Abs(Ratio[i] - other.Ratio[i]) > 0.000001)
                return false;
        }

        return true;
    }

    public LineLayout WithEven(bool even)
    {
        var next = Copy();
        if (!even)
            return new LineLayout(false, next.Enabled, next.Ratio);
        return PlaceEven(new LineLayout(true, next.Enabled, next.Ratio), MaxStep(next));
    }

    public LineLayout WithEnabled(int index, bool on)
    {
        var next = Copy();
        next.Enabled[index] = on;
        if (!next.Even)
        {
            if (on)
                next.Ratio[index] = FreeRatio(next, index);
            return next;
        }

        return PlaceEven(next, MaxStep(next));
    }

    public LineLayout Drag(int index, double ratio)
    {
        if (!Enabled[index])
            return this;
        ratio = Math.Clamp(ratio, 0, 1);
        if (!Even)
            return MoveFree(Copy(), index, ratio);

        var rank = Rank(this, index);
        var step = rank == 0 ? Math.Abs(ratio - 0.5) : Math.Abs(0.5 - ratio) / rank;
        return PlaceEven(Copy(), step);
    }

    static LineLayout PlaceEven(LineLayout board, double step)
    {
        step = Math.Clamp(step, 0, MaxStep(board));
        var ratio = (double[])board.Ratio.Clone();
        ratio[NumberRow.CenterIndex] = 0.5;
        for (var i = 0; i < Count; i++)
        {
            if (!board.Enabled[i] || i == NumberRow.CenterIndex)
                continue;
            var sign = i < NumberRow.CenterIndex ? -1 : 1;
            ratio[i] = 0.5 + (sign * step * Rank(board, i));
        }

        return new LineLayout(true, (bool[])board.Enabled.Clone(), ratio);
    }

    static LineLayout MoveFree(LineLayout board, int index, double ratio)
    {
        var min = 0.0;
        var max = 1.0;
        for (var i = index - 1; i >= 0; i--)
        {
            if (!board.Enabled[i])
                continue;
            min = board.Ratio[i] + 0.01;
            break;
        }

        for (var i = index + 1; i < Count; i++)
        {
            if (!board.Enabled[i])
                continue;
            max = board.Ratio[i] - 0.01;
            break;
        }

        if (min <= max)
            board.Ratio[index] = Math.Clamp(ratio, min, max);
        return board;
    }

    static double FreeRatio(LineLayout board, int index)
    {
        var min = 0.0;
        var max = 1.0;
        for (var i = index - 1; i >= 0; i--)
        {
            if (!board.Enabled[i])
                continue;
            min = board.Ratio[i] + 0.01;
            break;
        }

        for (var i = index + 1; i < Count; i++)
        {
            if (!board.Enabled[i])
                continue;
            max = board.Ratio[i] - 0.01;
            break;
        }

        var guess = index / (double)NumberRow.LastIndex;
        return min <= max ? Math.Clamp(guess, min, max) : board.Ratio[index];
    }

    static int Rank(LineLayout board, int index)
    {
        if (index == NumberRow.CenterIndex)
            return 0;
        var count = 0;
        if (index < NumberRow.CenterIndex)
        {
            for (var i = index; i < NumberRow.CenterIndex; i++)
            {
                if (board.Enabled[i])
                    count++;
            }
        }
        else
        {
            for (var i = NumberRow.CenterIndex + 1; i <= index; i++)
            {
                if (board.Enabled[i])
                    count++;
            }
        }

        return count;
    }

    static double MaxStep(LineLayout board)
    {
        var left = 0;
        var right = 0;
        for (var i = 0; i < Count; i++)
        {
            if (!board.Enabled[i] || i == NumberRow.CenterIndex)
                continue;
            var rank = Rank(board, i);
            if (i < NumberRow.CenterIndex)
                left = Math.Max(left, rank);
            else
                right = Math.Max(right, rank);
        }

        var max = 0.5;
        if (left > 0)
            max = Math.Min(max, 0.5 / left);
        if (right > 0)
            max = Math.Min(max, 0.5 / right);
        return max;
    }
}

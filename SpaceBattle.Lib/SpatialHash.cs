namespace SpaceBattle.Lib;

public class SpatialHash : ISweptSpatialHash
{
    private readonly int _cellSize;
    private readonly Dictionary<(int, int), List<(string Id, ICollidable Collidable)>> _cells = new();
    private readonly Dictionary<string, (int, int)> _idToCell = new();

    public SpatialHash(int cellSize = 10)
    {
        _cellSize = cellSize;
    }

    private (int, int) GetCell(Vector pos)
    {
        CollisionDimensions.RequireTwoDimensional(pos, nameof(pos));

        return ((int)Math.Floor((double)pos[0] / _cellSize),
                (int)Math.Floor((double)pos[1] / _cellSize));
    }

    public void Add(string id, ICollidable obj)
    {
        var cell = GetCell(obj.GetPosition());
        if (!_cells.ContainsKey(cell))
            _cells[cell] = new List<(string, ICollidable)>();
        _cells[cell].Add((id, obj));
        _idToCell[id] = cell;
    }

    public void Remove(string id)
    {
        if (!_idToCell.TryGetValue(id, out var cell))
            return;
        _cells[cell].RemoveAll(e => e.Id == id);
        _idToCell.Remove(id);
    }

    public IEnumerable<(string Id, ICollidable Collidable)> GetNearby(Vector position) =>
        GetNearby(position, position);

    public IEnumerable<(string Id, ICollidable Collidable)> GetNearby(Vector from, Vector to)
    {
        var (fromX, fromY) = GetCell(from);
        var (toX, toY) = GetCell(to);

        var minX = Math.Min(fromX, toX) - 1;
        var maxX = Math.Max(fromX, toX) + 1;
        var minY = Math.Min(fromY, toY) - 1;
        var maxY = Math.Max(fromY, toY) + 1;

        for (var x = minX; x <= maxX; x++)
            for (var y = minY; y <= maxY; y++)
            {
                if (_cells.TryGetValue((x, y), out var list))
                    foreach (var entry in list)
                        yield return entry;
            }
    }
}

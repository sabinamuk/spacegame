using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

namespace SpaceBattle.Lib.Server;

public sealed class HashRing
{
    private readonly (ulong Point, string Node)[] _points;

    public HashRing(IEnumerable<string> nodes, int replicas = 64)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(replicas);
        var points = new List<(ulong Point, string Node)>();
        foreach (var node in nodes.Distinct(StringComparer.Ordinal))
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(node);
            for (var i = 0; i < replicas; i++)
                points.Add((Hash(FormattableString.Invariant($"{node}/{i}")), node));
        }

        if (points.Count == 0)
            throw new ArgumentException("At least one node is required.", nameof(nodes));

        _points = points.OrderBy(p => p.Point).ThenBy(p => p.Node, StringComparer.Ordinal).ToArray();
    }

    public string Owner(string key)
    {
        var point = Hash(key);
        var low = 0;
        var high = _points.Length;
        while (low < high)
        {
            var mid = low + (high - low) / 2;
            if (_points[mid].Point < point)
                low = mid + 1;
            else
                high = mid;
        }
        return _points[low % _points.Length].Node;
    }

    private static ulong Hash(string key) =>
        BinaryPrimitives.ReadUInt64BigEndian(SHA256.HashData(Encoding.UTF8.GetBytes(key)));
}

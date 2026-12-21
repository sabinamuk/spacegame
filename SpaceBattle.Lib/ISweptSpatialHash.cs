namespace SpaceBattle.Lib;

public interface ISweptSpatialHash : ISpatialHash
{
    IEnumerable<(string Id, ICollidable Collidable)> GetNearby(Vector from, Vector to);
}

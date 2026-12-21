namespace SpaceBattle.Lib;

public class CheckCollisionCommand : ICommand
{
    private readonly string _selfId;
    private readonly ICollidable _self;
    private readonly ISpatialHash _spatialHash;
    private readonly ICollisionDetector _detector;
    private readonly ICommand _onCollision;

    public CheckCollisionCommand(
        string selfId,
        ICollidable self,
        ISpatialHash spatialHash,
        ICollisionDetector detector,
        ICommand onCollision)
    {
        _selfId = selfId;
        _self = self;
        _spatialHash = spatialHash;
        _detector = detector;
        _onCollision = onCollision;
    }

    public void Execute()
    {
        var position = _self.GetPosition();
        var candidates = _spatialHash is ISweptSpatialHash sweptSpatialHash
            ? sweptSpatialHash.GetNearby(position, position + _self.GetVelocity())
            : _spatialHash.GetNearby(position);

        foreach (var (id, other) in candidates)
        {
            if (id == _selfId)
                continue;

            if (_detector.Collides(_self, other))
            {
                _onCollision.Execute();
                return;
            }
        }
    }
}

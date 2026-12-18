namespace Tripoley.Api.Observability;

using System.Diagnostics.Metrics;
using Tripoley.Api.Rooms;

public sealed class TripoleyTelemetry : IDisposable
{
    public const string MeterName = "Tripoley.Api";
    public const string HubActivitySourceName = "Tripoley.Api.Hub";

    private readonly Counter<long> _gamesStarted;

    public Meter Meter { get; }

    public TripoleyTelemetry(IRoomRegistry rooms)
    {
        Meter = new Meter(MeterName);

        Meter.CreateObservableGauge("tripoley.rooms.active", rooms.ActiveRoomCount,
            unit: "{room}", description: "Rooms in the lobby or in progress.");
        Meter.CreateObservableGauge("tripoley.players.connected", rooms.ConnectedPlayerCount,
            unit: "{player}", description: "Connected human players across all rooms.");
        _gamesStarted = Meter.CreateCounter<long>("tripoley.games.started",
            unit: "{game}", description: "Games started.");
    }

    public void GameStarted() => _gamesStarted.Add(1);

    public void Dispose() => Meter.Dispose();
}

using System.Diagnostics.Metrics;
using Tripoley.Api.Observability;
using Tripoley.Api.Rooms;

namespace Tripoley.Api.Tests;

public class TripoleyTelemetryTests
{
    [Fact]
    public void ObservableGauges_ReportActiveRoomsAndConnectedPlayers()
    {
        var registry = new InMemoryRoomRegistry();
        registry.Create().AddMember("user-1", "Jeff");

        Room playing = registry.Create();
        foreach ((string id, string name) in new[] { ("user-2", "Ann"), ("user-3", "Cy") })
        {
            playing.AddMember(id, name);
            playing.SetReady(id, true);
        }
        playing.StartGame();

        using var telemetry = new TripoleyTelemetry(registry);
        var gauges = CollectGauges(telemetry);

        Assert.Equal(2, gauges["tripoley.rooms.active"]);
        Assert.Equal(3, gauges["tripoley.players.connected"]);
    }

    [Fact]
    public void GameStarted_IncrementsTheCounter()
    {
        var registry = new InMemoryRoomRegistry();
        using var telemetry = new TripoleyTelemetry(registry);

        long started = 0;
        using var listener = new MeterListener
        {
            InstrumentPublished = (instrument, l) =>
            {
                if (ReferenceEquals(instrument.Meter, telemetry.Meter) && instrument.Name == "tripoley.games.started")
                    l.EnableMeasurementEvents(instrument);
            },
        };
        listener.SetMeasurementEventCallback<long>((_, measurement, _, _) => started += measurement);
        listener.Start();

        telemetry.GameStarted();
        telemetry.GameStarted();

        Assert.Equal(2, started);
    }

    private static Dictionary<string, int> CollectGauges(TripoleyTelemetry telemetry)
    {
        var values = new Dictionary<string, int>();
        using var listener = new MeterListener
        {
            InstrumentPublished = (instrument, l) =>
            {
                if (ReferenceEquals(instrument.Meter, telemetry.Meter))
                    l.EnableMeasurementEvents(instrument);
            },
        };
        listener.SetMeasurementEventCallback<int>((instrument, measurement, _, _) => values[instrument.Name] = measurement);
        listener.Start();
        listener.RecordObservableInstruments();
        return values;
    }
}

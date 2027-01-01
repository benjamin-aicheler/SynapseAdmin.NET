using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using SynapseAdmin.Gateways.Models.Responses;

namespace SynapseAdmin.Demo.Data;

/// <summary>
/// The invented homeserver <c>example.org</c>. Names and addresses are reserved ones only: <c>example.*</c> domains
/// (RFC 2606) and documentation IP ranges (RFC 5737, RFC 3849). Everything is derived from the lists below without
/// randomness, so two runs differ only in the dates, which are relative to the start of the run.
/// </summary>
internal sealed class SampleData
{
    public const string ServerName = "example.org";
    public const string HomeserverUrl = "https://matrix.example.org";
    public const string AdminId = "@admin:example.org";
    public const string AccessToken = "demo";
    public const string AdminDeviceId = "DEMOADMIN0";

    private const long Minute = 60_000;
    private const long Hour = 60 * Minute;
    private const long Day = 24 * Hour;

    private readonly long _now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

    public List<UserListResponse.User> Users { get; }
    public List<SampleRoom> Rooms { get; }
    public List<SampleMedia> Media { get; } = [];
    public List<EventReportDetailsResponse> Reports { get; } = [];
    public List<RegistrationTokenListResponse.RegistrationToken> Tokens { get; }
    public List<DestinationListResponse.FederationDestination> Destinations { get; }

    public SampleData()
    {
        Users = CreateUsers();
        Rooms = CreateRooms();
        foreach (var room in Rooms) FillRoom(room);
        CreateReports();
        Tokens =
        [
            new() { Token = "welcome-2027", UsesAllowed = 50, Completed = 17, Pending = 1, ExpiryTime = _now + 60 * Day },
            new() { Token = "book-club", UsesAllowed = 10, Completed = 10 },
            new() { Token = "family", Completed = 4 },
            new() { Token = "summer-party", UsesAllowed = 100, Completed = 63, ExpiryTime = _now - 120 * Day },
            new() { Token = "hiking-group", UsesAllowed = 20, Completed = 8, ExpiryTime = _now + 14 * Day }
        ];
        Destinations = CreateDestinations();
    }

    private List<UserListResponse.User> CreateUsers()
    {
        (string Name, string Display)[] people =
        [
            ("admin", "Demo Admin"), ("alice", "Alice"), ("bob", "Bob"), ("carla", "Carla"), ("david", "David"), ("emma", "Emma"),
            ("felix", "Felix"), ("grace", "Grace"), ("henry", "Henry"), ("iris", "Iris"), ("jonas", "Jonas"), ("karin", "Karin"),
            ("leo", "Leo"), ("mia", "Mia"), ("noah", "Noah"), ("olivia", "Olivia"), ("paul", "Paul"), ("quinn", "Quinn"),
            ("rosa", "Rosa"), ("samuel", "Samuel"), ("weatherbot", "Weather Bot"), ("spam4711", "Cheap Watches")
        ];

        return people.Select((person, i) => new UserListResponse.User
        {
            Name = $"@{person.Name}:{ServerName}",
            DisplayName = person.Display,
            AvatarUrl = i % 4 == 3 ? null : $"mxc://{ServerName}/avatar-{person.Name}",
            Admin = person.Name is "admin" or "alice",
            IsGuest = false,
            UserType = person.Name == "weatherbot" ? "bot" : null,
            AppserviceId = person.Name == "weatherbot" ? "weather" : null,
            Deactivated = person.Name == "samuel",
            Locked = person.Name == "quinn",
            Suspended = person.Name == "paul",
            ShadowBanned = person.Name == "spam4711",
            Approved = true,
            ConsentVersion = "1.0",
            // Milliseconds here, as in Synapse's user list; GetUserDetailsAsync converts to seconds.
            CreationTs = _now - (700 - i * 32) * Day - i * 37 * Minute,
            LastSeenTs = person.Name == "samuel" ? _now - 210 * Day : _now - (i * i * 47 + 3) * Minute
        }).ToList();
    }

    private static List<SampleRoom> CreateRooms() =>
    [
        new("community", "Community", "News and everything about this server", 20) { Public = true },
        new("lobby", "Lobby", "Say hello!", 18) { Public = true },
        new("book-club", "Book Club", "This month: a mystery novel", 9) { Public = true },
        new("hiking", "Hiking", "Tours, maps and photos", 12) { Public = true },
        new("photography", "Photography", "Share your best pictures", 11) { Public = true },
        new("cooking", "Cooking", "Recipes and kitchen disasters", 8) { Public = true },
        new("board-games", "Board Games", "Game night every second Friday", 7),
        new("admins", "Server Admins", "Maintenance and moderation", 2) { Encrypted = true },
        new("family", "Family", null, 4) { Encrypted = true },
        new("cheap-deals", "CHEAP DEALS!!!", "Best prices", 1) { Public = true, BlockedBy = AdminId },
        new("weather", "Weather", "Daily forecast", 6) { Public = true },
        new("clubs", "All Clubs", "A space for all our clubs", 14) { Public = true, IsSpace = true, Children = ["book-club", "hiking", "photography", "cooking", "board-games"] }
    ];

    private void FillRoom(SampleRoom room)
    {
        var index = Rooms.IndexOf(room);
        var locals = Users.Where(u => !u.Deactivated && u.Name != $"@spam4711:{ServerName}").Select(u => u.Name).ToList();
        room.Members = room.Key == "cheap-deals"
            ? [$"@spam4711:{ServerName}"]
            : Enumerable.Range(0, room.MemberCount).Select(i => locals[(i == 0 ? index % 2 : i + index) % locals.Count]).Distinct().ToList();
        if (room.Public && room.MemberCount > 8) room.Members.AddRange(["@yuki:example.com", "@zoe:example.net"]);

        var created = _now - (600 - index * 40) * Day;
        room.State.Add(State(room, "m.room.create", "", created, new JsonObject { ["room_version"] = "11" }));
        room.State.Add(State(room, "m.room.name", "", created, new JsonObject { ["name"] = room.Name }));
        room.State.Add(State(room, "m.room.canonical_alias", "", created, new JsonObject { ["alias"] = room.Alias }));
        room.State.Add(State(room, "m.room.join_rules", "", created, new JsonObject { ["join_rule"] = room.JoinRule }));
        room.State.Add(State(room, "m.room.history_visibility", "", created, new JsonObject { ["history_visibility"] = "shared" }));
        room.State.Add(State(room, "m.room.power_levels", "", created, new JsonObject { ["users"] = new JsonObject { [room.Members[0]] = 100 }, ["events_default"] = 0 }));
        if (room.Topic != null) room.State.Add(State(room, "m.room.topic", "", created, new JsonObject { ["topic"] = room.Topic }));
        if (room.Encrypted) room.State.Add(State(room, "m.room.encryption", "", created, new JsonObject { ["algorithm"] = "m.megolm.v1.aes-sha2" }));
        foreach (var child in room.Children)
        {
            room.State.Add(State(room, "m.space.child", $"!{child}:{ServerName}", created,
                new JsonObject { ["via"] = new JsonArray(ServerName), ["suggested"] = child == "book-club" }));
        }
        foreach (var member in room.Members)
        {
            var user = Users.Find(u => u.Name == member);
            var content = new JsonObject { ["membership"] = "join", ["displayname"] = user?.DisplayName ?? (member.StartsWith("@yuki", StringComparison.Ordinal) ? "Yuki" : "Zoe") };
            if (user?.AvatarUrl != null) content["avatar_url"] = user.AvatarUrl;
            room.State.Add(State(room, "m.room.member", member, created + Day, content, member));
        }

        string[] lines = room.Key switch
        {
            "cheap-deals" => ["Buy now! Best watches, best prices!", "Only today: 90 % off"],
            "weather" => ["Today: sunny, 21 °C", "Tomorrow: light rain, 16 °C", "Weekend: cloudy with sunny spells"],
            "hiking" => ["Who is coming along on Sunday?", "I am in! Which route?", "The lake trail, about 12 km.", "Should I bring the big map?", "Yes please, there is no signal up there.", "Great, see you at 9 at the station."],
            "book-club" => ["Has everybody finished chapter ten?", "Almost. No spoilers, please!", "I think it was the gardener.", "It is always the gardener.", "Next meeting is on Thursday."],
            "photography" => ["I uploaded the pictures from the coast.", "The light in the second one is wonderful!", "Which lens did you use?", "Just the old 50 mm."],
            "cooking" => ["My bread did not rise again.", "How old is your yeast?", "Oh. That explains it.", "Here is my recipe, it always works."],
            _ => ["Good morning everyone!", "Welcome to the new members!", "The server will be updated tonight at 22:00.", "Thanks for the heads-up.", "Everything is back online.", "That was quick, thank you!"]
        };
        for (var i = 0; i < lines.Length; i++)
        {
            var content = room.Encrypted
                ? new JsonObject { ["algorithm"] = "m.megolm.v1.aes-sha2", ["ciphertext"] = "(encrypted)", ["session_id"] = "demo-session" }
                : new JsonObject { ["msgtype"] = "m.text", ["body"] = lines[i] };
            room.Messages.Add(new JsonObject
            {
                ["event_id"] = $"$demo-{room.Key}-{i + 1}",
                ["type"] = room.Encrypted ? "m.room.encrypted" : "m.room.message",
                ["room_id"] = room.RoomId,
                ["sender"] = room.Key == "weather" ? $"@weatherbot:{ServerName}" : room.Members[i % room.Members.Count],
                ["origin_server_ts"] = _now - (lines.Length - i) * (37 + index * 11) * Minute,
                ["content"] = content
            });
        }

        if (!room.IsSpace) AddMedia(room, index);
    }

    private void AddMedia(SampleRoom room, int index)
    {
        (string Name, string Type, long Size)[] files =
        [
            ("sunrise.jpg", "image/jpeg", 2_412_331), ("mountains.jpg", "image/jpeg", 3_904_120), ("lake.png", "image/png", 1_250_442),
            ("forest.jpg", "image/jpeg", 2_880_017), ("meeting-notes.pdf", "application/pdf", 184_220), ("coast.jpg", "image/jpeg", 4_115_908),
            ("trail-map.pdf", "application/pdf", 1_904_551), ("voice-message.ogg", "audio/ogg", 412_006), ("garden.png", "image/png", 990_431),
            ("time-lapse.mp4", "video/mp4", 18_220_764)
        ];
        var count = room.Key switch { "photography" => 10, "hiking" => 8, "cheap-deals" => 2, "weather" or "admins" => 1, _ => 4 };
        for (var i = 0; i < count; i++)
        {
            var file = files[(i + (count == 10 ? 0 : index)) % files.Length];
            var remote = room.Public && i % 5 == 4;
            Media.Add(new SampleMedia($"{room.Key}-{i + 1}", remote ? "example.com" : ServerName, room, file.Name, file.Type, file.Size,
                remote ? null : room.Members.Where(m => m.EndsWith($":{ServerName}", StringComparison.Ordinal)).ElementAt(i % Math.Min(3, room.Members.Count)),
                _now - (i * 3 + index + 1) * Day - i * 53 * Minute)
            {
                QuarantinedBy = room.Key == "cheap-deals" ? AdminId : null,
                Protected = room.Key == "community" && i == 0
            });
        }
    }

    private void CreateReports()
    {
        (string Room, int Message, string Reporter, string Reason, int Score)[] reports =
        [
            ("cheap-deals", 1, "alice", "Spam", -100), ("cheap-deals", 0, "bob", "Advertising", -80),
            ("book-club", 2, "emma", "Spoiler without a warning", -10), ("lobby", 3, "henry", "Reported by mistake", 0),
            ("cooking", 0, "mia", "Off-topic", -5)
        ];
        for (var i = 0; i < reports.Length; i++)
        {
            var (key, message, reporter, reason, score) = reports[i];
            var room = Rooms.First(r => r.Key == key);
            var reported = room.Messages[message];
            Reports.Add(new EventReportDetailsResponse
            {
                Id = (reports.Length - i).ToString(CultureInfo.InvariantCulture),
                ReceivedTs = _now - (i * 19 + 2) * Hour,
                RoomId = room.RoomId,
                Name = room.Name,
                CanonicalAlias = room.Alias,
                EventId = (string)reported["event_id"]!,
                Sender = (string)reported["sender"]!,
                UserId = $"@{reporter}:{ServerName}",
                Reason = reason,
                Score = score,
                EventJson = reported.DeepClone().AsObject()
            });
        }
    }

    private List<DestinationListResponse.FederationDestination> CreateDestinations()
    {
        string[] names = ["example.com", "example.net", "matrix.example.com", "chat.example.net", "old.example.com", "books.example.net", "offline.example.com", "photos.example.net"];
        return names.Select((name, i) => name is "old.example.com" or "offline.example.com"
            ? new DestinationListResponse.FederationDestination { Destination = name, RetryLastTs = _now - (i + 1) * Hour, RetryInterval = i * 12 * Hour, FailureTs = _now - i * 4 * Day, LastSuccessfulStreamOrdering = 1200 + i }
            : new DestinationListResponse.FederationDestination { Destination = name, LastSuccessfulStreamOrdering = 48_200 + i }).ToList();
    }

    public UserDeviceListResponse DevicesOf(string userId)
    {
        var i = Users.FindIndex(u => u.Name == userId);
        if (i < 0 || Users[i].Deactivated) return new UserDeviceListResponse();
        var seen = Users[i].LastSeenTs ?? _now;
        List<UserDeviceListResponse.Device> devices =
        [
            Device(userId == AdminId ? AdminDeviceId : $"DEMOWEB{i:00}", "Web browser", $"192.0.2.{i + 10}", "Mozilla/5.0 (X11; Linux x86_64)", seen)
        ];
        if (i % 2 == 0) devices.Add(Device($"DEMOPHONE{i:00}", "Phone", $"198.51.100.{i + 20}", "ExampleClient/2.4 (Android)", seen - 5 * Hour));
        if (i % 5 == 0) devices.Add(Device($"DEMOTABLET{i:00}", "Old tablet", $"203.0.113.{i + 5}", "ExampleClient/1.1 (Android)", seen - 90 * Day));
        return new UserDeviceListResponse { Devices = devices, Total = devices.Count };

        UserDeviceListResponse.Device Device(string id, string name, string ip, string agent, long lastSeen) =>
            new() { DeviceId = id, DisplayName = name, LastSeenIp = ip, LastSeenUserAgent = agent, LastSeenTs = lastSeen, UserId = userId, Dehydrated = false };
    }

    private static StateEventResponse State(SampleRoom room, string type, string stateKey, long ts, JsonObject content, string? sender = null) => new()
    {
        Type = type,
        StateKey = stateKey,
        RawContent = content,
        OriginServerTs = ts,
        RoomId = room.RoomId,
        Sender = sender ?? room.Members[0],
        EventId = $"$demo-state-{room.Key}-{room.State.Count + 1}"
    };

    public static RoomEvent ToRoomEvent(JsonObject source) => source.Deserialize<RoomEvent>()!;
}

internal sealed class SampleRoom(string key, string name, string? topic, int memberCount)
{
    public string Key { get; } = key;
    public string Name { get; } = name;
    public string? Topic { get; } = topic;
    public int MemberCount { get; } = memberCount;
    public bool Public { get; init; }
    public bool Encrypted { get; init; }
    public bool IsSpace { get; init; }
    public string? BlockedBy { get; init; }
    public string[] Children { get; init; } = [];
    public string RoomId => $"!{Key}:{SampleData.ServerName}";
    public string Alias => $"#{Key}:{SampleData.ServerName}";
    public string JoinRule => Public ? "public" : "invite";
    public List<string> Members { get; set; } = [];
    public List<StateEventResponse> State { get; } = [];
    public List<JsonObject> Messages { get; } = [];
}

internal sealed record SampleMedia(string Id, string Origin, SampleRoom Room, string Name, string Type, long Size, string? UserId, long CreatedTs)
{
    public string? QuarantinedBy { get; init; }
    public bool Protected { get; init; }
    public string Mxc => $"mxc://{Origin}/{Id}";
}

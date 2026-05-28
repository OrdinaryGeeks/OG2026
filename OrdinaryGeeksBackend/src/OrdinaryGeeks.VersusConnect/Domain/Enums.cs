namespace OrdinaryGeeks.VersusConnect.Domain;

public enum GameType : byte
{
    Other = 0,
    Basketball = 1,
    Volleyball = 2,
    Soccer = 3,
    Tennis = 4,
    Pickleball = 5,
    Golf = 6,
    CardGame = 10,
    BoardGame = 11,
    Videogame = 20,
    TabletopRpg = 21,
}

public enum EventMode : byte
{
    /// Players cooperate (e.g. board game night, co-op video game).
    With = 0,
    /// Players compete against each other (e.g. pickup basketball).
    Against = 1,
    /// Either; teams form at the event.
    Either = 2,
}

public enum EventStatus : byte
{
    Scheduled = 0,
    Cancelled = 1,
    Completed = 2,
}

public enum SignupStatus : byte
{
    Going = 0,
    Maybe = 1,
    Waitlist = 2,
    NoShow = 10,
    Attended = 11,
    Withdrew = 20,
}

public enum FriendshipStatus : byte
{
    Pending = 0,
    Accepted = 1,
    Blocked = 2,
    Declined = 3,
}

public enum DevicePlatform : byte
{
    Unknown = 0,
    Ios = 1,
    Android = 2,
    Web = 3,
}

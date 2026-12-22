namespace PetBreedsMcp.Server;

/// <summary>
/// The server cannot start for a reason the person at the computer can put right. The message is
/// all they need, and it names a file without its folder (SPEC B5).
/// </summary>
internal sealed class StartupException(string message, Exception? innerException = null)
    : Exception(message, innerException);

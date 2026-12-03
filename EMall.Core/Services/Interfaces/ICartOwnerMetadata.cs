namespace EMall.Core.Services.Interfaces
{
    /// <summary>
    ///  Defines method that returns the ID of the current user.
    /// </summary>
    public interface ICartOwnerMetadata
    {
        Task<string> GetOwnerId();
    }
}
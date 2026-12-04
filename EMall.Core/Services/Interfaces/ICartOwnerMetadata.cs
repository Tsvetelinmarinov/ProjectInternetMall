namespace EMall.Core.Services.Interfaces
{
    /// <summary>
    ///  Defines method that returns the ID of the current user.
    /// </summary>
    public interface ICartOwnerMetadata
    {
        /// <summary>
        ///  Retirves the ID of the current logged in user 
        ///  from the cart cookie in the browser. 
        ///  If there are no logged in user in the cookie, then generates
        ///  new GUID as string.
        /// </summary>
        /// <returns>
        ///  The ID of the current logged user if any, or GUID for the current guest.
        /// </returns>
        Task<string> GetOwnerId();
    }
}
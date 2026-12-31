using EMall.Exceptions;

namespace EMall.Common.ProfilePictures;

/// <summary>
/// Stores, validates, and deletes profile picture files.
/// </summary>
/// <param name="environment">The web hosting environment used to locate the application's web root.</param>
public sealed class ProfilePictureStorage(IWebHostEnvironment environment) 
{
    // Limits profile-picture uploads to 5 MB.
    private const long MaximumFileSize = 5 * 1024 * 1024; 

    // Defines the public URL prefix for stored profile pictures.
    private const string ImageUrlPrefix = "/images/profile_pictures/"; 

    // Maps allowed file extensions to their expected MIME types.
    private static readonly IReadOnlyDictionary<string, string> AllowedImages = 
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) // Makes extension lookup case-insensitive.
        { 
            [".jpg"] = "image/jpeg", // Accepts JPG files with the .jpg extension.
            [".jpeg"] = "image/jpeg", // Accepts JPEG files with the .jpeg extension.
            [".png"] = "image/png", // Accepts PNG files.
            [".webp"] = "image/webp" // Accepts WebP files.
        };

    // Validates and saves an uploaded profile picture.
    public async Task<string> SaveAsync(IFormFile? image) 
    {
        if (image is null || image.Length == 0)
        {
            throw new WebException("A profile picture is required."); // Reports that an upload is required.
        }

        var extension = Path.GetExtension(image.FileName); // Extracts the uploaded file's extension.

        if (image.Length > MaximumFileSize // Rejects files that exceed the configured size limit.
            || !AllowedImages.TryGetValue(extension, out var expectedContentType) // Rejects extensions not in the allowlist.
            || !string.Equals(image.ContentType, expectedContentType, StringComparison.OrdinalIgnoreCase)) // Rejects MIME types that do not match the extension.
        {
            throw new InvalidDataException("Choose a JPG, PNG, or WEBP image no larger than 5 MB."); // Reports the supported upload formats and size.
        }

        await using var content = new MemoryStream(); // Creates a temporary stream and ensures it is disposed asynchronously.
        await image.CopyToAsync(content); // Reads the uploaded image into memory.
        var imageBytes = content.ToArray(); // Gets the image bytes for signature validation and file writing.

        if (!HasValidSignature(extension, imageBytes)) // Checks that the file contents match the claimed image format.
        { 
            throw new InvalidDataException("The uploaded file is not a valid image of the selected type."); // Rejects files with a mismatched or invalid image signature.
        }

        var webRootPath = environment.WebRootPath; // Gets the application's public web root directory.

        if (string.IsNullOrWhiteSpace(webRootPath)) // Ensures the application has a configured web root.
        {
            throw new InvalidOperationException("The web root directory is not configured."); // Reports the configuration problem explicitly.
        }

        var directory = Path.Combine(webRootPath, "images", "profile_pictures"); // Builds the destination directory path.
        Directory.CreateDirectory(directory); // Creates the destination directory if it does not exist.

        var fileName = $"{Guid.NewGuid():N}{extension.ToLowerInvariant()}"; // Generates a unique file name while preserving the normalized extension.
        var filePath = Path.Combine(directory, fileName); // Builds the destination file path.
        await File.WriteAllBytesAsync(filePath, imageBytes); // Writes the validated image bytes to disk.

        return $"{ImageUrlPrefix}{fileName}"; // Returns the public URL stored on the user profile.
    }

    // Deletes a previously stored profile picture owned by this service.
    public void Delete(string? imageUrl) 
    { 
        if (string.IsNullOrWhiteSpace(imageUrl) // Ignores a missing or blank image URL.
            || !imageUrl.StartsWith(ImageUrlPrefix, StringComparison.OrdinalIgnoreCase)) // Refuses to delete files outside the profile-image URL area.
        { 
            return; // Leaves without deleting an unrecognized path.
        } 

        var fileName = imageUrl[ImageUrlPrefix.Length..]; // Extracts the file name after the trusted URL prefix.

        if (string.IsNullOrWhiteSpace(fileName)) // Rejects empty names.
        { 
            return;
        } 

        var webRootPath = environment.WebRootPath; // Gets the application's public web root directory.

        if (string.IsNullOrWhiteSpace(webRootPath)) // Ensures the application has a configured web root.
        { 
            throw new InvalidOperationException("The web root directory is not configured."); // Reports the configuration problem explicitly.
        } 

        var filePath = Path.Combine(webRootPath, "images", "profile_pictures", fileName); // Builds the local path of the profile picture.

        if (File.Exists(filePath)) // Avoids attempting to delete a file that is already absent.
        { 
            File.Delete(filePath); // Deletes the stored profile-picture file.
        } 
    }  

    // Checks image magic bytes rather than trusting the uploaded MIME type.
    private static bool HasValidSignature(string extension, byte[] bytes) 
    { 
        return extension.ToLowerInvariant() switch
        {
            ".jpg" or ".jpeg" => bytes.Length >= 3 && bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF, 

            ".png" => bytes.Length >= 8 && 
                      bytes.AsSpan(0, 8)
                           .SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }),

            ".webp" => bytes.Length >= 12 && 
                       bytes.AsSpan(0, 4).SequenceEqual("RIFF"u8) && 
                       bytes.AsSpan(8, 4).SequenceEqual("WEBP"u8),

            _ => false 
        };
    } 
} 
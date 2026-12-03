using System;
using System.IO;
using System.Linq;

namespace RenameMusic;

internal abstract class RenameMusic
{
    private static readonly string[] SupportedFormats =
        [".mp3", ".aac", ".flac", ".m4a", ".wav", ".opus", ".ogg"];

    private static readonly string[] UnsupportedSymbols =
        ["<", ">", ":", "\"", "/", "\\", "|", "?", "*", "."];

    private static void Main(string[] args)
    {
        var currentFilePaths = Array.Empty<string>();

        switch (args.Length)
        {
            case 0:
                var directory = Directory.GetCurrentDirectory();
                currentFilePaths = GetMusicFilesFromDirectory(directory);
                break;
            case 1:
            {
                if (IsDirectory(args[0]))
                    currentFilePaths = GetMusicFilesFromDirectory(args[0]);
                if (IsMusicFile(args[0]))
                    currentFilePaths = [args[0]];
                break;
            }
            //default:
                // Множественная аргументация
                //break;
        }
        
        if (currentFilePaths.Length != 0)
        {
            var newFileNames = new string[currentFilePaths.Length];
            
            for (var index = 0; index < currentFilePaths.Length; index++)
            {
                var currentFile = currentFilePaths[index];
                Console.WriteLine("Old file name \"" + currentFile + "\"");
                var newFilename = "";
                var tags = TagLib.File.Create(currentFile);
                var haveTags = HaveTag(currentFile);
                
                newFilename = ClearFileName(haveTags switch
                {
                    TagPresense.TitleAndArtist => tags.Tag.Title + " - " + tags.Tag.FirstPerformer,
                    TagPresense.Title => tags.Tag.Title,
                    _ => Path.GetFileNameWithoutExtension(currentFile)
                });
                
                while(newFileNames.Contains(newFilename))
                    newFilename += "(copy)";
                
                newFileNames[index] = newFilename;
                Console.WriteLine("New file name \"" + newFilename + "\"\n");
            }

            for (var index = 0; index < newFileNames.Length; index++)
                RenameFile(currentFilePaths[index], newFileNames[index]);
        }
        else
        {
            Console.WriteLine("Nothing to do");
        }
        
        Console.WriteLine("\nPress any key to exit...");
        Console.ReadKey();
    }
    

    private static string ClearFileName(string filename)
    {
        return UnsupportedSymbols.Aggregate(filename, (current, symbol) => current.Replace(symbol, string.Empty));
    }

    private static void RenameFile(string oldFilePath, string newFileName)
    {
        var oldFileName = Path.GetFileNameWithoutExtension(oldFilePath);
        var newFilePath = oldFilePath;
        var fileNameIndex = oldFilePath.LastIndexOf(oldFileName, StringComparison.Ordinal);
        
        if (fileNameIndex != -1)
        {
            newFilePath = oldFilePath[..fileNameIndex] +
                          newFileName + oldFilePath[(fileNameIndex + oldFileName.Length)..];
        }
        
        if(!oldFilePath.Equals(newFilePath))
        {
            Console.Write(oldFileName + " -> ");
            try
            {
                File.Move(oldFilePath, newFilePath);
            }
            catch(Exception e)
            {
                Console.WriteLine(e.Message);
                using var fileStream = new FileStream("errors.txt", FileMode.OpenOrCreate);
                using var streamWriter = new StreamWriter(fileStream);
                streamWriter.WriteLine(oldFileName + " -> " + newFileName);
                streamWriter.WriteLine(e.Message + "\n");
                streamWriter.Close();
                fileStream.Close();
            }
            
            Console.WriteLine("New file name - \"" + newFileName);
        }
        else
        {
            Console.WriteLine("File already exists - " + oldFileName);
        }
        
    }

    private static string[] GetMusicFilesFromDirectory(string directory)
    {
        var filesList = Directory.GetFiles(directory).ToList();
        var musicFilesList = filesList.Where(IsMusicFile).ToList();
        var musicFiles = musicFilesList.ToArray();
        return musicFiles;
    }

    private static bool IsDirectory(string dir) =>
        Directory.Exists(dir);

    private static bool IsMusicFile(string file) =>
        SupportedFormats.Any(file.EndsWith);

    private static TagPresense HaveTag(string musicFile)
    {
        using var tags = TagLib.File.Create(musicFile);
        var artist = tags.Tag.FirstPerformer;
        var title = tags.Tag.Title;

        if (artist != null && title != null)
            return TagPresense.TitleAndArtist;
        
        return title != null ? TagPresense.Title : TagPresense.None;
    }
}

internal enum TagPresense{
    TitleAndArtist = 0,
    Title = 1,
    None = 2
}